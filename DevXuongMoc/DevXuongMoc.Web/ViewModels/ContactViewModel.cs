using System.ComponentModel.DataAnnotations;

namespace DevXuongMoc.Web.ViewModels;

public class ContactViewModel
{
    [Required(ErrorMessage = "Bạn hãy nhập họ tên.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Họ tên cần từ 2 đến 100 ký tự.")]
    [RegularExpression(@"^[^\r\n]+$", ErrorMessage = "Họ tên không hợp lệ.")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Bạn hãy nhập email.")]
    [MaxLength(200, ErrorMessage = "Email tối đa 200 ký tự.")]
    [RegularExpression(EmailPattern, ErrorMessage = "Email chưa đúng định dạng.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Bạn hãy nhập số điện thoại.")]
    [RegularExpression(PhonePattern, ErrorMessage = "Vui lòng nhập số điện thoại từ 9 đến 15 chữ số.")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Bạn hãy nhập nội dung liên hệ.")]
    [MaxLength(1500, ErrorMessage = "Nội dung tối đa 1.500 ký tự.")]
    public string Message { get; set; } = "";

    public const string EmailPattern = @"^[^\s@]+@[^\s@.]+(?:\.[^\s@.]+)+$";
    public const string PhonePattern = @"^\+?[0-9](?:[ .-]?[0-9]){8,14}$";
}
