using GhaylAssets.Framework.Shared.Constants;

namespace GhaylAssets.Modules.Assets.Contracts.Authorization;

public static class AssetsPermissions
{
    private const string Resource = "Assets.Records";
    public const string View = "Permissions." + Resource + ".View";
    public const string Manage = "Permissions." + Resource + ".Manage";
    public static IReadOnlyList<GhaylPermission> All { get; } =
    [
        new("View Assets records", ActionConstants.View, Resource),
        new("Manage Assets records", "Manage", Resource)
    ];
}
