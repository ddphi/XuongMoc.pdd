using DevXuongMoc.Infrastructure.Data;
using DevXuongMoc.Web.Helpers;
using DevXuongMoc.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevXuongMoc.Web.Controllers;

[Route("san-pham")]
public class ProductsController(AppDbContext db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var banners = await db.Banners.AsNoTracking()
            .Where(b => b.IsActive && b.Placement == 2 && (b.StartsAt == null || b.StartsAt <= now)
                && (b.EndsAt == null || b.EndsAt >= now))
            .OrderBy(b => b.Id)
            .Select(b => new BannerItemViewModel
            {
                Id = b.Id, ImageUrl = b.ImagePath ?? "/images/banner-sanpham.jpg", LinkUrl = b.LinkUrl
            }).ToListAsync();

        var categories = await db.Categories.AsNoTracking().Where(c => c.IsVisible)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Id)
            .Select(c => new CategoryProductBlockViewModel
            {
                CategoryId = c.Id, CategoryName = c.Name, CategorySlug = c.Slug,
                Products = c.Products.AsQueryable().Where(p => !p.IsDeleted && p.Status == 1)
                    .OrderByDescending(p => p.Id).Take(4).Select(ProductQuery.Card).ToList()
            }).ToListAsync();
        return View(new ProductOverviewViewModel { Banners = banners, CategoryBlocks = categories });
    }

    [HttpGet("{danhMuc}")]
    public async Task<IActionResult> Category(string danhMuc, string? price, string sort = "newest", int page = 1)
    {
        var category = await db.Categories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Slug == danhMuc && c.IsVisible);
        if (category == null) return NotFound();

        const int pageSize = 12;
        var cards = db.Products.Visible().Where(p => p.CategoryId == category.Id).Select(ProductQuery.Card);
        cards = price switch
        {
            "under-5m" => cards.Where(p => p.SalePrice > 0 && p.SalePrice < 5_000_000),
            "5m-10m" => cards.Where(p => p.SalePrice >= 5_000_000 && p.SalePrice <= 10_000_000),
            "10m-15m" => cards.Where(p => p.SalePrice > 10_000_000 && p.SalePrice <= 15_000_000),
            "over-15m" => cards.Where(p => p.SalePrice > 15_000_000),
            _ => cards
        };
        cards = sort switch
        {
            "popular" => cards.OrderByDescending(p => p.ViewCount).ThenByDescending(p => p.Id),
            "price-desc" => cards.OrderByDescending(p => p.SalePrice).ThenByDescending(p => p.Id),
            "price-asc" => cards.OrderBy(p => p.SalePrice).ThenByDescending(p => p.Id),
            _ => cards.OrderByDescending(p => p.Id)
        };

        var count = await cards.CountAsync();
        var pages = (int)Math.Ceiling(count / (double)pageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pages));
        var model = new CategoryProductsViewModel
        {
            CategoryId = category.Id, CategoryName = category.Name, CategorySlug = category.Slug,
            SelectedPrice = price, SelectedSort = sort, CurrentPage = page, TotalPages = pages,
            TotalItems = count, Products = await cards.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync()
        };
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return PartialView("_CategoryProductList", model);
        return View(model);
    }

    [HttpGet("{danhMuc}/{slug}")]
    public async Task<IActionResult> Details(string danhMuc, string slug)
    {
        var product = await db.Products.Visible().Include(p => p.Category)
            .Include(p => p.ProductImages).Include(p => p.ProductVariants).AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Slug == slug && p.Category.Slug == danhMuc);
        if (product == null) return NotFound();

        await db.Products.Where(p => p.Id == product.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.ViewCount, p => p.ViewCount + 1));
        var related = await db.Products.Visible()
            .Where(p => p.CategoryId == product.CategoryId && p.Id != product.Id)
            .OrderByDescending(p => p.ViewCount).ThenByDescending(p => p.Id)
            .Take(4).Select(ProductQuery.Card).ToListAsync();

        return View(new ProductDetailsViewModel(product,
            product.ProductImages.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.Id).ToList(),
            product.ProductVariants.OrderByDescending(v => v.IsDefault).ThenBy(v => v.Id).ToList(), related));
    }
}
