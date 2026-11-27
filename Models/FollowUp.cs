using System.ComponentModel.DataAnnotations;

public class FollowUp : Owned {
    public Guid? CustomerId { get; set; } = null;
    public Guid? LeadId { get; set; } = null;
    public Guid? OpportunityId { get; set; } = null;
    public DateOnly FollowUpDate { get; set; } = default;
    public string Subject { get; set; } = "";
    public string FollowUpType { get; set; } = "Call";
    public string Status { get; set; } = "Planned";
    public string? Remarks { get; set; } = null;
}
public class FollowUpInput : Assignment {
     public Guid? CustomerId { get; set; } = null;
     public Guid? LeadId { get; set; } = null;
     public Guid? OpportunityId { get; set; } = null;
    [System.Text.Json.Serialization.JsonRequired] public DateOnly FollowUpDate { get; set; } = default;
    [Required, MaxLength(150)] public string Subject { get; set; } = "";
    [Required, RegularExpression("^(Call|Meeting|Email|Task)$")] public string FollowUpType { get; set; } = "Call";
    [Required, RegularExpression("^(Planned|Completed|Missed|Cancelled)$")] public string Status { get; set; } = "Planned";
    [MaxLength(2000)] public string? Remarks { get; set; } = null;
}
