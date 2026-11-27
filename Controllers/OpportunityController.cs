using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Route("api/opportunities")]
public class OpportunityController(CrmDb db, Scope access) : RecordsController<Opportunity,OpportunityInput>(db,access) {
    protected override object View(Opportunity row) => new { row.Id, row.CreatedBy, row.CreatedDate, row.AssignedTo, row.OpportunityName, row.CustomerId, row.LeadId, row.Amount, row.Probability, row.ExpectedCloseDate, row.Stage, row.Status };
    protected override IQueryable<Opportunity> Search(IQueryable<Opportunity> rows,string q) =>
        rows.Where(r => r.OpportunityName != null && r.OpportunityName.Contains(q) || r.Stage != null && r.Stage.Contains(q));
    protected override void Apply(Opportunity row, OpportunityInput input) {
        row.OpportunityName = input.OpportunityName.Trim();
        row.CustomerId = input.CustomerId;
        row.LeadId = input.LeadId;
        row.Amount = input.Amount;
        row.Probability = input.Probability;
        row.ExpectedCloseDate = input.ExpectedCloseDate;
        row.ClosedDate = input.Stage is "Won" or "Lost" ? row.ClosedDate ?? Today : null;
        row.Stage = input.Stage.Trim();
    }
    protected override async Task<string?> Validate(OpportunityInput input, Opportunity? old) {
        await Task.CompletedTask;
        if (input.CustomerId is Guid CustomerId && !await Access.Visible<Customer>().AnyAsync(r => r.Id == CustomerId)) return "Invalid or inaccessible CustomerId.";
        if (input.LeadId is Guid LeadId && !await Access.Visible<Lead>().AnyAsync(r => r.Id == LeadId)) return "Invalid or inaccessible LeadId.";
        if (input.CustomerId == null && input.LeadId == null) return "Select a related CRM record.";
        if (input.Stage is not ("Won" or "Lost") && input.ExpectedCloseDate < Today) return "Expected close date cannot be in the past.";
        return null;
    }
}
