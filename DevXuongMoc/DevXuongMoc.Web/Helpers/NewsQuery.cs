using DevXuongMoc.Domain.Entities;
using DevXuongMoc.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DevXuongMoc.Web.Helpers;

public static class NewsQuery
{
    public static IQueryable<Article> Published(this IQueryable<Article> articles)
    {
        var now = DateTime.Now;
        return articles.AsNoTracking()
            .Where(a => a.Status == 1 && !a.IsDeleted && (a.PublishedAt == null || a.PublishedAt <= now))
            .OrderByDescending(a => a.PublishedAt ?? a.CreatedAt).ThenByDescending(a => a.Id);
    }

    public static async Task<List<NewsCardViewModel>> CardsAsync(this IQueryable<Article> articles)
    {
        var rows = await articles.Select(a => new { a.Id, a.Title, a.Slug, a.BodyHtml }).ToListAsync();
        return rows.Select(row =>
        {
            var content = PageContent.Read(row.BodyHtml);
            return new NewsCardViewModel
            {
                Title = row.Title, Slug = row.Slug,
                Excerpt = content.Text.Length <= 175 ? content.Text : content.Text[..172].TrimEnd() + "…",
                ThumbnailPath = content.Image ?? $"/images/news/{1 + (row.Id - 1) % 3}.jpg"
            };
        }).ToList();
    }
}
