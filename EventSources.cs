using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Framework.Content;
using StardewValley;

namespace EventNameDisplay;

internal sealed class EventSources(IModHelper helper)
{
    /// <summary>Mods that supplied a whole file.</summary>
    private readonly Dictionary<IAssetName, IModInfo?> loaders = new();

    /// <summary>Mods that added an event to a file.</summary>
    private readonly Dictionary<(IAssetName Asset, string Id), IModInfo> editors = new();

    /// <summary>Runs after every other mod has queued its changes.</summary>
    [EventPriority((EventPriority)int.MinValue)]
    public void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        IAssetName asset = e.NameWithoutLocale;
        if (!asset.IsDirectlyUnderPath("Data/Events") && !asset.IsDirectlyUnderPath("Data/Festivals"))
            return;

        AssetLoadOperation? load = e.LoadOperations.MaxBy(load => load.Priority);
        loaders[asset] = load?.OnBehalfOf ?? load?.Mod;

        for (int i = 0; i < e.EditOperations.Count; i++)
        {
            AssetEditOperation edit = e.EditOperations[i];
            e.EditOperations[i] = edit with { ApplyEdit = data => ApplyAndTrack(asset, edit, data) };
        }
    }

    /// <summary>The mod an event came from, or null for the base game.</summary>
    public IModInfo? Find(Event ev)
    {
        string? file = ev.isFestival ? $"Data/Festivals/{ev.id.Replace("festival_", "")}" : ev.fromAssetName;
        IModInfo? mod = null;
        if (file != null)
        {
            IAssetName asset = helper.GameContent.ParseAssetName(file);
            mod = editors.GetValueOrDefault((asset, ev.id)) ?? loaders.GetValueOrDefault(asset);
        }
        return mod ?? helper.ModRegistry.GetFromNamespacedId(ev.id, requirePrefix: true);
    }

    private void ApplyAndTrack(IAssetName asset, AssetEditOperation edit, IAssetData data)
    {
        HashSet<string> before = EventIds(data);
        edit.ApplyEdit(data);
        foreach (string id in EventIds(data).Except(before))
            editors[(asset, id)] = edit.OnBehalfOf ?? edit.Mod;
    }

    /// <summary>An event's key is its ID, then its conditions.</summary>
    public static string IdOf(string key) => key.Split('/', 2)[0];

    private static HashSet<string> EventIds(IAssetData data) =>
        data.Data is IDictionary<string, string> events ? events.Keys.Select(IdOf).ToHashSet() : new();
}
