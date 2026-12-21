using DevXuongMoc.Infrastructure.Data;
using AppUser = DevXuongMoc.Domain.Entities.User;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DevXuongMoc.Web.Security;

// Identity xử lý băm, xác thực, chính sách mật khẩu và số lần sai.
// Store chỉ ánh xạ tài khoản sang dbo.Users. Tên đăng nhập chính là email.
public sealed class StaffStore(AppDbContext db) :
    IUserPasswordStore<AppUser>, IUserSecurityStampStore<AppUser>,
    IUserLockoutStore<AppUser>
{
    public void Dispose() { } // DbContext do DI quản lý.
    public Task<string> GetUserIdAsync(AppUser u, CancellationToken ct) => Task.FromResult(u.Id);
    public Task<string?> GetUserNameAsync(AppUser u, CancellationToken ct) => Task.FromResult<string?>(u.Email);
    public Task SetUserNameAsync(AppUser u, string? name, CancellationToken ct)
    {
        u.Email = name ?? throw new ArgumentNullException(nameof(name));
        return Task.CompletedTask;
    }
    public Task<string?> GetNormalizedUserNameAsync(AppUser u, CancellationToken ct) => Task.FromResult(u.NormalizedEmail);
    public Task SetNormalizedUserNameAsync(AppUser u, string? name, CancellationToken ct)
    {
        u.NormalizedEmail = name;
        return Task.CompletedTask;
    }
    public Task<AppUser?> FindByNameAsync(string name, CancellationToken ct) =>
        db.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == name, ct);
    public Task<AppUser?> FindByIdAsync(string id, CancellationToken ct) =>
        db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);

    public async Task<IdentityResult> CreateAsync(AppUser u, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(u.Id)) u.Id = Guid.NewGuid().ToString();
        u.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        db.Users.Add(u);
        return await SaveAsync(ct);
    }
    public async Task<IdentityResult> UpdateAsync(AppUser u, CancellationToken ct)
    {
        // Chỉ cập nhật tài khoản, tránh ghi đè quan hệ bài viết và liên hệ.
        var entry = db.Entry(u);
        if (entry.State == EntityState.Detached)
        {
            entry.State = EntityState.Modified;
            entry.Property(x => x.CreatedAt).IsModified = false;
            entry.Property(x => x.CreatedBy).IsModified = false;
        }
        u.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        u.UpdatedAt = DateTime.UtcNow;
        return await SaveAsync(ct);
    }
    private async Task<IdentityResult> SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return IdentityResult.Success;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Gỡ các bản ghi xung đột trước khi trả kết quả cho Identity.
            foreach (var item in ex.Entries) item.State = EntityState.Detached;
            return IdentityResult.Failed(new IdentityErrorDescriber().ConcurrencyFailure());
        }
    }
    public Task<IdentityResult> DeleteAsync(AppUser u, CancellationToken ct) =>
        Task.FromResult(IdentityResult.Failed(new IdentityError
        {
            Code = "NoDelete",
            Description = "Chỉ được vô hiệu hóa tài khoản."
        }));
    public Task<string?> GetPasswordHashAsync(AppUser u, CancellationToken ct) => Task.FromResult(u.PasswordHash);
    public Task<bool> HasPasswordAsync(AppUser u, CancellationToken ct) => Task.FromResult(u.PasswordHash != null);
    public Task SetPasswordHashAsync(AppUser u, string? hash, CancellationToken ct)
    {
        u.PasswordHash = hash;
        return Task.CompletedTask;
    }
    public Task<string?> GetSecurityStampAsync(AppUser u, CancellationToken ct) => Task.FromResult(u.SecurityStamp);
    public Task SetSecurityStampAsync(AppUser u, string stamp, CancellationToken ct)
    {
        u.SecurityStamp = stamp;
        return Task.CompletedTask;
    }
    public Task<DateTimeOffset?> GetLockoutEndDateAsync(AppUser u, CancellationToken ct) => Task.FromResult(u.LockoutEnd);
    public Task SetLockoutEndDateAsync(AppUser u, DateTimeOffset? end, CancellationToken ct)
    {
        u.LockoutEnd = end;
        return Task.CompletedTask;
    }
    public Task<int> IncrementAccessFailedCountAsync(AppUser u, CancellationToken ct) => Task.FromResult(++u.AccessFailedCount);
    public Task<int> GetAccessFailedCountAsync(AppUser u, CancellationToken ct) => Task.FromResult(u.AccessFailedCount);
    public Task ResetAccessFailedCountAsync(AppUser u, CancellationToken ct)
    {
        u.AccessFailedCount = 0;
        return Task.CompletedTask;
    }
    public Task<bool> GetLockoutEnabledAsync(AppUser u, CancellationToken ct) => Task.FromResult(u.LockoutEnabled);
    public Task SetLockoutEnabledAsync(AppUser u, bool enabled, CancellationToken ct)
    {
        u.LockoutEnabled = enabled;
        return Task.CompletedTask;
    }
}
