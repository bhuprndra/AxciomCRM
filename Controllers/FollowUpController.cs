using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Route("api/follow-ups")]
public class FollowUpController(CrmDb db, Scope access) : RecordsController<FollowUp,FollowUpInput>(db,access) {
    protected override object View(FollowUp row) => new { row.Id, row.CreatedBy, row.CreatedDate, row.AssignedTo, row.CustomerId, row.LeadId, row.OpportunityId, row.FollowUpDate, row.Subject, row.FollowUpType, row.Status, row.Remarks };
    protected override IQueryable<FollowUp> Search(IQueryable<FollowUp> rows,string q) =>
        rows.Where(r => r.Subject != null && r.Subject.Contains(q) || r.FollowUpType != null && r.FollowUpType.Contains(q) || r.Status != null && r.Status.Contains(q));
    protected override void Apply(FollowUp row, FollowUpInput input) {
        row.CustomerId = input.CustomerId;
        row.LeadId = input.LeadId;
        row.OpportunityId = input.OpportunityId;
        row.FollowUpDate = input.FollowUpDate;
        row.Subject = input.Subject.Trim();
        row.FollowUpType = input.FollowUpType.Trim();
        row.Status = input.Status.Trim();
        row.Remarks = input.Remarks?.Trim();
    }
    protected override async Task<string?> Validate(FollowUpInput input, FollowUp? old) {
        await Task.CompletedTask;
        if (input.CustomerId is Guid CustomerId && !await Access.Visible<Customer>().AnyAsync(r => r.Id == CustomerId)) return "Invalid or inaccessible CustomerId.";
        if (input.LeadId is Guid LeadId && !await Access.Visible<Lead>().AnyAsync(r => r.Id == LeadId)) return "Invalid or inaccessible LeadId.";
        if (input.OpportunityId is Guid OpportunityId && !await Access.Visible<Opportunity>().AnyAsync(r => r.Id == OpportunityId)) return "Invalid or inaccessible OpportunityId.";
        if (input.CustomerId == null && input.LeadId == null && input.OpportunityId == null) return "Select a related CRM record.";
        if (input.Status == "Planned" && input.FollowUpDate < Today) return "Planned follow-up cannot be in the past.";
        return null;
    }
}
