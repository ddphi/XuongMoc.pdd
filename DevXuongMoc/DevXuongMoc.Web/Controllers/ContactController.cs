using System.Text.RegularExpressions;
using DevXuongMoc.Domain.Entities;
using DevXuongMoc.Infrastructure.Data;
using DevXuongMoc.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevXuongMoc.Web.Controllers;

[Route("lien-he")]
public class ContactController(AppDbContext db, ILogger<ContactController> logger) : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View(new ContactViewModel());

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ContactViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var message = $"Họ tên: {model.FullName.Trim()}\nEmail: {model.Email.Trim()}\nSố điện thoại: {model.Phone.Trim()}\nNội dung: {model.Message.Trim()}";
        if (!await Save(0, message))
        {
            ModelState.AddModelError("", "Chưa thể lưu liên hệ. Bạn vui lòng thử lại sau.");
            return View(model);
        }
        TempData["ContactSuccess"] = "Hoàng Hoan đã nhận được liên hệ của bạn. Cảm ơn bạn!";
        return Redirect("/lien-he#contact-form");
    }

    [HttpPost("tu-van-nhanh")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickLead(string? contactInfo)
    {
        var value = contactInfo?.Trim() ?? "";
        if (value.Length > 200 || (!Regex.IsMatch(value, ContactViewModel.EmailPattern)
            && !Regex.IsMatch(value, ContactViewModel.PhonePattern)))
            return BadRequest(new { message = "Vui lòng nhập email hoặc số điện thoại hợp lệ." });

        if (!await Save(2, "Yêu cầu tư vấn nhanh: " + value))
            return StatusCode(503, new { message = "Chưa thể lưu yêu cầu. Bạn vui lòng thử lại sau." });
        return Ok(new { message = "Đã nhận thông tin! Hoàng Hoan sẽ liên hệ với bạn." });
    }

    private async Task<bool> Save(byte type, string message)
    {
        db.ContactRequests.Add(new ContactRequest
        {
            Type = type, Status = 0, Message = message, CreatedAt = DateTime.Now,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
        });
        try { await db.SaveChangesAsync(); return true; }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Không lưu được yêu cầu liên hệ loại {Type}", type);
            return false;
        }
    }
}
