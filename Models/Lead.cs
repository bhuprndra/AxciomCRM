using System.ComponentModel.DataAnnotations;

public class Lead : Owned {
    public string LeadName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? CompanyName { get; set; } = null;
    public string? Source { get; set; } = null;
    public string Status { get; set; } = "New";
    public string Priority { get; set; } = "Normal";
    public decimal ExpectedValue { get; set; } = 0;
    public string? Notes { get; set; } = null;
    public string LeadCode => "L-" + Id.ToString("N");
}
public class LeadInput : Assignment {
    [Required, MaxLength(150)] public string LeadName { get; set; } = "";
    [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = "";
    [Required, RegularExpression(@"^[+]?[0-9]{7,15}$")] public string Phone { get; set; } = "";
    [MaxLength(250)] public string? CompanyName { get; set; } = null;
    [MaxLength(250)] public string? Source { get; set; } = null;
    [Required, RegularExpression("^(New|Contacted|Qualified|Unqualified|Lost|Converted)$")] public string Status { get; set; } = "New";
    [Required, RegularExpression("^(Normal|High|Low)$")] public string Priority { get; set; } = "Normal";
    [Range(typeof(decimal),"0","999999999999.99")] public decimal ExpectedValue { get; set; } = 0;
    [MaxLength(2000)] public string? Notes { get; set; } = null;
}
