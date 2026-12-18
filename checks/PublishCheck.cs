using System.Globalization;
using System.Text.Json;
using EPiServer.Applications;
using EPiServer.DataAccess;
using EPiServer.Security;
using Portfolio.Models;

namespace Portfolio;

// Explicit command-line integration test only. No HTTP write route is registered.
internal static class PublishCheck
{
    internal static async Task RunAsync(IServiceProvider services)
    {
        var content = services.GetRequiredService<IContentRepository>();
        var versions = services.GetRequiredService<IContentVersionRepository>();
        var home = services.GetRequiredService<IApplicationRepository>().Get<InProcessWebsite>("portfolio13")!;
        // The test below uses the content repository directly. Check the real
        // account's access separately before creating any versions.
        await EditorAccess.EnsureAsync(services, home.EntryPoint.ToReferenceWithoutVersion(), grant: false);
        var en = CultureInfo.GetCultureInfo("en");
        var original = content.GetChildren<CaseStudyPage>(home.EntryPoint, en).Single(p => p.URLSegment == "true-tourney");
        var link = original.ContentLink.ToReferenceWithoutVersion();
        if (original.Thumbnail != "true-tourney" || original.Screenshot != "true-tourney" ||
            versions.LoadCommonDraft(link, "en")?.Status != VersionStatus.Published)
            throw new InvalidOperationException("Run only with the original published TrueTourney cover and no pending draft.");

        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false });
        async Task Check(string step, string key, string asset)
        {
            var json = await client.GetStringAsync("http://127.0.0.1:5088/api/projects");
            using var doc = JsonDocument.Parse(json);
            var row = doc.RootElement.EnumerateArray().Single(x => x.GetProperty("slug").GetString() == "true-tourney");
            var html = await client.GetStringAsync("http://127.0.0.1:5089/");
            if (row.GetProperty("thumbnail").GetString() != key ||
                row.GetProperty("image").GetString() != "/images/true-tourney.png" ||
                !html.Contains("published locally with Optimizely CMS 13") || !html.Contains($"url({asset})"))
                throw new InvalidOperationException($"Expected {key} in API and live gallery at step {step}.");
            Console.WriteLine($"PASS {step}: anonymous JSON and Next.js both use {key}.");
        }

        const string stadium = "/covers/true-tourney.svg";
        await Check("original", "true-tourney", stadium);
        var change = (CaseStudyPage)original.CreateWritableClone();
        change.Thumbnail = "screenshot";
        var draft = content.Save(change, SaveAction.Save | SaveAction.ForceNewVersion, AccessLevel.NoAccess);
        ContentReference? published = null;
        try
        {
            if (versions.Load(draft)?.Status != VersionStatus.CheckedOut)
                throw new InvalidOperationException("No private draft found.");
            await Check("private draft", "true-tourney", stadium);
            var toPublish = (CaseStudyPage)content.Get<CaseStudyPage>(draft).CreateWritableClone();
            published = content.Save(toPublish, SaveAction.Publish, AccessLevel.NoAccess);
            await Check("published", "screenshot", "/images/true-tourney.png");
        }
        finally
        {
            if (published is null)
            {
                if (versions.Load(draft)?.Status == VersionStatus.CheckedOut)
                    versions.Delete(draft, AccessLevel.NoAccess);
            }
            else
            {
                var current = versions.LoadCommonDraft(link, "en");
                if (current?.ContentLink.WorkID != published.WorkID || current.Status != VersionStatus.Published)
                    throw new InvalidOperationException("Another edit appeared. Check TrueTourney before restoring the stadium.");
                var restore = (CaseStudyPage)content.Get<CaseStudyPage>(published).CreateWritableClone();
                restore.Thumbnail = original.Thumbnail;
                content.Save(restore, SaveAction.Publish | SaveAction.ForceNewVersion, AccessLevel.NoAccess);
            }
            await Check("restored", "true-tourney", stadium);
        }
    }
}
