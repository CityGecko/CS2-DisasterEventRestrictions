// Disaster & Event Restrictions for Cities: Skylines II
// Copyright (C) 2026 CityGecko
// Licensed under the GNU General Public License v3 or later. See LICENSE.

using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Modding;
using Game.SceneFlow;

namespace DisasterEventRestrictions
{
    public class Mod : IMod
    {
        public const string ModName = "Disaster & Event Restrictions";

        public const string GitHubUrl = "https://github.com/CityGecko/CS2-DisasterEventRestrictions";

        /// <summary>Number of the mod's page on Paradox Mods (also ModId in PublishConfiguration.xml). Empty until the first release.</summary>
        public static readonly string ParadoxModsId = string.Empty;

        /// <summary>Like 1.0.0, set in the project file. Keep in step with ModVersion in PublishConfiguration.xml.</summary>
        public static string Version => typeof(Mod).Assembly.GetName().Version.ToString(3);

        public static ILog log = LogManager.GetLogger(nameof(DisasterEventRestrictions)).SetShowsErrorsInUI(false);

        public static Setting Settings { get; private set; }

        public void OnLoad(UpdateSystem updateSystem)
        {
            log.Info($"{ModName} {Version} loading");

            Settings = new Setting(this);
            Settings.RegisterInOptionsUI();

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                log.Info($"Mod asset at {asset.path}");
                Localization.Register(System.IO.Path.GetDirectoryName(asset.path), Settings);
            }

            AssetDatabase.global.LoadSettings(nameof(DisasterEventRestrictions), Settings, new Setting(this));
            log.Info($"Hail storms: {OnOff(Settings.HailStorms)}, thunderstorms: {OnOff(Settings.Thunderstorms)}, tornadoes: {OnOff(Settings.Tornadoes)}, "
                + $"forest fires: {OnOff(Settings.ForestFires)}, building fires: {OnOff(Settings.BuildingFires)}, car accidents: {OnOff(Settings.CarAccidents)}");

            // Before the game rolls the dice for the weather. Runs in every simulation step, that is enough for fires and accidents too.
            updateSystem.UpdateBefore<Systems.EventSwitchSystem, Game.Simulation.WeatherHazardSystem>(SystemUpdatePhase.GameSimulation);
        }

        public static string OnOff(bool value) => value ? "on" : "off";

        public void OnDispose()
        {
            Localization.Unregister();
            if (Settings != null)
            {
                Settings.UnregisterInOptionsUI();
                Settings = null;
            }
        }
    }
}
