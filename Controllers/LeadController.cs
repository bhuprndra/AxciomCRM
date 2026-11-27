using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Route("api/leads")]
public class LeadController(CrmDb db, Scope access) : RecordsController<Lead,LeadInput>(db,access) {
    protected override object View(Lead row) => new { row.Id, row.CreatedBy, row.CreatedDate, row.AssignedTo, row.LeadName, row.Email, row.Phone, row.CompanyName, row.Source, row.Status, row.Priority, row.ExpectedValue, row.Notes, row.LeadCode };
    protected override IQueryable<Lead> Search(IQueryable<Lead> rows,string q) =>
        rows.Where(r => r.LeadName != null && r.LeadName.Contains(q) || r.Email != null && r.Email.Contains(q) || r.Phone != null && r.Phone.Contains(q) || r.CompanyName != null && r.CompanyName.Contains(q) || r.Source != null && r.Source.Contains(q) || r.Status != null && r.Status.Contains(q) || r.Priority != null && r.Priority.Contains(q));
    protected override void Apply(Lead row, LeadInput input) {
        row.LeadName = input.LeadName.Trim();
        row.Email = input.Email.Trim();
        row.Phone = input.Phone.Trim();
        row.CompanyName = input.CompanyName?.Trim();
        row.Source = input.Source?.Trim();
        row.Status = input.Status.Trim();
        row.Priority = input.Priority.Trim();
        row.ExpectedValue = input.ExpectedValue;
        row.Notes = input.Notes?.Trim();
    }
    protected override async Task<string?> Validate(LeadInput input, Lead? old) {
        await Task.CompletedTask;
        if (!LeadWorkflow.Allows(old?.Status, input.Status)) return "Invalid lead transition. Use the conversion endpoint for qualified leads.";
        return null;
    }
}
