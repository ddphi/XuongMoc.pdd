using DevXuongMoc.Infrastructure.Data;
using DevXuongMoc.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DevXuongMoc.Web.Areas.Admin.Controllers;

[Area("Admin")]
public sealed class DashboardController(AppDbContext db, IAuthorizationService auth) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cards = new Dictionary<string, int>();
        if ((await auth.AuthorizeAsync(User, StaffAccess.ContentManage)).Succeeded)
        {
            var now = DateTime.Now;
            cards["Sản phẩm đã đăng"] = await db.Products.CountAsync(x => !x.IsDeleted && x.Status == 1);
            cards["Danh mục"] = await db.Categories.CountAsync();
            cards["Bài viết đã đăng"] = await db.Articles.CountAsync(x =>
                !x.IsDeleted && x.Status == 1 && x.PublishedAt <= now);
        }
        if ((await auth.AuthorizeAsync(User, StaffAccess.SalesManage)).Succeeded)
        {
            var myId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            cards["Liên hệ mới"] = await db.ContactRequests.CountAsync(c => c.Status == 0);
            cards["Tôi đang xử lý"] = await db.ContactRequests.CountAsync(c => c.Status == 1 && c.AssignedToId == myId);
        }
        return View(cards);
    }
}
