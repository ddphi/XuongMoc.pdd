using DevXuongMoc.Domain.Entities;

namespace DevXuongMoc.Web.ViewModels;

public record ProductDetailsViewModel(Product Product, List<ProductImage> Images,
    List<ProductVariant> Variants, List<ProductCardViewModel> Related);
