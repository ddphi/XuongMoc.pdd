using DevXuongMoc.Infrastructure.Data;
using DevXuongMoc.Web.Helpers;
using DevXuongMoc.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevXuongMoc.Web.Controllers;

[Route("tin-tuc")]
public class NewsController(AppDbContext db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1)
    {
        const int size = 9;
        var query = db.Articles.Published();
        var pages = (int)Math.Ceiling(await query.CountAsync() / (double)size);
        page = Math.Clamp(page, 1, Math.Max(pages, 1));
        var cards = await query.Skip((page - 1) * size).Take(size).CardsAsync();
        return View(new NewsListViewModel(cards, page, pages));
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var articles = db.Articles.Published();
        var article = await articles.FirstOrDefaultAsync(a => a.Slug == slug);
        if (article == null) return NotFound();
        var latest = await articles.Where(a => a.Id != article.Id).Take(3).CardsAsync();
        return View(new ArticleViewModel(article.Title, PageContent.Read(article.BodyHtml).Html, latest));
    }
}
