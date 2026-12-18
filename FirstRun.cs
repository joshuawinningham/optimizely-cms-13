using System.Globalization;
using System.Security.Cryptography;
using EPiServer.Cms.UI.AspNetIdentity;
using EPiServer.DataAccess;
using EPiServer.Security;
using EPiServer.Applications;
using Microsoft.AspNetCore.Identity;
using Portfolio.Models;

namespace Portfolio;

internal static class FirstRun
{
    internal const string EditorLogin = "editor13";
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en");

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var apps = services.GetRequiredService<IApplicationRepository>();
        if (apps.List().Any()) return;

        await CreateEditorAsync(services);
        var content = services.GetRequiredService<IContentRepository>();
        var home = content.GetChildren<PortfolioPage>(ContentReference.RootPage, English).FirstOrDefault();
        if (home is null)
        {
            home = content.GetDefault<PortfolioPage>(ContentReference.RootPage, English);
            home.Name = "Selected work";
            home.Heading = "Selected work";
            home.Intro = "I’m Joshua Winningham, a full-stack developer. These are four apps I built and the engineering decisions behind them.";
            content.Save(home, SaveAction.Publish, AccessLevel.NoAccess);
        }

        // Register the site last. If setup was interrupted, keep any pages already created.
        var saved = content.GetChildren<CaseStudyPage>(home.ContentLink, English)
            .Select(page => page.URLSegment).ToHashSet();

        void Add(int rank, string slug, string title, string category, string screenshot,
            string stack, string url, string summary, string challenge, string approach)
        {
            if (saved.Contains(slug)) return;
            var page = content.GetDefault<CaseStudyPage>(home.ContentLink, English);
            page.Name = page.Heading = title;
            page.URLSegment = slug;
            page.ProjectType = category;
            page.Thumbnail = slug;
            page.Screenshot = screenshot;
            page.Stack = stack;
            page.ProjectUrl = url;
            page.Rank = rank;
            page.Summary = summary;
            page.Challenge = challenge;
            page.Approach = approach;
            content.Save(page, SaveAction.Publish, AccessLevel.NoAccess);
        }

        Add(10, "true-tourney", "TrueTourney", "Sports directory", "true-tourney",
            "Next.js, TypeScript, Redis, Playwright", "https://www.truetourney.com/",
            "I built a tournament finder that lets families compare dates, fees and open divisions before they commit to a weekend.",
            "Finding an event is only half the job. Parents also need to know if their age group can play and what it will cost. Incomplete updates can make a full calendar look empty overnight.",
            "I organized events by age group, month and city. A scheduled import checks incoming data before replacing existing listings and keeps a history of changes. Tournament directors can also submit events directly.");

        Add(20, "art-party", "It’s an Art Party", "Marketplace", "its-an-art-party-nextjs",
            "Next.js, TypeScript, PostgreSQL, Stripe", "https://www.itsanartparty.com/",
            "An art party directory where providers manage their own listings and sponsored placements across three cities.",
            "Families need options close to home. Providers need a way to update their details and promote a listing without asking someone to edit a page.",
            "I built separate city directories and an account area where providers manage listings, uploads and upgrades. Stripe webhooks keep sponsorships in sync with billing, and each city page has its own search metadata.");

        Add(30, "inventory", "Inventory & Order Tracker", "Operations", "inventory-order-tracker",
            "C#, ASP.NET Core, React, Azure SQL", "https://d1t1jyx1chuvoh.cloudfront.net/",
            "A stock and fulfillment system that tracks each order from entry to shipment and records inventory changes.",
            "When an order changes hands, a warehouse team needs to know what has already shipped, which stock counts changed and who made each change.",
            "I built an ASP.NET Core API that enforces the steps in an order and deducts inventory automatically. A React interface surfaces low-stock alerts and an audit trail. The API runs in Azure Container Apps and stores records in Azure SQL.");

        Add(40, "scale-visibility", "ScaleVisibility", "Search analytics", "scale-visibility-app",
            "Next.js, TypeScript, PostgreSQL, Inngest", "https://app.scalevisibility.com/",
            "I built an audit tool that checks how a website appears in AI search and helps site owners prioritize fixes.",
            "A site owner who sees a competitor cited in a search answer needs a way to compare results and understand which technical issues they can address.",
            "I brought citation tests, competitor comparisons and technical checks together in saved reports. The reports pair findings with concrete changes a site owner can make, and six public tools let people run individual checks.");

        var entry = home.ContentLink.ToReferenceWithoutVersion();
        await EditorAccess.EnsureAsync(services, entry, grant: true);
        var site = new InProcessWebsite("portfolio13", entry)
        {
            DisplayName = "Selected work · CMS 13",
            Hosts = { new ApplicationHost("localhost:5088") { Type = ApplicationHostType.Primary },
                     new ApplicationHost("127.0.0.1:5088") }
        };
        await apps.SaveAsync(site);
    }

    private static async Task CreateEditorAsync(IServiceProvider services)
    {
        const string group = "Administrators";
        const string passwordPath = ".local/editor-password";
        var users = services.GetRequiredService<ApplicationUserManager<ApplicationUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync(group))
            Check(await roles.CreateAsync(new IdentityRole(group)));

        var user = await users.FindByNameAsync(EditorLogin);
        if (user is null)
        {
            var password = "Jw7!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(20));
            await File.WriteAllTextAsync(passwordPath, password);
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(passwordPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            user = new ApplicationUser
            {
                UserName = EditorLogin, Email = "editor13@localhost.invalid", IsApproved = true, EmailConfirmed = true
            };
            Check(await users.CreateAsync(user, password));
        }
        if (!await users.IsInRoleAsync(user, group))
            Check(await users.AddToRoleAsync(user, group));
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Code)));
    }
}
