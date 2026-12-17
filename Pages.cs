using EPiServer.Filters;
using EPiServer.Applications;
using EPiServer.Web.Mvc;
using EPiServer.Web.Routing;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Models;

namespace Portfolio;

public class PortfolioController : PageController<PortfolioPage>
{
    public IActionResult Index(PortfolioPage currentPage) => View(currentPage);
}

public class CaseStudyController : PageController<CaseStudyPage>
{
    public IActionResult Index(CaseStudyPage currentPage) => View(currentPage);
}

public class ProjectCatalog(IContentLoader content, IUrlResolver urls, IApplicationRepository apps)
{
    public CaseStudyPage[] List(ContentReference parent)
    {
        var published = new FilterPublished();
        var access = new FilterAccess();
        return content.GetChildren<CaseStudyPage>(parent)
            .Where(p => p.VisibleInMenu && !published.ShouldFilter(p) && !access.ShouldFilter(p))
            .OrderBy(p => p.Rank).ThenBy(p => p.Heading).ToArray();
    }

    public IResult Feed() => Results.Ok(List(apps.Get<InProcessWebsite>("portfolio13")!.EntryPoint).Select(p => new
    {
        slug = p.URLSegment, title = p.Heading, category = p.ProjectType, p.Summary,
        stack = p.Stack.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        p.Challenge, p.Approach, p.ProjectUrl, path = urls.GetUrl(p.ContentLink),
        thumbnail = p.Thumbnail is { } key && Thumbnails.Options.ContainsKey(key) ? key : "screenshot",
        image = p.Screenshot is not null && Screenshots.Options.ContainsKey(p.Screenshot)
            ? $"/images/{p.Screenshot}.png" : null
    }));
}
