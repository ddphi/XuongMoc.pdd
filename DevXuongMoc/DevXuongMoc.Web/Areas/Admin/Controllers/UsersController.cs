using System.Security.Cryptography;
using DevXuongMoc.Infrastructure.Data;
using AppUser = DevXuongMoc.Domain.Entities.User;
using DevXuongMoc.Web.Areas.Admin.Models;
using DevXuongMoc.Web.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevXuongMoc.Web.Areas.Admin.Controllers;

[Area("Admin"), Route("admin/nguoi-dung")]
public sealed class UsersController(AppDbContext db, UserManager<AppUser> users, StaffLog audit) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var rows = await db.Users.AsNoTracking().OrderBy(u => u.Email)
            .Select(u => new StaffRow(u.Id, u.FullName, u.Email, u.RoleName, u.IsActive,
                u.MustChangePassword, u.LockoutEnd)).ToListAsync();
        return View(rows);
    }

    [HttpGet("tao")]
    public IActionResult Create() => View("Form", new StaffForm());

    [HttpGet("sua/{id}")]
    public async Task<IActionResult> Edit(string id)
    {
        var u = await users.FindByIdAsync(id);
        if (u == null || !StaffAccess.ValidRole(u.RoleName)) return NotFound();
        return View("Form", new StaffForm
        {
            Id = u.Id,
            FullName = u.FullName ?? "",
            Email = u.Email,
            RoleName = u.RoleName!,
            Version = u.ConcurrencyStamp,
            IsActive = u.IsActive
        });
    }

    [HttpPost("luu"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([FromForm] StaffForm form)
    {
        var create = string.IsNullOrWhiteSpace(form.Id);
        if (!StaffAccess.ValidRole(form.RoleName)) ModelState.AddModelError("", "Vai trò không hợp lệ.");
        if (form.FullName?.Trim().Length < 2) ModelState.AddModelError("", "Họ tên quá ngắn.");
        if (create && string.IsNullOrWhiteSpace(form.TemporaryPassword))
            ModelState.AddModelError("", "Nhập mật khẩu tạm cho tài khoản mới.");
        if (!ModelState.IsValid) return View("Form", form);
        var actor = users.GetUserId(User)!;
        // Giữ quyền của người đang thao tác đến lúc ghi xong. Hai Admin không thể
        // đồng thời vô hiệu hóa lẫn nhau và làm mất toàn bộ quyền quản trị.
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (!await db.Users.AnyAsync(x => x.Id == actor && x.RoleName == StaffAccess.Admin
                && x.IsActive && !x.MustChangePassword)) return Forbid();
        var email = form.Email.Trim();
        var normalized = users.NormalizeName(email);
        var u = create
            ? new AppUser
            {
                Id = Guid.NewGuid().ToString(),
                LockoutEnabled = true,
                MustChangePassword = true,
                CreatedBy = actor
            }
            : await users.FindByIdAsync(form.Id!);
        if (u == null || (!create && !StaffAccess.ValidRole(u.RoleName))) return NotFound();

        if (!create && (u.ConcurrencyStamp == null || form.Version != u.ConcurrencyStamp))
            return Conflict("Tài khoản đã thay đổi. Hãy tải lại trang.");
        if (u.Id == actor && (!form.IsActive || form.RoleName != StaffAccess.Admin))
            return Invalid(form, "Bạn không thể tự khóa hoặc tự hạ quyền.");
        if (!create && u.RoleName == StaffAccess.Admin && u.IsActive &&
            (!form.IsActive || form.RoleName != StaffAccess.Admin))
        {
            if (!await db.Users.AnyAsync(x => x.Id != u.Id && x.RoleName == StaffAccess.Admin && x.IsActive))
                return Invalid(form, "Phải giữ lại ít nhất một Admin đang hoạt động.");
        }
        if (await db.Users.AnyAsync(x => x.Id != u.Id &&
            (x.NormalizedEmail == normalized || x.Email.ToUpper() == normalized)))
            return Invalid(form, "Email này đã được sử dụng.");

        u.FullName = form.FullName!.Trim();
        u.Email = email;
        u.RoleName = form.RoleName;
        u.IsActive = form.IsActive;
        if (create) u.CreatedAt = DateTime.UtcNow;
        else
        {
            u.SecurityStamp = Guid.NewGuid().ToString("N");
            u.UpdatedBy = actor;
        }

        audit.Add(create ? "Create" : "Update", actor, u.Id,
            $"Lưu tài khoản. Vai trò {u.RoleName}. Trạng thái {(u.IsActive ? "hoạt động" : "vô hiệu hóa")}.");
        try
        {
            var result = create ? await users.CreateAsync(u, form.TemporaryPassword!) : await users.UpdateAsync(u);
            if (!result.Succeeded) return Invalid(form, "Kiểm tra email, chính sách mật khẩu hoặc tải lại phiên bản mới.");
        }
        catch (DbUpdateException)
        {
            return Invalid(form, "Không lưu được tài khoản. Kiểm tra email trùng hoặc kết nối SQL Server.");
        }
        await tx.CommitAsync();
        TempData["StaffOk"] = "Đã lưu tài khoản. Tài khoản vừa chỉnh sửa cần đăng nhập lại.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("dat-lai/{id}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Reset(string id, [FromForm] string version)
    {
        var actor = users.GetUserId(User);
        var u = await users.FindByIdAsync(id);
        if (u == null || !StaffAccess.ValidRole(u.RoleName)) return NotFound();
        if (actor == u.Id) return BadRequest("Hãy đổi mật khẩu của bạn tại Hồ sơ.");
        if (u.ConcurrencyStamp == null || u.ConcurrencyStamp != version)
            return Conflict("Tài khoản đã thay đổi. Hãy tải lại trang.");
        var temp = "Aa1!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        var token = await users.GeneratePasswordResetTokenAsync(u);
        u.MustChangePassword = true;
        u.AccessFailedCount = 0;
        u.LockoutEnd = null;
        u.UpdatedBy = actor;
        audit.Add("Update", actor, u.Id, "Cấp lại mật khẩu tạm.");
        if (!(await users.ResetPasswordAsync(u, token, temp)).Succeeded)
            return Conflict("Không đặt lại được mật khẩu. Hãy tải lại trang.");
        Response.Headers.CacheControl = "no-store";
        return View("Reset", temp);
    }

    private IActionResult Invalid(StaffForm form, string text)
    {
        ModelState.AddModelError("", text);
        form.TemporaryPassword = null;
        return View("Form", form);
    }
}
