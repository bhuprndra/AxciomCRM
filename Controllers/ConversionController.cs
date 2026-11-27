using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController,Authorize,Route("api/leads")]
public class ConversionController(CrmDb db,Scope access):ControllerBase {
    [HttpPost("{id:guid}/convert")]
    public async Task<IActionResult> ConvertLead(Guid id) {
        var lead=await access.Visible<Lead>().SingleOrDefaultAsync(x=>x.Id==id);
        if(lead==null) return NotFound();
        if(lead.Status!="Qualified") return Conflict("Only qualified leads can convert.");
        var customer=new Customer {CustomerName=lead.LeadName,Email=lead.Email,Phone=lead.Phone,CompanyName=lead.CompanyName,
            AssignedTo=lead.AssignedTo,CreatedBy=access.UserId,Notes=lead.Notes};
        db.Add(customer);
        lead.Status="Converted";
        access.Log("Convert","Lead",id.ToString(),"Qualified",new {lead.Status,CustomerId=customer.Id});
        access.Log("Create","Customer",customer.Id.ToString(),after:new {customer.CustomerName,LeadId=id});
        try { await db.SaveChangesAsync(); } catch(DbUpdateException) { return Conflict("Duplicate customer or concurrent conversion."); }
        return Ok(new {leadId=id,customerId=customer.Id});
    }
}
