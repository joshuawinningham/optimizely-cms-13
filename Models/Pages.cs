using System.ComponentModel.DataAnnotations;
using EPiServer.Shell.ObjectEditing;

namespace Portfolio.Models;

[ContentType(DisplayName = "Project index", GUID = "406d9e13-04be-4b7c-bc26-aa08bbbc8b0a")]
[AvailableContentTypes(Availability.Specific, Include = new[] { typeof(CaseStudyPage) })]
public class PortfolioPage : PageData
{
    [Required, Display(Name = "Headline", Order = 10)]
    public virtual string Heading { get; set; } = "";

    [Required, Display(Name = "Introduction", Order = 20)]
    [UIHint(EPiServer.Web.UIHint.Textarea)]
    public virtual string Intro { get; set; } = "";
}

[ContentType(DisplayName = "Case study", GUID = "4469a83d-1849-4d05-a89e-d55a7b63286c")]
[AvailableContentTypes(Availability.None)]
public class CaseStudyPage : PageData
{
    [Required, Display(Name = "Project name", Order = 10)]
    public virtual string Heading { get; set; } = "";

    [Required, Display(Name = "Category", Order = 20)]
    public virtual string ProjectType { get; set; } = "";

    [Required, Display(Name = "Summary", Order = 30)]
    [UIHint(EPiServer.Web.UIHint.Textarea)]
    public virtual string Summary { get; set; } = "";

    [Required, Display(Name = "Thumbnail", Order = 35,
        Description = "Choose the Next.js gallery artwork. Project screenshot uses the image selected below.")]
    [SelectOne(SelectionFactoryType = typeof(Thumbnails))]
    public virtual string Thumbnail { get; set; } = "";

    [Display(Name = "Screenshot", Order = 40)]
    [SelectOne(SelectionFactoryType = typeof(Screenshots))]
    public virtual string? Screenshot { get; set; }

    [Required, Display(Name = "Technology list", Description = "Separate names with commas.", Order = 50)]
    public virtual string Stack { get; set; } = "";

    [Required, Display(Name = "Project URL", Order = 60)]
    [RegularExpression(@"^https://[^\s]+$", ErrorMessage = "Enter a full HTTPS URL.")]
    public virtual string ProjectUrl { get; set; } = "";

    [Required, Display(Name = "What needed to change", Order = 70)]
    [UIHint(EPiServer.Web.UIHint.Textarea)]
    public virtual string Challenge { get; set; } = "";

    [Required, Display(Name = "How it works", Order = 80)]
    [UIHint(EPiServer.Web.UIHint.Textarea)]
    public virtual string Approach { get; set; } = "";

    [Display(Name = "Display order", Description = "The lowest number is featured.", Order = 90)]
    public virtual int Rank { get; set; }
}

public class Thumbnails : ISelectionFactory
{
    public static readonly Dictionary<string, string> Options = new()
    {
        ["true-tourney"] = "Baseball stadium",
        ["art-party"] = "Paint palette",
        ["inventory"] = "Conveyor belt",
        ["scale-visibility"] = "Telescope",
        ["screenshot"] = "Project screenshot"
    };

    public IEnumerable<ISelectItem> GetSelections(ExtendedMetadata metadata) =>
        Options.Select(item => new SelectItem { Value = item.Key, Text = item.Value });
}

public class Screenshots : ISelectionFactory
{
    public static readonly Dictionary<string, string> Options = new()
    {
        ["true-tourney"] = "TrueTourney",
        ["its-an-art-party-nextjs"] = "It's an Art Party",
        ["inventory-order-tracker"] = "Inventory & Order Tracker",
        ["scale-visibility-app"] = "ScaleVisibility"
    };

    public IEnumerable<ISelectItem> GetSelections(ExtendedMetadata metadata) =>
        Options.Select(item => new SelectItem { Value = item.Key, Text = item.Value });
}

public class ThumbnailValidator : EPiServer.Validation.IValidate<CaseStudyPage>
{
    public IEnumerable<EPiServer.Validation.ValidationError> Validate(CaseStudyPage page)
    {
        if (page.Thumbnail == "screenshot" &&
            (page.Screenshot is null || !Screenshots.Options.ContainsKey(page.Screenshot)))
        {
            yield return new EPiServer.Validation.ValidationError
            {
                PropertyName = nameof(CaseStudyPage.Thumbnail),
                ErrorMessage = "Select a screenshot below or choose an illustrated thumbnail.",
                Severity = EPiServer.Validation.ValidationErrorSeverity.Error
            };
        }
    }
}
