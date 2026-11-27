using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

public record Credentials([Required,EmailAddress] string Email,[Required] string Password);
public record PortalCredentials([Required,EmailAddress] string Email,[Required] string Password,[Required] string Role);
public record ChangePassword([Required]string CurrentPassword,[Required]string NewPassword);
[ApiController,Route("api/auth")]
public class AccountController(UserManager<AppUser> users, SignInManager<AppUser> sign, Scope scope, CrmDb db):ControllerBase {
    [HttpGet("csrf")]
    public IActionResult Csrf([FromServices] IAntiforgery tokens) {
        Response.Headers.CacheControl="no-store";
        return Ok(new {token=tokens.GetAndStoreTokens(HttpContext).RequestToken});
    }
    [HttpPost("register")]
    public async Task<IActionResult> Register(Credentials input) {
        await using var tx=await db.Database.BeginTransactionAsync();
        var u=new AppUser {UserName=input.Email.Trim(),Email=input.Email.Trim()};
        var result=await users.CreateAsync(u,input.Password);
        if(!result.Succeeded) return BadRequest(result.Errors);
        result=await users.AddToRoleAsync(u,"SalesExecutive");
        if(!result.Succeeded) return BadRequest(result.Errors);
        scope.Log("Register","User",u.Id,actor:u.Id);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return StatusCode(201,new {u.Id,u.Email});
    }
    [HttpPost("login")]
    public async Task<IActionResult> Login(PortalCredentials input) {
        if(!Roles.All.Contains(input.Role)) return BadRequest("Invalid portal.");
        var u=await users.FindByEmailAsync(input.Email.Trim());
        // Never issue a sign-in cookie for a different portal's account.
        var result=u is {Active:true} && await users.IsInRoleAsync(u,input.Role)
            ? await sign.PasswordSignInAsync(u,input.Password,false,true)
            : Microsoft.AspNetCore.Identity.SignInResult.Failed;
        scope.Log(result.Succeeded?"Login":result.IsLockedOut?"Lockout":"Failed Login","User",u?.Id,actor:u?.Id);
        await db.SaveChangesAsync();
        return result.Succeeded ? Ok(new {dashboard="/api/dashboard",role=input.Role}) : Unauthorized();
    }
    [HttpGet("me"),Authorize]
    public async Task<IActionResult> Me() {
        var u=(await users.GetUserAsync(User))!;
        return Ok(new {u.Id,u.Email,u.ManagerId,roles=await users.GetRolesAsync(u)});
    }
    [HttpPost("logout"),Authorize]
    public async Task<IActionResult> Logout() {
        scope.Log("Logout","User",scope.UserId);
        await db.SaveChangesAsync();
        await sign.SignOutAsync();
        return NoContent();
    }
    [HttpPost("password"),Authorize]
    public async Task<IActionResult> Password(ChangePassword input) {
        var u=(await users.GetUserAsync(User))!;
        var result=await users.ChangePasswordAsync(u,input.CurrentPassword,input.NewPassword);
        if(!result.Succeeded) return BadRequest(result.Errors);
        scope.Log("PasswordChange","User",u.Id);
        await db.SaveChangesAsync();
        await sign.RefreshSignInAsync(u);
        return NoContent();
    }
}
