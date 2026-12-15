using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace MultiChef
{
    // GameManager.GetChefStartClientIds() is private and runs on the host in InitializeWorld().
    // Every id in the returned list gets a ChefController; everyone else becomes a rat.
    [HarmonyPatch(typeof(GameManager), "GetChefStartClientIds")]
    internal static class GetChefStartClientIdsPatch
    {
        private static bool Prefix(GameManager __instance, ref List<ulong> __result)
        {
            if (!ChefLineup.IsHost(__instance)) return true;
            if (!ChefLineup.Applies(__instance))
            {
                Plugin.Log.LogInfo($"Round start left to the game: mode={__instance.GameModeVar.Value}, " +
                                   $"test={__instance.InTestModeVar.Value}, chefVar={__instance.ChefClientIdVar.Value}");
                return true;
            }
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

    // The score screen looks names up from the player objects that still exist; a blank or
    // "Unknown" there (e.g. a second chef the game never expected) falls back to the last known name.
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.GetNameForScoreData))]
    internal static class GetNameForScoreDataPatch
    {
        private static void Postfix(GameManager __instance, ScoreData scoreData, ref string __result)
        {
            if (!string.IsNullOrWhiteSpace(__result) && __result != "Unknown") return;
            var name = ChefLineup.LiveName(__instance, scoreData.ClientId);
            if (!string.IsNullOrWhiteSpace(name)) __result = name;
        }
    }

    // Shirt colors: recolor each human chef when it appears, and the chef on the end-of-round screen.
    [HarmonyPatch(typeof(ChefController), nameof(ChefController.OnNetworkSpawn))]
    internal static class ChefSpawnShirtPatch
    {
        private static void Postfix(ChefController __instance)
        {
            try { ShirtSync.ApplyTo(__instance); }
            catch (System.Exception e) { Plugin.Log.LogWarning($"Shirt color failed: {e.Message}"); }
            try { ShowOtherChefsHead(__instance); }
            catch (System.Exception e) { Plugin.Log.LogWarning($"Chef head fix failed: {e.Message}"); }
        }

        // The chef's head, hat, face and neck sit on the "ChefInvisible" layer, which the chef's
        // first-person camera doesn't draw, so you don't see the inside of your own head.
        // With several chefs that hid every OTHER chef's head too. Move other chefs' head
        // parts to the normal "Chef" layer on this machine. (Renderers only, no colliders.)
        private static void ShowOtherChefsHead(ChefController chef)
        {
            if (chef.IsControlled) return;
            int hidden = LayerMask.NameToLayer("ChefInvisible"), visible = LayerMask.NameToLayer("Chef");
            if (hidden < 0 || visible < 0) return;
            foreach (var r in chef.GetComponentsInChildren<Renderer>(true))
                if (r.gameObject.layer == hidden) r.gameObject.layer = visible;
        }
    }

    [HarmonyPatch(typeof(FakeChef), nameof(FakeChef.SetPlayer))]
    internal static class FakeChefShirtPatch
    {
        private static void Postfix(FakeChef __instance, PlayerController po)
        {
            try
            {
                if (po is ChefController chef && !chef.IsBotVar.Value)
                    ChefShirt.Apply(__instance.gameObject, ShirtSync.Get(chef.OwnerClientId));
            }
            catch (System.Exception e) { Plugin.Log.LogWarning($"Shirt color failed: {e.Message}"); }
        }
    }

    // Arms the early lobby-rat spawn only for an actual return from a round.
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.ReturnToLobby))]
    internal static class ReturnToLobbyPatch
    {
        private static void Prefix(GameManager __instance)
        {
            if (ChefLineup.IsHost(__instance)) LobbyReturn.ArmForReturn(__instance);
        }
    }

    // Vanilla resets the chef to Random when returning to the lobby; mirror that for picks.
    [HarmonyPatch(typeof(GameManager), "ResetLobbyVariables")]
    internal static class ResetLobbyVariablesPatch
    {
        private static void Postfix() => ChefLineup.Pins.Clear();
    }
}
