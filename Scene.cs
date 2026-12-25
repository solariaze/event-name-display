using StardewModdingAPI;
using StardewValley;

namespace EventNameDisplay;

/// <summary>One event.</summary>
internal sealed class Scene(string key, string script, IModInfo? mod)
{
    private Need[]? needs;
    private string[]? villagers;

    public string Id { get; } = EventSources.IdOf(key);

    /// <summary>What the event needs.</summary>
    public IReadOnlyList<Need> Needs => needs ??= Event.SplitPreconditions(key).Skip(1).SelectMany(Unjoined).Select(raw => new Need(raw)).ToArray();

    /// <summary>Splits game state queries that are joined in one condition.</summary>
    private static IEnumerable<string> Unjoined(string raw)
    {
        string[] words = raw.Split(' ', 2);
        return words.Length == 2 && words[0] is "G" or "GameStateQuery" ? GameStateQuery.SplitRaw(words[1]).Select(query => $"{words[0]} {query}") : new[] { raw };
    }

    /// <summary>Who starts in the event, each as a name, X, Y and direction.</summary>
    public string[] Actors => ArgUtility.SplitBySpace(ArgUtility.Get(script.Split('/', 4), 2, ""));

    /// <summary>Who joins the event later.</summary>
    private IEnumerable<string> Latecomers => script.Split('/')
        .Where(command => command.StartsWith("addTemporaryActor ", StringComparison.OrdinalIgnoreCase))
        .Select(command => ArgUtility.Get(ArgUtility.SplitBySpaceQuoteAware(command), 1, ""));

    /// <summary>The villagers the event needs hearts, dating or marriage with.</summary>
    private IEnumerable<string> Leads => Hearts.Select(heart => heart.Person).Concat(Needs.SelectMany(need => need.Partners));

    /// <summary>The villagers in the event, with its leads first.</summary>
    public IReadOnlyList<string> Villagers => villagers ??= Leads
        .Concat(Actors.Where((_, i) => i % 4 == 0))
        .Concat(Latecomers)
        .Where(Game1.characterData.ContainsKey)
        .Distinct()
        .ToArray();

    /// <summary>The villagers the event is about, most hearts first.</summary>
    public IEnumerable<(string Person, int Hearts)> Hearts => Needs.SelectMany(need => need.Hearts).OrderByDescending(heart => heart.Hearts);

    public string MakeTitle(TitleStyle style, ITranslationHelper i18n)
    {
        if (style == TitleStyle.Original)
            return Id;

        string tidied = EventLabel.Tidy(Id, mod?.Manifest.UniqueID);
        if (tidied != "" && style == TitleStyle.Readable)
            return tidied;
        if (Hearts.ToArray() is [{ Hearts: > 0 } lead])
            return i18n.Get("title.hearts", new { name = NPC.GetDisplayName(lead.Person), hearts = lead.Hearts });
        if (tidied != "")
            return tidied;
        return Villagers.Count > 0 ? string.Join(", ", Villagers.Take(3).Select(NPC.GetDisplayName)) : i18n.Get("title.number", new { id = Id });
    }
}
