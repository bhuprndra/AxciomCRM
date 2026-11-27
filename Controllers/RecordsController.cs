using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class Assignment { public string? AssignedTo { get; set; } }
[ApiController, Authorize]
public abstract class RecordsController<T,D>(CrmDb db, Scope access) : ControllerBase where T:Owned,new() where D:Assignment {
    protected Scope Access => access;
    protected static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);
    protected abstract object View(T row);
    protected abstract IQueryable<T> Search(IQueryable<T> rows,string q);
    protected abstract void Apply(T row,D input);
    protected abstract Task<string?> Validate(D input,T? old);
    [HttpGet]
    public async Task<IActionResult> List(string? q,string? assignedTo,int page=1,int size=50,string? status=null,DateOnly? from=null,DateOnly? to=null,Guid? customerId=null,Guid? leadId=null) {
        if(page<1 || page>1000000 || size<1 || size>200) return BadRequest();
        var rows=access.Visible<T>().AsNoTracking();
        if(!string.IsNullOrWhiteSpace(q)) rows=Search(rows,q.Trim());
        if(assignedTo!=null) rows=rows.Where(r=>r.AssignedTo==assignedTo);
        if(status!=null) {
            if(typeof(T)==typeof(Opportunity) && status=="Open")
                rows=rows.Where(r=>EF.Property<string>(r,"Stage")!="Lost" && EF.Property<string>(r,"Stage")!="Won");
            else rows=rows.Where(r=>EF.Property<string>(r,typeof(T)==typeof(Opportunity)?"Stage":"Status")==status);
        }
        if(customerId!=null && typeof(T).GetProperty("CustomerId")!=null) rows=rows.Where(r=>EF.Property<Guid?>(r,"CustomerId")==customerId);
        if(leadId!=null && typeof(T).GetProperty("LeadId")!=null) rows=rows.Where(r=>EF.Property<Guid?>(r,"LeadId")==leadId);
        var date=typeof(T)==typeof(FollowUp)?"FollowUpDate":typeof(T)==typeof(Activity)?"ActivityDate":null;
        if(date!=null && from.HasValue) rows=rows.Where(r=>EF.Property<DateOnly>(r,date)>=from.Value);
        if(date!=null && to.HasValue) rows=rows.Where(r=>EF.Property<DateOnly>(r,date)<=to.Value);
        var total=await rows.CountAsync();
        var data=await rows.OrderByDescending(r=>r.CreatedDate).ThenBy(r=>r.Id).Skip((page-1)*size).Take(size).ToListAsync();
        return Ok(new {total,page,items=data.Select(View)});
    }
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id) => await access.Visible<T>().SingleOrDefaultAsync(r=>r.Id==id) is T row ? Ok(View(row)) : NotFound();
    [HttpPost]
    public Task<IActionResult> Create(D input) => Save(null,input);
    [HttpPut("{id:guid}")]
    public Task<IActionResult> Update(Guid id,D input) => Save(id,input);
    private async Task<IActionResult> Save(Guid? id,D input) {
        var row=id.HasValue ? await access.Visible<T>().SingleOrDefaultAsync(r=>r.Id==id) : new T {CreatedBy=access.UserId,AssignedTo=access.UserId};
        if(row==null) return NotFound();
        var owner=input.AssignedTo ?? row.AssignedTo;
        if(!await access.Users.AnyAsync(u=>u.Active && u.Id==owner)) return BadRequest("Invalid assignee.");
        var error=await Validate(input,id.HasValue ? row : null);
        if(error!=null) return BadRequest(error);
        var before=id.HasValue ? View(row) : null;
        Apply(row,input);
        row.AssignedTo=owner;
        if(!id.HasValue) db.Add(row);
        access.Log(id.HasValue?"Update":"Create",typeof(T).Name,row.Id.ToString(),before,View(row));
        try { await db.SaveChangesAsync(); }
        catch(DbUpdateException) { return Conflict("Duplicate, invalid relationship, or concurrent change."); }
        return id.HasValue ? Ok(View(row)) : CreatedAtAction(nameof(Get),new {id=row.Id},View(row));
    }
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id) {
        var row=await access.Visible<T>().SingleOrDefaultAsync(r=>r.Id==id);
        if(row==null) return NotFound();
        db.Remove(row);
        access.Log("Delete",typeof(T).Name,id.ToString(),View(row));
        try { await db.SaveChangesAsync(); } catch(DbUpdateException) { return Conflict("Record changed or has related records."); }
        return NoContent();
    }
}
