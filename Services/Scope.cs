using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

public class Scope(CrmDb db, IHttpContextAccessor http) {
    private ClaimsPrincipal Principal => http.HttpContext!.User;
    public string UserId => Principal.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public IQueryable<AppUser> Users => Principal.IsInRole("Admin") ? db.Users :
        db.Users.Where(u => u.Id == UserId || (Principal.IsInRole("Manager") && u.ManagerId == UserId));
    public IQueryable<T> Visible<T>() where T:Owned {
        var ids = Users.Select(u => u.Id);
        return db.Set<T>().Where(r => ids.Contains(r.AssignedTo));
    }
    public void Log(string action,string entity,string? id, object? before=null,object? after=null,string? actor=null) {
        db.Audits.Add(new Audit { Action=action, EntityName=entity, RecordId=id, UserId=actor ?? UserId,
            OldValue=before == null ? null : JsonSerializer.Serialize(before),
            NewValue=after == null ? null : JsonSerializer.Serialize(after),
            IpAddress=http.HttpContext?.Connection.RemoteIpAddress?.ToString() });
    }
}
