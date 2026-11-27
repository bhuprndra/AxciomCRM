using System.ComponentModel.DataAnnotations;

public class Opportunity : Owned {
    public string OpportunityName { get; set; } = "";
    public Guid? CustomerId { get; set; } = null;
    public Guid? LeadId { get; set; } = null;
    public decimal Amount { get; set; } = 0;
    public int Probability { get; set; } = 0;
    public DateOnly ExpectedCloseDate { get; set; } = default;
    public string Stage { get; set; } = "Qualification";
    public DateOnly? ClosedDate { get; set; }
    public string Status => Stage is "Won" or "Lost" ? Stage : "Open";
}
public class OpportunityInput : Assignment {
    [Required, MaxLength(150)] public string OpportunityName { get; set; } = "";
     public Guid? CustomerId { get; set; } = null;
     public Guid? LeadId { get; set; } = null;
    [Range(typeof(decimal),"0.01","999999999999.99")] public decimal Amount { get; set; } = 0;
    [System.Text.Json.Serialization.JsonRequired, Range(0,100)] public int Probability { get; set; } = 0;
    [System.Text.Json.Serialization.JsonRequired] public DateOnly ExpectedCloseDate { get; set; } = default;
    [Required, RegularExpression("^(Qualification|Proposal|Negotiation|Won|Lost)$")] public string Stage { get; set; } = "Qualification";
}
