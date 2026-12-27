using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Constants;
using StardewValley.Menus;

namespace EventNameDisplay;

internal sealed class EventLabel(ITranslationHelper i18n, EventSources sources)
{
    private const int Margin = 16;
    private const int Padding = 16;

    private Event? current;
    private SpriteFont eventFont = null!;
    private SpriteFont modFont = null!;
    private string eventName = "";
    private string modName = "";
    private Color modColor;
    private double seconds;

    public void Update(ModConfig config)
    {
        if (Game1.CurrentEvent is not { } ev)
            return;

        if (ev != current)
        {
            IModInfo? mod = sources.Find(ev);
            current = ev;
            eventName = TitleOf(ev, mod, config.EventTitle);
            modName = NameOf(mod);
            eventFont = config.EventTitleStyle == TextStyle.Normal ? Game1.smallFont : Game1.dialogueFont;
            modFont = config.ModNameStyle == TextStyle.Normal ? Game1.smallFont : Game1.dialogueFont;
            modColor = MenuColor(hueShift: mod == null ? 120 : 240);
            seconds = 0;
        }

        // time stops while the screen is black
        if (!Game1.fadeToBlack && !Game1.globalFade)
            seconds += Game1.currentGameTime.ElapsedGameTime.TotalSeconds;
    }

    public void Draw(SpriteBatch b, float opacity)
    {
        Vector2 eventSize = eventFont.MeasureString(eventName);
        Vector2 modSize = modFont.MeasureString(modName);
        int width = (int)Math.Max(eventSize.X, modSize.X) + Padding * 2;
        int height = (int)(eventSize.Y + modSize.Y) + Padding * 2 - 4;
        Vector2 text = new(Margin + Padding);

        IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), Margin, Margin, width, height, Color.White * opacity, drawShadow: false);
        Utility.drawTextWithShadow(b, eventName, eventFont, text, Game1.textColor * opacity, shadowIntensity: opacity);
        Utility.drawTextWithShadow(b, modName, modFont, text + new Vector2(0, eventSize.Y), modColor * opacity, shadowIntensity: opacity);
    }

    public float Opacity(ModConfig config) =>
        current != null && Game1.CurrentEvent == current ? config.OpacityAt(seconds) : 0;

    /// <summary>"Author.Mod_WoodsGatherParty" becomes "Woods Gather Party".</summary>
    public static string Tidy(string id, string? modId)
    {
        id = modId != null ? id.Replace(modId, " ", StringComparison.OrdinalIgnoreCase) : Regex.Replace(id, @"^\w+\.[^_\s]+_", "");

        // split at symbols, capitals and numbers
        id = Regex.Replace(id, @"[^\p{L}\p{M}\p{N}]+|(?<=\p{Ll})(?=\p{Lu})|(?<=\p{Lu})(?=\p{Lu}\p{Ll})|(?<=\p{Ll}{2})(?=\p{N})|(?<=\p{N})(?=\p{Lu}?\p{Ll}{2})", " ").Trim();
        return id.Any(char.IsLetter) ? CultureInfo.InvariantCulture.TextInfo.ToTitleCase(id) : "";
    }

    /// <summary>The mod's name, as Mod Name Tooltip has it if that's installed.</summary>
    public static string NameOf(IModInfo? mod)
    {
        const string names = "mushymato.ModNameTooltip/ModNames";
        string? name = Game1.content.DoesAssetExist<Dictionary<string, string>>(names)
            ? Game1.content.LoadStringReturnNullIfNotFound($"{names}:{mod?.Manifest.UniqueID ?? "STARDEW_VALLEY"}")
            : null;
        return name ?? mod?.Manifest.Name ?? "Stardew Valley";
    }

    private string TitleOf(Event ev, IModInfo? mod, TitleStyle style) => ev switch
    {
        _ when style == TitleStyle.Hidden => "",
        { isFestival: true } => ev.FestivalName,
        { isWedding: true } => i18n.Get("event.wedding"),
        { id: null or "" or EventIds.Unknown } => i18n.Get("event.unnamed"),
        _ => SceneOf(ev, mod).MakeTitle(style, i18n)
    };

    /// <summary>The event as its location has it, or with no conditions if it came from somewhere else.</summary>
    private static Scene SceneOf(Event ev, IModInfo? mod)
    {
        Game1.currentLocation.TryGetLocationEvents(out _, out Dictionary<string, string> events);

        // keys without a slash are parts of other events
        string? key = events.Keys.FirstOrDefault(key => key.Contains('/') && EventSources.IdOf(key) == ev.id);
        return key != null ? new Scene(key, events[key], mod) : new Scene(ev.id, string.Join('/', ev.eventCommands), mod);
    }

    /// <summary>The menu's orange with its hue shifted, so it matches recolor mods.</summary>
    private static Color MenuColor(int hueShift)
    {
        Color[] pixel = new Color[1];
        Game1.mouseCursors.GetData(0, new Rectangle(306, 320, 1, 1), pixel, 0, 1);
        Utility.RGBtoHSL(pixel[0].R, pixel[0].G, pixel[0].B, out double h, out double s, out double l);
        Utility.HSLtoRGB((h + hueShift) % 360, s, l / 2, out int r, out int g, out int b);
        return new Color(r, g, b);
    }
}
