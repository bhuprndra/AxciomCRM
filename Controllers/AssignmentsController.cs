using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController,Authorize,Route("api/assignees")]
public class AssignmentsController(Scope scope):ControllerBase {
    [HttpGet]
    public async Task<IActionResult> List() => Ok(await scope.Users.Where(u=>u.Active)
        .OrderBy(u=>u.Email).Select(u=>new {u.Id,u.Email}).ToListAsync());
}
