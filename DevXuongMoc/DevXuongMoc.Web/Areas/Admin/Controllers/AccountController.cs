using DevXuongMoc.Infrastructure.Data;
using AppUser = DevXuongMoc.Domain.Entities.User;
using DevXuongMoc.Web.Areas.Admin.Models;
using DevXuongMoc.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DevXuongMoc.Web.Areas.Admin.Controllers;

[Area("Admin")]
public sealed class AccountController(UserManager<AppUser> users, SignInManager<AppUser> signIn,
    AppDbContext db, StaffLog audit) : Controller
{
    [AllowAnonymous, HttpGet("/admin/dang-nhap")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return Next(null);
        return View(new LoginForm { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
    }

    [AllowAnonymous, HttpPost("/admin/dang-nhap"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromForm] LoginForm form)
    {
        if (User.Identity?.IsAuthenticated == true) return Next(null);
        var account = ModelState.IsValid ? await users.FindByNameAsync(form.Email.Trim()) : null;
        var valid = account is { IsActive: true, PasswordHash: not null, SecurityStamp: not null }
            && StaffAccess.ValidRole(account.RoleName)
            && (await signIn.CheckPasswordSignInAsync(account, form.Password, lockoutOnFailure: true)).Succeeded;

        // Chỉ cấp cookie sau khi đã lưu nhật ký, không ghi thông tin đăng nhập vào log.
        if (account != null) db.Entry(account).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
        audit.Add("Login", account?.Id, account?.Id, valid ? "Đăng nhập thành công." : "Đăng nhập thất bại.");
        await db.SaveChangesAsync();
        if (!valid)
        {
            ModelState.Clear();
            ModelState.AddModelError("", "Email hoặc mật khẩu không đúng");
            form.Password = "";
            return View(form);
        }
        await signIn.SignInAsync(account!, isPersistent: false);
        if (account!.MustChangePassword) return RedirectToAction(nameof(Profile));
        return Next(form.ReturnUrl);
    }

    private IActionResult Next(string? url)
    {
        if (User.HasClaim(StaffAccess.Pending, "1")) return RedirectToAction(nameof(Profile));
        if (!string.IsNullOrEmpty(url) && Url.IsLocalUrl(url)) return LocalRedirect(url);
        return LocalRedirect("~/admin");
    }

    [HttpPost("/admin/dang-xuat"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var id = users.GetUserId(User);
        await signIn.SignOutAsync();
        audit.Add("Logout", id, id, "Đăng xuất.");
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet("/admin/ho-so")]
    public async Task<IActionResult> Profile()
    {
        var user = await users.GetUserAsync(User);
        if (user == null) return Challenge();
        return View(new ProfileForm { FullName = user.FullName ?? user.Email });
    }

    [HttpPost("/admin/ho-so"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile([FromForm] ProfileForm form)
    {
        var user = await users.GetUserAsync(User);
        if (user == null) return Challenge();
        var changing = !string.IsNullOrEmpty(form.NewPassword);
        if (user.MustChangePassword && !changing)
            ModelState.AddModelError("", "Bạn phải đặt mật khẩu mới trước khi vào quản trị.");
        if (changing && form.CurrentPassword == form.NewPassword)
            ModelState.AddModelError("", "Mật khẩu mới phải khác mật khẩu hiện tại.");
        if (form.FullName?.Trim().Length < 2) ModelState.AddModelError("", "Họ tên quá ngắn.");
        if (!ModelState.IsValid) return View(form);
        var verified = await signIn.CheckPasswordSignInAsync(user, form.CurrentPassword, lockoutOnFailure: true);
        if (!verified.Succeeded)
        {
            if (verified.IsLockedOut)
            {
                await signIn.SignOutAsync();
                return RedirectToAction(nameof(Login));
            }
            ModelState.AddModelError("", "Mật khẩu hiện tại chưa đúng.");
            return View(form);
        }

        user.FullName = form.FullName!.Trim();
        var id = user.Id;
        user.UpdatedBy = id;
        audit.Add("Update", id, id, changing ? "Đổi mật khẩu và cập nhật hồ sơ." : "Cập nhật hồ sơ.");
        IdentityResult result;
        if (changing)
        {
            user.MustChangePassword = false;
            result = await users.ChangePasswordAsync(user, form.CurrentPassword, form.NewPassword!);
        }
        else result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Chưa lưu được. Kiểm tra quy tắc mật khẩu hoặc tải lại trang nếu dữ liệu đã đổi.");
            return View(form);
        }
        await signIn.RefreshSignInAsync(user);
        TempData["ProfileOk"] = "Đã lưu hồ sơ. Bạn có thể tiếp tục làm việc.";
        return RedirectToAction(nameof(Profile));
    }
}
