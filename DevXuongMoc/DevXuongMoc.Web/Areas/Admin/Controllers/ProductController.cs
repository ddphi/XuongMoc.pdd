using DevXuongMoc.Domain.Entities;
using DevXuongMoc.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace DevXuongMoc.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ProductController : Controller
    {
        private readonly AppDbContext _context;

        public ProductController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Danh sách sản phẩm (Chỉ lấy những sản phẩm chưa bị xóa mềm)
        public async Task<IActionResult> Index()
        {
            var products = await _context.Products
                .Include(p => p.Category) // Lấy kèm thông tin Danh mục
                .Include(p => p.ProductImages) // Lấy kèm thông tin Ảnh sản phẩm
                .Where(p => !p.IsDeleted) // Chỉ lấy sản phẩm chưa bị xóa
                .ToListAsync();
            return View(products);
        }

        // GET: Admin/Product/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.ProductImages)
                .Include(p => p.ProductVariants)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (product == null || product.IsDeleted) return NotFound();

            return View(product);
        }

        // 2. GET
        public IActionResult Create()
        {
            //do du lieu danh muc vao select
            ViewBag.Categories = new SelectList(_context.Categories, "Id", "Name");
            return View();
        }

        // POST: Thêm mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,CategoryId,Name,Slug,ShortDescription,ShortSpec,Spec,Care,Warranty,Commitment,Features,WarrantyMonths,Status,IsFeatured")] Product product, List<IFormFile> ImageFiles)
        {
            ModelState.Remove("Category");
            ModelState.Remove("Slug");
            ModelState.Remove("Variants");
            ModelState.Remove("Images");

            if (string.IsNullOrEmpty(product.Slug))
            {
                product.Slug = GenerateSlug(product.Name);
            }

            if (_context.Products.Any(p => p.Slug == product.Slug && !p.IsDeleted))
            {
                ModelState.AddModelError("Slug", "Đường dẫn (Slug) này đã tồn tại!");
            }



            if (ModelState.IsValid)
            {
                product.CreatedAt = DateTime.Now;
                product.IsDeleted = false;
                product.ViewCount = 0;
                product.Rating = 0;

                //phan su ly anh san pham
                if (ImageFiles != null && ImageFiles.Count > 0)
                {
                    string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "products");
                    if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                    bool isFirstImage = true;
                    foreach (var file in ImageFiles)
                    {
                        if (file.Length > 0)
                        {
                            // Tạo tên file ngẫu nhiên
                            string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                            string filePath = Path.Combine(uploadDir, fileName);

                            using (var stream = new FileStream(filePath, FileMode.Create))
                            {
                                await file.CopyToAsync(stream);
                            }

                            // Thêm vào danh sách ảnh của sản phẩm
                            product.ProductImages.Add(new ProductImage
                            {
                                Path = "/uploads/products/" + fileName,
                                AltText = product.Name, //lay ten sna pham lam mac dinh
                                IsPrimary = isFirstImage, // Ảnh đầu tiên làm ảnh đại diện
                                CreatedAt = DateTime.Now
                            });
                            isFirstImage = false;
                        }
                    }
                }

                _context.Add(product);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Categories = new SelectList(_context.Categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // 3. GET: Chỉnh sửa
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products
            .Include(p => p.ProductImages)
            .Include(p => p.ProductVariants)
            .FirstOrDefaultAsync(p => p.Id == id);
            if (product == null || product.IsDeleted) return NotFound();

            ViewBag.Categories = new SelectList(_context.Categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // POST: Chỉnh sửa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,CategoryId,Name,Slug,ShortDescription,ShortSpec,Spec,Care,Warranty,Commitment,Features,WarrantyMonths,Status,IsFeatured")] Product product, List<IFormFile> ImageFiles)
        {
            if (id != product.Id) return NotFound();

            ModelState.Remove("Category");
            ModelState.Remove("Slug");
            ModelState.Remove("Variants");
            ModelState.Remove("ProductImages");

            if (string.IsNullOrEmpty(product.Slug))
            {
                product.Slug = GenerateSlug(product.Name);
            }

            if (ModelState.IsValid)
            {
                try
                {
                    product.UpdatedAt = DateTime.Now;
                    _context.Update(product);
                    var entry = _context.Entry(product);
                    entry.Property(x => x.CreatedAt).IsModified = false;
                    entry.Property(x => x.CreatedBy).IsModified = false;
                    entry.Property(x => x.Rating).IsModified = false;
                    entry.Property(x => x.ViewCount).IsModified = false;
                    entry.Property(x => x.IsDeleted).IsModified = false;
                    if (ImageFiles != null && ImageFiles.Count > 0)
                    {
                        string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "products");
                        if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                        // Kiểm tra xem sản phẩm đã có ảnh đại diện chưa
                        bool hasPrimary = _context.ProductImages.Any(i => i.ProductId == product.Id && i.IsPrimary);

                        foreach (var file in ImageFiles)
                        {
                            if (file.Length > 0)
                            {
                                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                                string filePath = Path.Combine(uploadDir, fileName);

                                using (var stream = new FileStream(filePath, FileMode.Create))
                                {
                                    await file.CopyToAsync(stream);
                                }

                                // Thêm ảnh mới vào DB
                                _context.ProductImages.Add(new ProductImage
                                {
                                    ProductId = product.Id,
                                    Path = "/uploads/products/" + fileName,
                                    AltText = product.Name,
                                    IsPrimary = !hasPrimary, // Nếu chưa có ảnh nào thì ảnh này làm đại diện
                                    CreatedAt = DateTime.Now
                                });
                                hasPrimary = true; // Các ảnh tiếp theo không làm đại diện nữa
                            }
                        }
                    }
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Categories = new SelectList(_context.Categories, "Id", "Name", product.CategoryId);
            return View(product);
        }


        // post : thêm biến thể mới 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVariant(int ProductId, string MaterialName, decimal OriginalPrice, decimal SalePrice)
        {
            if (ModelState.IsValid)
            {
                var variant = new ProductVariant
                {
                    ProductId = ProductId,
                    MaterialName = MaterialName,
                    OriginalPrice = OriginalPrice,
                    SalePrice = SalePrice,
                    CreatedAt = DateTime.Now
                };
                _context.ProductVariants.Add(variant);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Edit), new { id = ProductId });
            }
            return RedirectToAction(nameof(Edit), new { id = ProductId });
        }
        //delete variant

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteImage(int id)
        {
            var image = await _context.ProductImages.FindAsync(id);
            if (image == null) return NotFound();

            int productId = image.ProductId;

            // Xóa file vật lý trong thư mục wwwroot
            if (!string.IsNullOrEmpty(image.Path))
            {
                // Chuyển đường dẫn web ("/uploads/...") thành đường dẫn vật lý trên ổ cứng
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", image.Path.TrimStart('/'));

                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            // Xóa trong Database
            _context.ProductImages.Remove(image);
            await _context.SaveChangesAsync();

            // Nếu ảnh bị xóa là ảnh đại diện (IsPrimary), chọn ảnh còn lại làm đại diện
            if (image.IsPrimary)
            {
                var nextImage = await _context.ProductImages
                    .FirstOrDefaultAsync(i => i.ProductId == productId);

                if (nextImage != null)
                {
                    nextImage.IsPrimary = true;
                    _context.Update(nextImage);
                    await _context.SaveChangesAsync();
                }
            }

            TempData["Success"] = "Đã xóa ảnh thành công!";
            return RedirectToAction(nameof(Edit), new { id = productId });
        }

        // 4. POST: Soft Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                product.IsDeleted = true;
                product.UpdatedAt = DateTime.Now;
                _context.Update(product);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }

        private string GenerateSlug(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            text = text.ToLowerInvariant();
            Regex regex = new Regex("\\p{IsCombiningDiacriticalMarks}+");
            string temp = text.Normalize(System.Text.NormalizationForm.FormD);
            temp = regex.Replace(temp, String.Empty).Replace('\u0111', 'd').Replace('\u0110', 'D');
            temp = Regex.Replace(temp, @"[^a-z0-9\s-]", "");
            temp = Regex.Replace(temp, @"\s+", "-").Trim();
            return temp;
        }
    }
}