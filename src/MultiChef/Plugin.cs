using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace MultiChef
{
    [BepInPlugin("local.ratgame.multichef", "MultiChef", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ConfigEntry<int> ChefCount;
        internal static ConfigEntry<bool> KeepOneRat;
        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            ChefCount = Config.Bind("General", "ChefCount", 2,
                "Total number of human chefs per round (host only). 1 = vanilla behaviour.");
            KeepOneRat = Config.Bind("General", "AlwaysLeaveAtLeastOneRat", true,
                "Never turn the last remaining player into a chef.");
            new Harmony("local.ratgame.multichef").PatchAll();
            Log.LogInfo($"MultiChef loaded: ChefCount={ChefCount.Value}, KeepOneRat={KeepOneRat.Value}");
        }
    }

    // GameManager.GetChefStartClientIds() is private and runs on the host in InitializeWorld().
    // Every id in the returned list gets a ChefController; everyone else becomes a rat.
    [HarmonyPatch(typeof(GameManager), "GetChefStartClientIds")]
    internal static class GetChefStartClientIdsPatch
    {
        private static readonly System.Random Rng = new System.Random();

        private static void Postfix(GameManager __instance, ref List<ulong> __result)
        {
            // Empty list = bot chef or Party mode: leave those alone.
            if (__result == null || __result.Count == 0) return;

            var connected = __instance.NetworkManager.ConnectedClientsIds.ToList();
            int maxChefs = Plugin.KeepOneRat.Value ? connected.Count - 1 : connected.Count;
            int target = System.Math.Min(Plugin.ChefCount.Value, maxChefs);

            var chefs = __result;
            var candidates = connected.Where(id => !chefs.Contains(id))
                                      .OrderBy(_ => Rng.Next()).ToList();
            foreach (var id in candidates)
            {
                if (__result.Count >= target) break;
                __result.Add(id);
            }
            Plugin.Log.LogInfo($"Chefs this round: {string.Join(", ", __result)} ({connected.Count} players)");
        }
    }
}
