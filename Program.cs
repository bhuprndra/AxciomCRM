using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<CrmDb>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("CRM")));
builder.Services.AddIdentity<AppUser, IdentityRole>(o => {
    o.Password.RequiredLength = 8;
    o.User.RequireUniqueEmail = true;
    o.Lockout.MaxFailedAccessAttempts = 5;
}).AddEntityFrameworkStores<CrmDb>().AddDefaultTokenProviders();
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(o => {
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAntiforgery(o => o.HeaderName = "X-CSRF-TOKEN");
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Scope>();
var app = builder.Build();
using (var scope = app.Services.CreateScope()) {
    var sp = scope.ServiceProvider;
    var db = sp.GetRequiredService<CrmDb>();
    await db.Database.EnsureCreatedAsync();
    var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in Roles.All)
        if (!await roles.RoleExistsAsync(role)) Check(await roles.CreateAsync(new IdentityRole(role)));
    var users = sp.GetRequiredService<UserManager<AppUser>>();
    var email = builder.Configuration["Bootstrap:Email"];
    var password = builder.Configuration["Bootstrap:Password"];
    if (email != null && password != null && !await users.Users.AnyAsync()) {
        await using var tx = await db.Database.BeginTransactionAsync();
        var admin = new AppUser { UserName = email, Email = email };
        Check(await users.CreateAsync(admin, password));
        Check(await users.AddToRoleAsync(admin, "Admin"));
        await tx.CommitAsync();
    }
}
app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
static void Check(IdentityResult result) {
    if (!result.Succeeded) throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Code)));
}
