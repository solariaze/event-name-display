#if DEBUG
using StardewModdingAPI;
using StardewValley;

namespace EventNameDisplay;

/// <summary>Checks the event titles. Type evend_selftest in the SMAPI console to run it.</summary>
internal static class SelfTest
{
    /// <summary>Logs every title, with wrong ones as errors.</summary>
    public static void Run(EventSources sources, IMonitor monitor)
    {
        if (!Context.IsWorldReady)
        {
            monitor.Log("Load a save to check the events from your mods.", LogLevel.Warn);
            return;
        }

        int count = 0;
        HashSet<string> seen = new();
        Utility.ForEachLocation(location =>
        {
            location.TryGetLocationEvents(out string file, out Dictionary<string, string> events);

            // keys without a slash are parts of other events
            foreach (string key in events.Keys.Where(key => key.Contains('/')))
            {
                string id = EventSources.IdOf(key);
                if (!seen.Add(id) || sources.Find(new Event { id = id, fromAssetName = file }) is not { } mod)
                    continue;

                // a clean title has nothing left to tidy
                string title = EventLabel.Tidy(id, mod.Manifest.UniqueID);
                monitor.Log($"[{EventLabel.NameOf(mod)}] {id} = \"{title}\"", title == EventLabel.Tidy(title, null) ? LogLevel.Info : LogLevel.Error);
                count++;
            }
            return true;
        });
        monitor.Log($"Checked {count} events from your mods.", LogLevel.Info);
    }
}
#endif
