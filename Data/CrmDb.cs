using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

public class AppUser : IdentityUser {
    public string? ManagerId { get; set; }
    public bool Active { get; set; } = true;
}
public static class Roles {
    public static readonly string[] All = ["Admin","Manager","SalesExecutive"];
}
public abstract class Owned {
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "";
    public string AssignedTo { get; set; } = "";
    [Timestamp] public byte[] Version { get; set; } = [];
}
public class Audit {
    public long Id { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string? UserId { get; set; }
    public string Action { get; set; } = "";
    public string EntityName { get; set; } = "";
    public string? RecordId { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? IpAddress { get; set; }
}
public class CrmDb(DbContextOptions<CrmDb> options) : IdentityDbContext<AppUser>(options) {
    public DbSet<Audit> Audits => Set<Audit>();
    protected override void OnModelCreating(ModelBuilder b) {
        base.OnModelCreating(b);
        b.Entity<Customer>().HasIndex(x => x.Email).IsUnique();
        b.Entity<Customer>().HasIndex(x => x.Phone).IsUnique();
        b.Entity<AppUser>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.ManagerId).OnDelete(DeleteBehavior.Restrict);
        foreach (var type in new[]{typeof(Customer),typeof(Lead),typeof(Opportunity),typeof(FollowUp),typeof(Activity)}) {
            var e = b.Entity(type);
            e.HasOne(typeof(AppUser)).WithMany().HasForeignKey("AssignedTo").OnDelete(DeleteBehavior.Restrict);
            foreach (var parent in new[]{typeof(Customer),typeof(Lead),typeof(Opportunity)})
                if(type.GetProperty(parent.Name+"Id") != null)
                    e.HasOne(parent).WithMany().HasForeignKey(parent.Name+"Id").OnDelete(DeleteBehavior.Restrict);
        }
    }
}
