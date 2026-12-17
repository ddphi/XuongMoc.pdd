using DevXuongMoc.Web.Helpers;
using DevXuongMoc.Infrastructure.Data;
using DevXuongMoc.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevXuongMoc.Web.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var categories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsVisible)
            .OrderBy(c => c.SortOrder)
            .Take(8)
            .Select(c => new CategoryItemViewModel
            {
                Name = c.Name,
                Slug = c.Slug,
                IconPath = string.IsNullOrWhiteSpace(c.IconPath) ? "/images/icons/cat-default.png" : c.IconPath
            })
            .ToListAsync();

        var featuredProducts = await _context.Products.Visible().Where(p => p.IsFeatured)
            .OrderByDescending(p => p.Id).Take(8).Select(ProductQuery.Card).ToListAsync();

        var latestNews = await _context.Articles.Published().Take(4).CardsAsync();

        var partners = await _context.Partners
            .AsNoTracking()
            .Where(p => p.IsVisible && p.ShowOnHome)
            .OrderBy(p => p.Id)
            .Take(7)
            .Select(p => new PartnerItemViewModel
            {
                Name = p.Name,
                LogoPath = p.LogoPath ?? "/images/logo.png"
            })
            .ToListAsync();

        var vm = new HomeViewModel
        {
            Categories = categories,
            FeaturedProducts = featuredProducts,
            LatestNews = latestNews,
            Partners = partners
        };

        return View(vm);
    }

    [Route("Home/Error")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error() => View(new Models.ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
}
