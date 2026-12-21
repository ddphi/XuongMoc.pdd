using System.ComponentModel.DataAnnotations;
using DevXuongMoc.Infrastructure.Data;
using AppUser = DevXuongMoc.Domain.Entities.User;
using AuditLog = DevXuongMoc.Domain.Entities.AuditLog;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DevXuongMoc.Web.Security;

public static class StaffSetup
{
    public static async Task InitializeAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Lệnh khởi tạo chỉ chạy ở Development.");

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var identity = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var email = app.Configuration["FirstAdmin:Email"]?.Trim();
        var password = app.Configuration["FirstAdmin:Password"];
        var target = app.Configuration["FirstAdmin:Database"];
        if (string.IsNullOrWhiteSpace(target) || !string.Equals(target, db.Database.GetDbConnection().Database,
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("FirstAdmin:Database phải khớp tên CSDL của DefaultConnection.");
        if (string.IsNullOrWhiteSpace(email) || email.Length > 254 || !new EmailAddressAttribute().IsValid(email) ||
            string.IsNullOrEmpty(password) || password.Length > 128)
            throw new InvalidOperationException("Kiểm tra FirstAdmin:Email và FirstAdmin:Password trong User Secrets.");

        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (await db.Users.AnyAsync(u => u.RoleName == StaffAccess.Admin))
        {
            Console.WriteLine("Đã có Admin. Giữ nguyên tài khoản và mật khẩu.");
            return;
        }
        if (await db.Users.AnyAsync(u => u.Email.ToUpper() == email.ToUpper()))
            throw new InvalidOperationException("Email đã có trong Users. Hãy chọn một email Admin mới.");
        var admin = new AppUser
        {
            Id = Guid.NewGuid().ToString(),
            Email = email,
            FullName = "Quản trị viên",
            RoleName = StaffAccess.Admin,
            IsActive = true,
            LockoutEnabled = true,
            MustChangePassword = true,
            CreatedAt = DateTime.UtcNow
        };
        var created = await identity.CreateAsync(admin, password);
        if (!created.Succeeded)
            throw new InvalidOperationException("Không thể tạo Admin. Kiểm tra email, mật khẩu (10–128 ký tự, hoa, thường, số).");
        db.AuditLogs.Add(new AuditLog
        {
            EntityName = "User",
            EntityId = admin.Id,
            Action = "Create",
            Summary = "Khởi tạo Admin đầu tiên.",
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        Console.WriteLine("Đã tạo Admin. Gỡ thông tin FirstAdmin và chạy lại ứng dụng bình thường.");
    }
}
