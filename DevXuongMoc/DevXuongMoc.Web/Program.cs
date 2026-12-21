using DevXuongMoc.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using DevXuongMoc.Web.Security;


var builder = WebApplication.CreateBuilder(args);

// Đăng ký DbContext
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

//2 service cho đăng nhập + đọc HttpContext
builder.Services.AddHttpContextAccessor();
builder.Services.AddStaffAccess();

builder.Services.AddControllersWithViews(o =>
    o.Conventions.Add(new AdminConvention()));

var app = builder.Build();

//chế độ chạy 1 lần để seed admin (đặt ngay sau Build)
if (args.Contains("--init-admin", StringComparer.Ordinal))
{
    await StaffSetup.InitializeAsync(app);
    return;   // seed xong thì thoát
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapAreaControllerRoute(
    name: "admin",
    areaName: "Admin",
    pattern: "admin/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();