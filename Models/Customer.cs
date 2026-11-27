using System.ComponentModel.DataAnnotations;

public class Customer : Owned {
    public string CustomerName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? CompanyName { get; set; } = null;
    public string? Address { get; set; } = null;
    public string? City { get; set; } = null;
    public string? State { get; set; } = null;
    public string Status { get; set; } = "Active";
    public string? Notes { get; set; } = null;
    public string CustomerCode => "C-" + Id.ToString("N");
}
public class CustomerInput : Assignment {
    [Required, MaxLength(150)] public string CustomerName { get; set; } = "";
    [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = "";
    [Required, RegularExpression(@"^[+]?[0-9]{7,15}$")] public string Phone { get; set; } = "";
    [MaxLength(250)] public string? CompanyName { get; set; } = null;
    [MaxLength(250)] public string? Address { get; set; } = null;
    [MaxLength(250)] public string? City { get; set; } = null;
    [MaxLength(250)] public string? State { get; set; } = null;
    [Required, RegularExpression("^(Active|Inactive)$")] public string Status { get; set; } = "Active";
    [MaxLength(2000)] public string? Notes { get; set; } = null;
}
