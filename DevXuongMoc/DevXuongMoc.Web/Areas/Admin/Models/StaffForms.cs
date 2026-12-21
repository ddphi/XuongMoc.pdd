using System.ComponentModel.DataAnnotations;

namespace DevXuongMoc.Web.Areas.Admin.Models;

public sealed class LoginForm
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";
    [Required, StringLength(128), DataType(DataType.Password)]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public sealed class ProfileForm
{
    [Required(ErrorMessage = "Nhập họ tên."), StringLength(100, MinimumLength = 2, ErrorMessage = "Họ tên từ 2 đến 100 ký tự.")]
    public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Nhập mật khẩu hiện tại."), DataType(DataType.Password), StringLength(128)]
    public string CurrentPassword { get; set; } = "";
    [DataType(DataType.Password), StringLength(128)]
    public string? NewPassword { get; set; }
    [DataType(DataType.Password), Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu nhập lại chưa khớp.")]
    public string? Confirmation { get; set; }
}

public sealed class StaffForm
{
    public string? Id { get; set; }
    public string? Version { get; set; }
    [Required(ErrorMessage = "Nhập họ tên."), StringLength(100, MinimumLength = 2, ErrorMessage = "Họ tên từ 2 đến 100 ký tự.")]
    public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(254)]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "Chọn vai trò.")]
    public string RoleName { get; set; } = "";
    public bool IsActive { get; set; } = true;
    [StringLength(128), DataType(DataType.Password)]
    public string? TemporaryPassword { get; set; }
}

public sealed record StaffRow(string Id, string? FullName, string Email, string? RoleName,
    bool IsActive, bool Pending, DateTimeOffset? LockoutEnd);
