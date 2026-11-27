using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Route("api/activities")]
public class ActivityController(CrmDb db, Scope access) : RecordsController<Activity,ActivityInput>(db,access) {
    protected override object View(Activity row) => new { row.Id, row.CreatedBy, row.CreatedDate, row.AssignedTo, row.CustomerId, row.LeadId, row.OpportunityId, row.Subject, row.ActivityType, row.Description, row.ActivityDate, row.Status };
    protected override IQueryable<Activity> Search(IQueryable<Activity> rows,string q) =>
        rows.Where(r => r.Subject != null && r.Subject.Contains(q) || r.ActivityType != null && r.ActivityType.Contains(q) || r.Status != null && r.Status.Contains(q));
    protected override void Apply(Activity row, ActivityInput input) {
        row.CustomerId = input.CustomerId;
        row.LeadId = input.LeadId;
        row.OpportunityId = input.OpportunityId;
        row.Subject = input.Subject.Trim();
        row.ActivityType = input.ActivityType.Trim();
        row.Description = input.Description?.Trim();
        row.ActivityDate = input.ActivityDate;
        row.Status = input.Status.Trim();
    }
    protected override async Task<string?> Validate(ActivityInput input, Activity? old) {
        await Task.CompletedTask;
        if (input.CustomerId is Guid CustomerId && !await Access.Visible<Customer>().AnyAsync(r => r.Id == CustomerId)) return "Invalid or inaccessible CustomerId.";
        if (input.LeadId is Guid LeadId && !await Access.Visible<Lead>().AnyAsync(r => r.Id == LeadId)) return "Invalid or inaccessible LeadId.";
        if (input.OpportunityId is Guid OpportunityId && !await Access.Visible<Opportunity>().AnyAsync(r => r.Id == OpportunityId)) return "Invalid or inaccessible OpportunityId.";
        if (input.CustomerId == null && input.LeadId == null && input.OpportunityId == null) return "Select a related CRM record.";
        return null;
    }
}
