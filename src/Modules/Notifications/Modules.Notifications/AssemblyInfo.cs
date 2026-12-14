using System.Runtime.CompilerServices;
using GhaylAssets.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylAssets.Modules.Notifications.NotificationsModule), 750)]
[assembly: InternalsVisibleTo("Notifications.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]
