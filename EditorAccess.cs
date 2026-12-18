using System.Globalization;
using System.Security.Claims;
using EPiServer.Applications;
using EPiServer.Cms.UI.AspNetIdentity;
using EPiServer.Security;
using Microsoft.AspNetCore.Identity;
using Portfolio.Models;

namespace Portfolio;

// Shell access alone does not grant the editor permission to change content.
internal static class EditorAccess
{
    private const AccessLevel Required = AccessLevel.Read | AccessLevel.Edit | AccessLevel.Publish;

    internal static async Task RepairAsync(IServiceProvider services)
    {
        var site = services.GetRequiredService<IApplicationRepository>().Get<InProcessWebsite>("portfolio13")
            ?? throw new InvalidOperationException("The local portfolio has not been initialized.");
        await EnsureAsync(services, site.EntryPoint.ToReferenceWithoutVersion(), grant: true);
    }

    internal static async Task EnsureAsync(IServiceProvider services, ContentReference entry, bool grant)
    {
        var content = services.GetRequiredService<IContentLoader>();
        var english = CultureInfo.GetCultureInfo("en");
        var home = content.Get<PortfolioPage>(entry, english);
        if (!home.ParentLink.CompareToIgnoreWorkID(ContentReference.RootPage))
            throw new InvalidOperationException("Expected the portfolio index immediately below the root.");

        var users = services.GetRequiredService<ApplicationUserManager<ApplicationUser>>();
        var user = await users.FindByNameAsync(FirstRun.EditorLogin)
            ?? throw new InvalidOperationException("The local portfolio editor account is missing.");
        var editor = await services.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>()
            .CreateAsync(user);
        var security = services.GetRequiredService<IContentSecurityRepository>();
        var original = security.Get(entry);
        var visitor = new ClaimsPrincipal(new ClaimsIdentity());
        if (grant && (original.GetAccessLevel(editor) & Required) != Required)
        {
            // Copy inherited rules before adding a single user on this branch only.
            // Never propagate over a child's independent permissions.
            var updated = new ContentAccessControlList(entry) { IsInherited = false };
            var rights = Required;
            foreach (var rule in original.Entries)
            {
                if (rule.EntityType == SecurityEntityType.User &&
                    string.Equals(rule.Name, FirstRun.EditorLogin, StringComparison.OrdinalIgnoreCase))
                    rights |= rule.Access;
                else
                    updated.AddEntry(rule);
            }
            updated.AddEntry(new AccessControlEntry(FirstRun.EditorLogin, rights, SecurityEntityType.User));
            if (updated.GetAccessLevel(visitor) != AccessLevel.Read ||
                (updated.GetAccessLevel(editor) & Required) != Required)
                throw new InvalidOperationException("Unexpected permissions. No access changes were saved.");
            security.Save(entry, updated, SecuritySaveType.Replace);
        }

        var pages = content.GetChildren<CaseStudyPage>(entry, english)
            .Select(p => p.ContentLink.ToReferenceWithoutVersion())
            .Prepend(entry).ToArray();
        foreach (var page in pages)
        {
            var acl = security.Get(page);
            if ((acl.GetAccessLevel(editor) & Required) != Required ||
                acl.GetAccessLevel(visitor) != AccessLevel.Read)
                throw new InvalidOperationException($"Check editor and visitor access for content {page.ID}.");
        }
        Console.WriteLine($"Verified edit and publish access for the local editor and read-only access for visitors on {pages.Length} pages.");
    }
}
