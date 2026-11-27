using System.ComponentModel.DataAnnotations;

public class Activity : Owned {
    public Guid? CustomerId { get; set; } = null;
    public Guid? LeadId { get; set; } = null;
    public Guid? OpportunityId { get; set; } = null;
    public string Subject { get; set; } = "";
    public string ActivityType { get; set; } = "Call";
    public string? Description { get; set; } = null;
    public DateOnly ActivityDate { get; set; } = default;
    public string Status { get; set; } = "Planned";
}
public class ActivityInput : Assignment {
     public Guid? CustomerId { get; set; } = null;
     public Guid? LeadId { get; set; } = null;
     public Guid? OpportunityId { get; set; } = null;
    [Required, MaxLength(150)] public string Subject { get; set; } = "";
    [Required, RegularExpression("^(Call|Meeting|Email|Task)$")] public string ActivityType { get; set; } = "Call";
    [MaxLength(2000)] public string? Description { get; set; } = null;
    [System.Text.Json.Serialization.JsonRequired] public DateOnly ActivityDate { get; set; } = default;
    [Required, RegularExpression("^(Planned|Completed|Cancelled)$")] public string Status { get; set; } = "Planned";
}
