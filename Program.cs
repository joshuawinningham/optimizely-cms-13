using EPiServer.Cms.UI.AspNetIdentity;
using EPiServer.Scheduler;
using EPiServer.DependencyInjection;
using EPiServer.Web.Routing;

namespace Portfolio;

public class Program
{
    public const string BaseUrl = "http://localhost:5088";

    public static async Task Main(string[] args)
    {
        var checkPublish = args is ["--verify-publish"];
        var repairEditor = args is ["--repair-editor"];
        using var host = Host.CreateDefaultBuilder(checkPublish || repairEditor ? [] : args)
            .ConfigureCmsDefaults()
            .ConfigureWebHostDefaults(web => web.UseUrls(BaseUrl).UseStartup<Startup>())
            .Build();
        await host.StartAsync();
        using (var scope = host.Services.CreateScope())
        {
            if (repairEditor)
            {
                try { await EditorAccess.RepairAsync(scope.ServiceProvider); }
                finally { await host.StopAsync(); }
                return;
            }
            await FirstRun.InitializeAsync(scope.ServiceProvider);
            if (checkPublish)
            {
                try { await PublishCheck.RunAsync(scope.ServiceProvider); }
                finally { await host.StopAsync(); }
                return;
            }
        }
        await host.WaitForShutdownAsync();
    }
}

public class Startup(IWebHostEnvironment env)
{
    public void ConfigureServices(IServiceCollection services)
    {
        if (!env.IsDevelopment())
            throw new InvalidOperationException("This project is for local development. Start it with scripts/start.");
        AppDomain.CurrentDomain.SetData("DataDirectory", Path.Combine(env.ContentRootPath, "App_Data"));
        services.Configure<SchedulerOptions>(o => o.Enabled = false);
        services.AddCmsAspNetIdentity<ApplicationUser>().AddCms();
        // Browser cookies are shared between localhost ports. Keep CMS 12 signed in.
        services.ConfigureApplicationCookie(options => options.Cookie.Name = ".Portfolio13.Identity");
        services.AddScoped<ProjectCatalog>();
    }

    public void Configure(IApplicationBuilder app)
    {
        app.UseExceptionHandler(handler => handler.Run(async ctx =>
        {
            ctx.Response.StatusCode = 500;
            await ctx.Response.WriteAsync("Local CMS error. Check the CMS 13 terminal.");
        }));
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(routes =>
        {
            routes.MapGet("/api/projects", (ProjectCatalog projects) => projects.Feed());
            routes.MapContent();
        });
    }
}
