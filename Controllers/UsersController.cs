using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

public record UserSettings([Required]string Role,bool Active,string? ManagerId);
[ApiController,Authorize(Roles="Admin"),Route("api/users")]
public class UsersController(UserManager<AppUser> users,CrmDb db,Scope access):ControllerBase {
    [HttpGet]
    public async Task<IActionResult> List(string? q) => Ok(await (from u in users.Users
        join ur in db.UserRoles on u.Id equals ur.UserId
        join role in db.Roles on ur.RoleId equals role.Id
        where q==null || u.Email!.Contains(q)
        orderby u.Email
        select new {u.Id,u.Email,u.Active,u.ManagerId,Role=role.Name}).ToListAsync());
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id,UserSettings input) {
        if(!Roles.All.Contains(input.Role) || (id==access.UserId && (!input.Active || input.Role!="Admin"))) return BadRequest("Invalid role or self-demotion.");
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var u=await users.FindByIdAsync(id);
        if(u==null) return NotFound();
        if(input.ManagerId!=null) {
            var manager=await users.FindByIdAsync(input.ManagerId);
            if(input.Role!="SalesExecutive" || manager==null || !manager.Active || !await users.IsInRoleAsync(manager,"Manager")) return BadRequest("Invalid manager.");
        }
        if((input.Role!="Manager" || !input.Active) && await users.Users.AnyAsync(x=>x.ManagerId==id))
            return Conflict("Reassign this manager's team first.");
        var old=await users.GetRolesAsync(u);
        var before=new {Roles=old,u.Active,u.ManagerId};
        if(!old.Contains(input.Role)) {
            if(!(await users.RemoveFromRolesAsync(u,old)).Succeeded || !(await users.AddToRoleAsync(u,input.Role)).Succeeded) return Conflict();
        }
        u.Active=input.Active;
        u.ManagerId=input.ManagerId;
        if(!(await users.UpdateSecurityStampAsync(u)).Succeeded) return Conflict();
        access.Log("UserAccessChange","User",id,before,input);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return NoContent();
    }
    [HttpPost("{id}/unlock")]
    public async Task<IActionResult> Unlock(string id) {
        var u=await users.FindByIdAsync(id);
        if(u==null) return NotFound();
        await using var tx=await db.Database.BeginTransactionAsync();
        if(!(await users.SetLockoutEndDateAsync(u,null)).Succeeded || !(await users.ResetAccessFailedCountAsync(u)).Succeeded) return Conflict();
        access.Log("Unlock","User",id);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return NoContent();
    }
}
