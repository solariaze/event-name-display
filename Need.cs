using StardewValley;
using StardewValley.Delegates;

namespace EventNameDisplay;

/// <summary>One condition an event needs.</summary>
internal sealed class Need
{
    private readonly string[] args;

    /// <summary>True if the event needs the opposite of <see cref="Kind"/>.</summary>
    public bool Flipped { get; }

    /// <summary>The game's name for this condition, or blank if a mod added it.</summary>
    public string Kind { get; } = "";

    public Need(string raw)
    {
        string[] words = ArgUtility.SplitBySpaceQuoteAware(raw);
        args = words[1..];
        Flipped = words[0].StartsWith('!');
        if (!Event.TryGetPreconditionHandler(words[0].TrimStart('!'), out EventPreconditionDelegate handler) || handler.Method.DeclaringType != typeof(Preconditions))
            return;

        // old conditions like NotSeason are the same as !Season
        Kind = handler.Method.Name;
        if (Kind.StartsWith("Not"))
        {
            Kind = Kind[3..];
            Flipped = !Flipped;
        }

        // a query that asks the same as a condition reads like it
        if (Kind == "GameStateQuery" && args.Length == 4 && args[1] == "Current" && args[0].TrimStart('!').Equals("PLAYER_FRIENDSHIP_POINTS", StringComparison.OrdinalIgnoreCase))
        {
            Flipped ^= args[0].StartsWith('!');
            (Kind, args) = ("Friendship", args[2..]);
        }
    }

    /// <summary>The villagers and hearts a friendship condition asks for.</summary>
    public IEnumerable<(string Person, int Hearts)> Hearts =>
        Asks("Friendship") ? args.Chunk(2).Select((pair, i) => (pair[0], ArgUtility.GetInt(args, i * 2 + 1) / 250)) : Array.Empty<(string, int)>();

    /// <summary>Who the player must be dating or married to.</summary>
    public IEnumerable<string> Partners => Asks("Dating") || Asks("Spouse") ? args.Take(1) : Array.Empty<string>();

    private bool Asks(string kind) => Kind == kind && !Flipped;
}
