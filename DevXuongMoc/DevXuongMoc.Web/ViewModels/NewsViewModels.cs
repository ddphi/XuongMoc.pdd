using Microsoft.AspNetCore.Html;

namespace DevXuongMoc.Web.ViewModels;

public record NewsListViewModel(List<NewsCardViewModel> Articles, int Page, int TotalPages);
public record ArticleViewModel(string Title, HtmlString Content, List<NewsCardViewModel> Latest);
