using System.Collections.Generic;
using HarmonyLib;

namespace MultiChef
{
    // GameManager.GetChefStartClientIds() is private and runs on the host in InitializeWorld().
    // Every id in the returned list gets a ChefController; everyone else becomes a rat.
    [HarmonyPatch(typeof(GameManager), "GetChefStartClientIds")]
    internal static class GetChefStartClientIdsPatch
    {
        private static bool Prefix(GameManager __instance, ref List<ulong> __result)
        {
            if (!ChefLineup.IsHost(__instance) || !ChefLineup.Applies(__instance)) return true;
            __result = ChefLineup.PickChefs(__instance);
            return false;
        }
    }

    // The "change chef" arrows and the lobby's in-world chef sign call this ServerRpc.
    // On the host (where it executes, also when an unmodded client pressed it) we cycle
    // the multi-chef lineup instead of the single vanilla chef.
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.ChangeChefServerRpc))]
    internal static class ChangeChefServerRpcPatch
    {
        private static bool Prefix(GameManager __instance, int change)
        {
            if (!ChefLineup.IsHost(__instance) || !ChefLineup.Applies(__instance)) return true;
            ChefLineup.Cycle(__instance, change);
            ChefLineup.SyncToLobby(__instance);
            return false;
        }
    }

    // Vanilla resets the chef to Random when returning to the lobby; mirror that for picks.
    [HarmonyPatch(typeof(GameManager), "ResetLobbyVariables")]
    internal static class ResetLobbyVariablesPatch
    {
        private static void Postfix() => ChefLineup.Pins.Clear();
    }
}
