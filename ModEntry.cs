using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;

namespace EventNameDisplay;

internal sealed class ModEntry : Mod
{
    private ModConfig config = null!;
    private PerScreen<EventLabel> label = null!;

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();
        EventSources sources = new(helper);
        label = new(() => new EventLabel(helper.Translation, sources));

        helper.Events.Content.AssetRequested += sources.OnAssetRequested;
        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += (_, _) => label.Value.Update(config);
        helper.Events.Display.RenderedHud += OnRenderedHud;
#if DEBUG
        helper.ConsoleCommands.Add("evend_selftest", "Checks the event titles.", (_, _) => SelfTest.Run(sources, Monitor));
#endif
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        float opacity = label.Value.Opacity(config);
        if (opacity > 0)
            label.Value.Draw(e.SpriteBatch, opacity);
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        if (Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu") is not { } menu)
            return;

        Func<string> Text(string key) => () => Helper.Translation.Get(key);

        menu.Register(ModManifest, reset: () => config = new ModConfig(), save: () => Helper.WriteConfig(config));
        menu.AddTextOption(ModManifest, () => config.EventTitle.ToString(), value => config.EventTitle = Enum.Parse<TitleStyle>(value),
            Text("config.event-title.name"), Text("config.event-title.description"),
            Enum.GetNames<TitleStyle>(), value => Helper.Translation.Get($"config.event-title.{value}"));
        menu.AddTextOption(ModManifest, () => config.EventTitleStyle.ToString(), value => config.EventTitleStyle = Enum.Parse<TextStyle>(value),
            Text("config.event-title-style.name"), Text("config.event-title-style.description"),
            new[] { nameof(TextStyle.Heading), nameof(TextStyle.Normal) }, value => Helper.Translation.Get($"config.style.{value}"));
        menu.AddTextOption(ModManifest, () => config.ModNameStyle.ToString(), value => config.ModNameStyle = Enum.Parse<TextStyle>(value),
            Text("config.mod-name-style.name"), Text("config.mod-name-style.description"),
            Enum.GetNames<TextStyle>(), value => Helper.Translation.Get($"config.style.{value}"));

        AddFade("config.fade-in", () => config.FadeIn, value => config.FadeIn = value,
            () => config.FadeInSeconds, value => config.FadeInSeconds = value);
        AddFade("config.fade-out", () => config.FadeOut, value => config.FadeOut = value,
            () => config.FadeOutSeconds, value => config.FadeOutSeconds = value, Text("config.fade-out.description"));
        menu.AddNumberOption(ModManifest, () => config.SecondsBeforeFadeOut, value => config.SecondsBeforeFadeOut = value,
            Text("config.fade-out.wait"), min: 0, max: 60, interval: 0.5f);

        void AddFade(string title, Func<bool> getEnabled, Action<bool> setEnabled, Func<float> getSeconds, Action<float> setSeconds, Func<string>? tooltip = null)
        {
            menu.AddSectionTitle(ModManifest, Text(title), tooltip);
            menu.AddBoolOption(ModManifest, getEnabled, setEnabled, Text("config.enable"));
            menu.AddNumberOption(ModManifest, getSeconds, setSeconds, Text("config.length"), min: 0, max: 5, interval: 0.1f);
        }
    }
}
