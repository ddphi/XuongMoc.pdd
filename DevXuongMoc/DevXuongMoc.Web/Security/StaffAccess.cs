using System.Security.Claims;
using DevXuongMoc.Infrastructure.Data;
using AppUser = DevXuongMoc.Domain.Entities.User;
using AuditLog = DevXuongMoc.Domain.Entities.AuditLog;
using DevXuongMoc.Web.Areas.Admin.Controllers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DevXuongMoc.Web.Security;

public static class StaffAccess
{
    public const string Admin = "Admin", Editor = "Editor", Sales = "Sales";
    public const string ContentManage = "ContentManage", SalesManage = "SalesManage", AdminOnly = "AdminOnly";
    public const string Dashboard = "Dashboard", SignedIn = "StaffSignedIn";
    public const string Pending = "dxm:must-change";
    public static readonly string[] Roles = [Admin, Editor, Sales];
    public static bool ValidRole(string? role) => role is Admin or Editor or Sales;

    public static void AddStaffAccess(this IServiceCollection services)
    {
        services.AddIdentityCore<AppUser>(o =>
        {
            o.User.AllowedUserNameCharacters = string.Empty; // Email đã kiểm tra bằng EmailAddress.
            o.Password.RequiredLength = 10;
            o.Password.RequireUppercase = o.Password.RequireLowercase = o.Password.RequireDigit = true;
            o.Password.RequireNonAlphanumeric = false;
            o.Lockout.AllowedForNewUsers = true;
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddUserStore<StaffStore>()
        .AddClaimsPrincipalFactory<StaffClaims>()
        .AddSignInManager()
        .AddDefaultTokenProviders();

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme, o =>
            {
                o.LoginPath = "/admin/dang-nhap";
                o.Cookie.Name = "__Host-DevXuongMoc.Admin";
                o.Cookie.Path = "/";
                o.Cookie.HttpOnly = true;
                o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.ExpireTimeSpan = TimeSpan.FromHours(8);
                o.SlidingExpiration = true;
                o.Events.OnValidatePrincipal = CheckSession;
                o.Events.OnRedirectToLogin = ctx =>
                {
                    if (IsJson(ctx.Request)) return Problem(ctx.HttpContext, 401);
                    ctx.Response.Redirect(ctx.RedirectUri);
                    return Task.CompletedTask;
                };
                o.Events.OnRedirectToAccessDenied = ctx =>
                {
                    if (IsJson(ctx.Request)) return Problem(ctx.HttpContext, 403);
                    if (ctx.HttpContext.User.HasClaim(Pending, "1") && HttpMethods.IsGet(ctx.Request.Method))
                    {
                        ctx.Response.Redirect(ctx.Request.PathBase + "/admin/ho-so");
                        return Task.CompletedTask;
                    }
                    ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                    ctx.Response.ContentType = "text/plain; charset=utf-8";
                    return ctx.Response.WriteAsync("Bạn không có quyền thực hiện thao tác này.");
                };
            });

        services.AddAuthorization(o =>
        {
            o.AddPolicy(SignedIn, p => p.RequireAuthenticatedUser());
            o.AddPolicy(Dashboard, p => p.RequireAuthenticatedUser().RequireRole(Roles));
            o.AddPolicy(AdminOnly, p => p.RequireAuthenticatedUser().RequireRole(Admin));
            o.AddPolicy(ContentManage, p => p.RequireAuthenticatedUser().RequireRole(Admin, Editor));
            o.AddPolicy(SalesManage, p => p.RequireAuthenticatedUser().RequireRole(Admin, Sales));
        });
        services.AddScoped<StaffLog>();
    }

    private static bool IsJson(HttpRequest request) =>
        request.Headers.Accept.ToString().Contains("json", StringComparison.OrdinalIgnoreCase)
        || request.Headers["X-Requested-With"] == "XMLHttpRequest";

    private static Task Problem(HttpContext ctx, int status) => Results.Problem(
        title: status == 401 ? "Chưa đăng nhập" : "Không đủ quyền",
        statusCode: status, extensions: new Dictionary<string, object?> { ["traceId"] = ctx.TraceIdentifier }
    ).ExecuteAsync(ctx);

    private static async Task CheckSession(CookieValidatePrincipalContext ctx)
    {
        var principal = ctx.Principal!;
        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var user = await db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new
            {
                u.Email,
                u.IsActive,
                u.RoleName,
                u.SecurityStamp,
                u.LockoutEnd,
                u.MustChangePassword,
                HasPassword = u.PasswordHash != null
            })
            .SingleOrDefaultAsync();
        if (user is { IsActive: true, SecurityStamp: not null, HasPassword: true }
            && ValidRole(user.RoleName) && user.Email == principal.Identity?.Name
            && (user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow)
            && user.SecurityStamp == principal.FindFirstValue("AspNet.Identity.SecurityStamp")
            && user.MustChangePassword == principal.HasClaim(Pending, "1")
            && (user.MustChangePassword || principal.IsInRole(user.RoleName!)))
            return;
        ctx.RejectPrincipal();
        await ctx.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
    }
}

// Chỉ cấp claim vai trò sau khi đổi xong mật khẩu tạm.
public sealed class StaffClaims(UserManager<AppUser> users, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<AppUser>(users, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(ClaimTypes.GivenName, user.FullName ?? user.Email));
        if (user.MustChangePassword) identity.AddClaim(new Claim(StaffAccess.Pending, "1"));
        else if (StaffAccess.ValidRole(user.RoleName)) identity.AddClaim(new Claim(ClaimTypes.Role, user.RoleName!));
        return identity;
    }
}

// Áp dụng tại máy chủ cho tất cả action trong Area Admin, kể cả khi nhập URL trực tiếp.
// Mọi controller Admin mới mặc định chỉ dành cho Admin cho tới khi được phân loại.
public sealed class AdminConvention : IControllerModelConvention
{
    public void Apply(ControllerModel controller)
    {
        if (!controller.RouteValues.TryGetValue("area", out var area) ||
            !string.Equals(area, "Admin", StringComparison.OrdinalIgnoreCase)) return;
        var type = controller.ControllerType.AsType();
        var policy = type == typeof(AccountController) ? StaffAccess.SignedIn
            : type == typeof(DashboardController) ? StaffAccess.Dashboard
            : type == typeof(ContactController) ? StaffAccess.SalesManage
            : type == typeof(CategoryController) || type == typeof(ProductController) ||
              type == typeof(ArticleController) || type == typeof(BannerController) ||
              type == typeof(ContentBlockController) || type == typeof(PartnerController)
                ? StaffAccess.ContentManage : StaffAccess.AdminOnly;
        controller.Filters.Add(new AuthorizeFilter(policy));
        controller.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        controller.Filters.Add(new ResponseCacheAttribute { NoStore = true, Location = ResponseCacheLocation.None });
    }
}

public sealed class StaffLog(AppDbContext db, IHttpContextAccessor accessor)
{
    public void Add(string action, string? actorId, string? target, string summary)
    {
        db.AuditLogs.Add(new AuditLog
        {
            Action = action,
            UserId = actorId,
            EntityName = "User",
            EntityId = target,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = actorId,
            IpAddress = accessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
            Summary = summary
        });
    }
}
