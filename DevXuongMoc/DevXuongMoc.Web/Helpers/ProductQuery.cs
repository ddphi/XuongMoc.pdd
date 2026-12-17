using DevXuongMoc.Domain.Entities;
using DevXuongMoc.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace DevXuongMoc.Web.Helpers;

public static class ProductQuery
{
    public static IQueryable<Product> Visible(this IQueryable<Product> source) =>
        source.AsNoTracking().Where(p => p.Status == 1 && !p.IsDeleted && p.Category.IsVisible);

    // Dùng cùng một biến thể mặc định ở trang chủ, danh mục và chi tiết.
    public static readonly Expression<Func<Product, ProductCardViewModel>> Card = p => new ProductCardViewModel
    {
        Id = p.Id, Name = p.Name, Slug = p.Slug, CategorySlug = p.Category.Slug,
        Rating = p.Rating, ViewCount = p.ViewCount, ShortSpec = p.ShortSpec,
        ThumbnailPath = p.ProductImages.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.Id)
            .Select(i => i.Path).FirstOrDefault() ?? "/images/no-image.png",
        AltText = p.ProductImages.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.Id)
            .Select(i => i.AltText).FirstOrDefault() ?? p.Name,
        OriginalPrice = p.ProductVariants.OrderByDescending(v => v.IsDefault).ThenBy(v => v.Id)
            .Select(v => v.OriginalPrice).FirstOrDefault(),
        SalePrice = p.ProductVariants.OrderByDescending(v => v.IsDefault).ThenBy(v => v.Id)
            .Select(v => v.SalePrice).FirstOrDefault()
    };
}
