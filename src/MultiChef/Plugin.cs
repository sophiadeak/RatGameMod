using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace MultiChef
{
    // Multiple chefs are host-only: unmodded friends can join; they see the chef lineup through the
    // game's own synced ChefClientNameVar, and can cycle it with the normal "change chef" controls.
    // Chef shirt colors are optional and only visible between players who all have the mod.
    [BepInPlugin("local.ratgame.multichef", "MultiChef", "0.3.2")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ConfigEntry<int> ChefCount;
        internal static ConfigEntry<bool> KeepOneRat;
        internal static ConfigEntry<KeyCode> PanelKey;
        internal static ConfigEntry<float> UIScale;
        internal static ConfigEntry<int> ChefShirtColor;
        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            ChefCount = Config.Bind("General", "ChefCount", 2,
                new ConfigDescription("Number of chefs per round (host only). 1 = vanilla. Also changeable in the lobby panel.",
                    new AcceptableValueRange<int>(1, 8)));
            KeepOneRat = Config.Bind("General", "AlwaysLeaveAtLeastOneRat", true,
                "Never turn the last remaining player into a chef.");
            PanelKey = Config.Bind("General", "TogglePanelKey", KeyCode.F8,
                "Shows/hides the host's MultiChef panel on the lobby settings screen.");

            UIScale = Config.Bind("General", "PanelScale", 1.0f,
                "Extra size multiplier for the host panel (it already scales with screen height).");

            ChefShirtColor = Config.Bind("Appearance", "ChefShirtColor", 0,
                new ConfigDescription("Your chef shirt color when you're a chef: 0 Default, 1 Red, 2 Blue, 3 Green, 4 Yellow, 5 Purple, 6 Orange. " +
                                      "Also set in the lobby's customization screen. Other players need MultiChef to see it.",
                    new AcceptableValueRange<int>(0, ChefShirt.Options.Length - 1)));

            new Harmony("local.ratgame.multichef").PatchAll();

            // Own object so the panel/sync loop survives scene loads regardless of BepInEx's manager object.
            var go = new GameObject("MultiChef.Runner");
            Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<LobbyRunner>();
            go.AddComponent<ShirtPanel>();

            Log.LogInfo($"MultiChef loaded: ChefCount={ChefCount.Value}, KeepOneRat={KeepOneRat.Value}, panel key={PanelKey.Value}");
        }
    }
}
