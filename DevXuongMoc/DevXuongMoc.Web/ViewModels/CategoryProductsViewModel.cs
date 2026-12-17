namespace DevXuongMoc.Web.ViewModels;

public class CategoryProductsViewModel
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string CategorySlug { get; set; } = string.Empty;

    // Trạng thái lọc & sắp xếp
    public string? SelectedPrice { get; set; }
    public string SelectedSort { get; set; } = "newest";

    // Phân trang (12 sản phẩm / trang)
    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalItems { get; set; }

    public List<ProductCardViewModel> Products { get; set; } = new();
}