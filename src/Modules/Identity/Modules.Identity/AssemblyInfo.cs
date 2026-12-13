using GhaylAssets.Framework.Web.Modules;
using System.Runtime.CompilerServices;

[assembly: GhaylModule(typeof(GhaylAssets.Modules.Identity.IdentityModule), 100)]
[assembly: InternalsVisibleTo("Identity.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]