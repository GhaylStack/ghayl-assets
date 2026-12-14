using System.Runtime.CompilerServices;
using GhaylAssets.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylAssets.Modules.Chat.ChatModule), 800)]
[assembly: InternalsVisibleTo("Chat.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]
