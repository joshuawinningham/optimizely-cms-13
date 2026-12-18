# Selected work with Optimizely CMS 13

[View the Next.js gallery](https://optimizely-nextjs-portfolio.vercel.app/) · [Try simulated publishing](https://optimizely-nextjs-portfolio.vercel.app/demo) · [Frontend source](https://github.com/joshuawinningham/optimizely-nextjs-portfolio)

I ported four case studies from [my CMS 12 project](https://github.com/joshuawinningham/optimizely-cms-portfolio) to Optimizely CMS 13.8.0 on .NET 10 to compare two ways to deliver the same content. ASP.NET Core renders Razor views. A separate Next.js app reads published JSON from the same CMS and queries it with GraphQL.js.

**On Vercel**, visitors see an export of the published records. The practice editor only changes its preview cards. **Locally**, the CMS editor saves private drafts to SQL and publishes to both frontends. The database, generated credentials and live editor stay on the developer's computer.

## Local development

On macOS, install the .NET 10 SDK, Node.js 24 and Docker Desktop. Clone both repositories into the same parent directory and install the frontend dependencies.

```sh
git clone https://github.com/joshuawinningham/optimizely-cms-13.git
git clone https://github.com/joshuawinningham/optimizely-nextjs-portfolio.git
cd optimizely-nextjs-portfolio
npm ci
cd ../optimizely-cms-13
```

| Open on this Mac | Purpose |
| --- | --- |
| [Gallery](http://127.0.0.1:5089/) | Existing Next.js app in CMS 13 mode |
| [Editor](http://localhost:5088/Optimizely/CMS/) | Publish real changes |
| [Razor](http://localhost:5088/) | MVC rendering from the same content |
| [Published feed](http://localhost:5088/api/projects) | Custom JSON for anonymous readers |
| [How it works](http://127.0.0.1:5089/architecture) | Data source, GraphQL query and editor links |

## Start on this Mac

1. Open Docker Desktop. Double-click **Start CMS 13.command** in this folder and leave the terminal open. On a first installation the SQL image requires agreement to [Microsoft's terms](https://aka.ms/useterms).
2. Open the gallery and editor above in your browser. Sign in as **editor13** using **Copy CMS 13 password.command**. This copies the initial password without displaying it. If you change it, use the new password from your password manager.
3. Open **Selected work / TrueTourney** and choose **All Properties / Content**. Change **Thumbnail** from **Baseball stadium** to **Project screenshot**. Leave the Screenshot field as-is. After autosave, refresh the gallery. The stadium is still live.
4. Publish the changes and refresh the gallery. The screenshot should replace the stadium on the card. Restore **Baseball stadium**, publish again and refresh. The case study URL and detail image stay the same.
5. Press Control-C in the launch terminal to stop its servers. To stop just this database, run `docker --context desktop-linux stop optimizely-portfolio13-db`. Preserve the named volume and the matching private `.local` folder.

### Check the live preview

In **Selected work → TrueTourney**, use **Select view → Visual Builder**. Edit **Summary** and press Tab. After **Autosaved**, the preview on the right should show the draft. The standalone Razor pages, JSON feed and Next.js gallery still show the published version. Choose **Publish → Publish Changes** and refresh them to see the new summary. The separate Next.js `/demo` simulation only updates its own cards.

### If the editor shows crossed-out pencils

The account needs both permission to open the CMS and permission to edit its pages. The first run grants `editor13` read, edit and publish access on **Selected work**. The case studies inherit that rule. Visitors retain read-only access. The site root and independent child permissions are left alone.

For an older local database missing this grant, stop the CMS 13 launcher and run `./scripts/start --repair-editor` from this folder. It copies the existing rules onto the portfolio index, adds the editor's rule if needed, checks the index and its case studies, then exits. Relaunch **Start CMS 13.command** and reload the editor. Ordinary restarts preserve subsequent permission changes.

The CMS 12 launcher and database remain separate on ports 5086, 5087 and 14632. This project uses 5088, 5089 and SQL on 127.0.0.1:14634. Keep both local CMS installations on loopback. Never commit or publish the SDK folder, runtime data, database, license files or passwords.

## Code and prerequisites

- The new project uses the .NET 10 SDK, Docker Desktop for Mac, Bash, OpenSSL and Python 3. The script prefers a project-private SDK in `.local/dotnet`. NuGet dependencies are locked.
- Use the sibling `optimizely-nextjs-portfolio` repository with Node 24 and dependencies installed with `npm ci`. Set `PORTFOLIO_FRONTEND` if the checkout lives elsewhere.
- For separate terminals, run `./scripts/start` here and `npm run dev:cms13` in the frontend. The existing `npm run dev:cms` still uses CMS 12. The default deployment still uses the reviewed export. No public build reads either loopback feed.
- [Models/Pages.cs](Models/Pages.cs) declares typed pages and validates the thumbnail selection. [FirstRun.cs](FirstRun.cs) initializes an empty, separate database and registers the CMS 13 application. It never upgrades or writes to the CMS 12 database.
- [Pages.cs](Pages.cs) selects readable, published case studies visible in navigation. Next.js fetches the feed per request, validates it with Zod and executes a query using GraphQL.js. The four SVGs live in the existing frontend. The practice editor at /demo is a simulation.
- Visual Builder previews the Razor page. Next.js reads only published records. This learning project uses local Identity and a custom API. Hosted Optimizely Graph, Opti ID and SaaS CMS are outside this build. See [CMS 13 overview](https://docs.optimizely.com/cms-13/docs).

## Verify

Run `./scripts/check` with both servers up to compare the editor login gate, API, Razor pages, images and Next.js routes. This is read-only. The publishing test below also checks the local editor's effective page permissions and visitor access before writing content. It leaves permissions unchanged.

For the optional real publishing test, leave only the CMS 13 frontend running on 5089 and stop the CMS 13 backend. Make sure TrueTourney has its original stadium thumbnail and no pending edits. Run `./scripts/start --verify-publish`. The command starts the CMS, saves a private draft using the content repository, checks the public output before and after publishing, restores and republishes the stadium, and shuts down the backend. It adds entries to local version history. Avoid concurrent editing. If interrupted, check the editor and restore the original cover before rerunning.
