using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController,Authorize,Route("api/reports")]
public class ReportsController(CrmDb db,Scope access):ControllerBase {
    [HttpGet("/api/dashboard"),HttpGet("pipeline")]
    public async Task<IActionResult> Dashboard(DateTime? from, DateTime? to) {
        if(from>to) return BadRequest("Invalid date interval.");
        IQueryable<T> Period<T>() where T:Owned {
            var rows=access.Visible<T>();
            if(from.HasValue) rows=rows.Where(x=>x.CreatedDate>=from.Value);
            if(to.HasValue) rows=rows.Where(x=>x.CreatedDate<to.Value);
            return rows;
        }
        var leads=Period<Lead>();
        var opportunities=Period<Opportunity>();
        var open=opportunities.Where(o=>o.Stage!="Won" && o.Stage!="Lost");
        return Ok(new {
            totalCustomers=await Period<Customer>().CountAsync(),totalLeads=await leads.CountAsync(),
            openLeads=await leads.CountAsync(l=>l.Status!="Lost" && l.Status!="Converted" && l.Status!="Unqualified"),
            totalOpportunities=await opportunities.CountAsync(),openOpportunities=await open.CountAsync(),
            wonOpportunities=await opportunities.CountAsync(o=>o.Stage=="Won"),lostOpportunities=await opportunities.CountAsync(o=>o.Stage=="Lost"),
            totalPipelineValue=await open.SumAsync(o=>o.Amount),pendingFollowUps=await Period<FollowUp>().CountAsync(x=>x.Status=="Planned"),
            leadStatus=await leads.GroupBy(x=>x.Status).Select(g=>new {label=g.Key,count=g.Count()}).ToListAsync(),
            opportunityPipeline=await opportunities.GroupBy(x=>x.Stage).Select(g=>new {label=g.Key,count=g.Count(),amount=g.Sum(o=>o.Amount)}).ToListAsync(),
            monthlySales=await opportunities.Where(x=>x.Stage=="Won").GroupBy(x=>new {x.ClosedDate!.Value.Year,x.ClosedDate.Value.Month})
                .Select(g=>new {g.Key.Year,g.Key.Month,amount=g.Sum(x=>x.Amount)}).ToListAsync()
        });
    }
    [HttpGet("audit"),Authorize(Roles="Admin")]
    public async Task<IActionResult> Audit(string? userId,string? entity,string? action,int page=1) {
        if(page<1 || page>1000000) return BadRequest();
        return Ok(await db.Audits.AsNoTracking().Where(a=>(userId==null||a.UserId==userId) && (entity==null||a.EntityName==entity) && (action==null||a.Action==action))
            .OrderByDescending(a=>a.Id).Skip((page-1)*100).Take(100).ToListAsync());
    }
    [HttpGet("user-activity"),Authorize(Roles="Manager,Admin")]
    public async Task<IActionResult> UserActivity() => Ok(await db.Audits.Where(a=>access.Users.Select(u=>u.Id).Contains(a.UserId!))
        .GroupBy(a=>new {a.UserId,a.Action}).Select(g=>new {g.Key.UserId,g.Key.Action,count=g.Count()}).ToListAsync());
}
