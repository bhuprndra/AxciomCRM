using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Route("api/customers")]
public class CustomerController(CrmDb db, Scope access) : RecordsController<Customer,CustomerInput>(db,access) {
    protected override object View(Customer row) => new { row.Id, row.CreatedBy, row.CreatedDate, row.AssignedTo, row.CustomerName, row.Email, row.Phone, row.CompanyName, row.Address, row.City, row.State, row.Status, row.Notes, row.CustomerCode };
    protected override IQueryable<Customer> Search(IQueryable<Customer> rows,string q) =>
        rows.Where(r => r.CustomerName != null && r.CustomerName.Contains(q) || r.Email != null && r.Email.Contains(q) || r.Phone != null && r.Phone.Contains(q) || r.CompanyName != null && r.CompanyName.Contains(q) || r.Address != null && r.Address.Contains(q) || r.City != null && r.City.Contains(q) || r.State != null && r.State.Contains(q) || r.Status != null && r.Status.Contains(q));
    protected override void Apply(Customer row, CustomerInput input) {
        row.CustomerName = input.CustomerName.Trim();
        row.Email = input.Email.Trim();
        row.Phone = input.Phone.Trim();
        row.CompanyName = input.CompanyName?.Trim();
        row.Address = input.Address?.Trim();
        row.City = input.City?.Trim();
        row.State = input.State?.Trim();
        row.Status = input.Status.Trim();
        row.Notes = input.Notes?.Trim();
    }
    protected override async Task<string?> Validate(CustomerInput input, Customer? old) {
        await Task.CompletedTask;

        return null;
    }
}
