using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace SilksongFishingJournal
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.antigravity.silksong.fishingjournal";
        public const string PluginName = "Silksong Fishing Journal";
        public const string PluginVersion = "1.0.1";

        internal static ManualLogSource Log { get; private set; }

        internal static ConfigEntry<bool> AlwaysShowFishingTab { get; private set; }
        internal static ConfigEntry<bool> AlwaysShowRegionHints { get; private set; }
        internal static ConfigEntry<bool> ShowLureRequirementForUncaught { get; private set; }
        internal static ConfigEntry<bool> ShowCurrentAreaIndicator { get; private set; }
        internal static ConfigEntry<bool> ShowCaughtDetails { get; private set; }
        internal static ConfigEntry<bool> EnableDebugLogs { get; private set; }

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;

            AlwaysShowFishingTab = Config.Bind(
                "Display",
                "AlwaysShowFishingTab",
                false,
                "If false, the Fishing Journal tab automatically appears once you meet Saltservant Scratch, accept the Reeler's Rite wish, unlock the Linecaster, or catch/deposit any Reelbug. If true, always show the tab (except during bare-inventory sequences).");

            AlwaysShowRegionHints = Config.Bind(
                "Spoilers",
                "AlwaysShowRegionHints",
                false,
                "If false, uncaught Reelbug habitat hints and colored notches unlock strictly after completing the initial 12-fish Reeler's Rite wish (matching the Saltbreak Manor board). If true, always show habitat hints for uncaught Reelbugs.");

            ShowLureRequirementForUncaught = Config.Bind(
                "Display",
                "ShowLureRequirementForUncaught",
                true,
                "Show required lure type (Basic / Lava / Lifeblood) for uncaught Reelbugs once habitat hints are unlocked.");

            ShowCurrentAreaIndicator = Config.Bind(
                "Display",
                "ShowCurrentAreaIndicator",
                true,
                "Show a read-only indicator when a Reelbug is present in the current room's fishing spot or current map zone's default pool.");

            ShowCaughtDetails = Config.Bind(
                "Display",
                "ShowCaughtDetails",
                true,
                "Show size, catch difficulty, reward tier, and tool affinity/repulsion notes for caught Reelbugs.");

            EnableDebugLogs = Config.Bind(
                "Diagnostics",
                "EnableDebugLogs",
                false,
                "Write diagnostic details about the cloned Fishing Journal pane and Reelbug list to BepInEx/LogOutput.log.");

            try
            {
                _harmony = new Harmony(PluginGuid);
                _harmony.PatchAll(typeof(InventoryPanePatch));
                Log.LogInfo($"{PluginName} v{PluginVersion} loaded (strictly read-only mode).");
            }
            catch (Exception ex)
            {
                Log.LogError($"Failed to initialize {PluginName}: {ex}");
            }
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }
    }
}
