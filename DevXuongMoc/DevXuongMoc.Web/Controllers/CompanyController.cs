using DevXuongMoc.Infrastructure.Data;
using DevXuongMoc.Web.Helpers;
using DevXuongMoc.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevXuongMoc.Web.Controllers;

public class CompanyController(AppDbContext db) : Controller
{
    [HttpGet("/gioi-thieu")]
    public async Task<IActionResult> About() => View(await Blocks(2));

    [HttpGet("/doi-tac")]
    public async Task<IActionResult> Partners()
    {
        var rows = await db.Partners.AsNoTracking().Where(p => p.IsVisible).OrderBy(p => p.Id).ToListAsync();
        var content = await Blocks(3);
        var partners = rows.Select(p => new PartnerItemViewModel
        {
            Name = p.Name, LogoPath = p.LogoPath ?? "",
            Description = content.GetValueOrDefault($"Partner_{p.Id}") ?? ""
        }).ToList();
        return View(partners);
    }

    private async Task<Dictionary<string, string>> Blocks(byte group)
    {
        var rows = await db.ContentBlocks.AsNoTracking().Where(c => c.Group == group)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToListAsync();
        return rows.Where(c => !string.IsNullOrWhiteSpace(c.ContentHtml))
            .GroupBy(c => c.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().ContentHtml!, StringComparer.OrdinalIgnoreCase);
    }
}
