// Disaster & Event Restrictions for Cities: Skylines II
// Copyright (C) 2026 CityGecko
// Licensed under the GNU General Public License v3 or later. See LICENSE.

using System;
using System.Diagnostics;
using System.IO;
using Colossal.IO.AssetDatabase;
using Colossal.PSI.Environment;
using Game.Modding;
using Game.Settings;

namespace DisasterEventRestrictions
{
    /// <summary>Options page, the only user interface of the mod. Applies to all cities.</summary>
    [FileLocation(nameof(DisasterEventRestrictions))]
    [SettingsUITabOrder(kGeneralTab, kHelpTab, kSupportTab)]
    [SettingsUIGroupOrder(kVersionGroup, kNaturalGroup, kCityGroup, kHelpGroup, kLogGroup)]
    [SettingsUIShowGroupName(kNaturalGroup, kCityGroup)]
    public class Setting : ModSetting
    {
        public const string kGeneralTab = "Main";
        public const string kHelpTab = "HelpTab";
        public const string kSupportTab = "SupportTab";
        public const string kVersionGroup = "Version";
        public const string kNaturalGroup = "NaturalEvents";
        public const string kCityGroup = "CityEvents";
        public const string kLogGroup = "Log";
        public const string kHelpGroup = "Help";
        private const string kLogButtons = "LogButtons";
        private const string kLinkButtons = "LinkButtons";

        public Setting(IMod mod)
            : base(mod)
        {
            SetDefaults();
        }

        [SettingsUISection(kGeneralTab, kVersionGroup)]
        public string ModVersion => Mod.Version;

        [SettingsUIButton]
        [SettingsUIButtonGroup(kLinkButtons)]
        [SettingsUISection(kGeneralTab, kVersionGroup)]
        public bool OpenGitHub
        {
            set { UnityEngine.Application.OpenURL(Mod.GitHubUrl); }
        }

        [SettingsUIButton]
        [SettingsUIButtonGroup(kLinkButtons)]
        [SettingsUIHideByCondition(typeof(Setting), nameof(HasNoParadoxModsPage))]
        [SettingsUISection(kGeneralTab, kVersionGroup)]
        public bool OpenParadoxMods
        {
            set { UnityEngine.Application.OpenURL($"https://mods.paradoxplaza.com/mods/{Mod.ParadoxModsId}/Windows"); }
        }

        /// <summary>No button before the mod has a page.</summary>
        public bool HasNoParadoxModsPage() => Mod.ParadoxModsId.Length == 0;

        // ------------------------------------------------------------------ events

        // Ticked: as in the game. Read by EventSwitchSystem in every simulation step.

        [SettingsUISection(kGeneralTab, kNaturalGroup)]
        public bool HailStorms { get; set; }

        [SettingsUISection(kGeneralTab, kNaturalGroup)]
        public bool Thunderstorms { get; set; }

        [SettingsUISection(kGeneralTab, kNaturalGroup)]
        public bool Tornadoes { get; set; }

        [SettingsUISection(kGeneralTab, kNaturalGroup)]
        public bool ForestFires { get; set; }

        [SettingsUISection(kGeneralTab, kCityGroup)]
        public bool BuildingFires { get; set; }

        [SettingsUISection(kGeneralTab, kCityGroup)]
        public bool CarAccidents { get; set; }

        // ------------------------------------------------------------------ log

        [SettingsUIButton]
        [SettingsUIButtonGroup(kLogButtons)]
        [SettingsUISection(kSupportTab, kLogGroup)]
        public bool OpenModLog
        {
            set { Open(Path.Combine(EnvPath.kUserDataPath, "Logs", nameof(DisasterEventRestrictions) + ".log")); }
        }

        [SettingsUIButton]
        [SettingsUIButtonGroup(kLogButtons)]
        [SettingsUISection(kSupportTab, kLogGroup)]
        public bool OpenGameLog
        {
            set { Open(UnityEngine.Application.consoleLogPath); }
        }

        private static void Open(string file)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = Path.GetFullPath(file), UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Mod.log.Warn(ex, $"Cannot open {file}");
            }
        }

        // ------------------------------------------------------------------ help

        // One paragraph each. The text is the label, see Localization.

        [SettingsUIMultilineText]
        [SettingsUISection(kHelpTab, kHelpGroup)]
        public string Help1 => string.Empty;

        [SettingsUIMultilineText]
        [SettingsUISection(kHelpTab, kHelpGroup)]
        public string Help2 => string.Empty;

        [SettingsUIMultilineText]
        [SettingsUISection(kHelpTab, kHelpGroup)]
        public string Help3 => string.Empty;

        [SettingsUIMultilineText]
        [SettingsUISection(kHelpTab, kHelpGroup)]
        public string Help4 => string.Empty;

        [SettingsUIMultilineText]
        [SettingsUISection(kHelpTab, kHelpGroup)]
        public string Help5 => string.Empty;

        [SettingsUIMultilineText]
        [SettingsUISection(kHelpTab, kHelpGroup)]
        public string Help6 => string.Empty;

        public override void SetDefaults()
        {
            HailStorms = true;
            Thunderstorms = true;
            Tornadoes = true;
            ForestFires = true;
            BuildingFires = true;
            CarAccidents = true;
        }
    }
}
