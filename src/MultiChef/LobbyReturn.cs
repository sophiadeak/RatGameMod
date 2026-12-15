using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace MultiChef
{
    // After "Return to lobby" the game only gives players their lobby rat once EVERY machine has
    // finished loading the lobby (OnLoadEventCompleted). Until then, anyone who loaded faster has
    // no character: a stuck, zoomed-in camera and no movement. With more players the wait is longer.
    // Host-side fix: spawn each player's lobby rat as soon as both the host and that player have
    // loaded the lobby. The game's own check afterwards skips players who already have one.
    internal static class LobbyReturn
    {
        private const string LobbyScene = "LobbyScene";
        private static NetworkSceneManager hooked;
        private static bool hostLobbyLoaded;
        private static readonly HashSet<ulong> loaded = new HashSet<ulong>();
        // Only players who were in the game when "Return to lobby" started. Players who JOIN a lobby
        // get their rat from the game itself (on connect); spawning for them too gave them two rats
        // and a broken camera (fixed in 0.3.1).
        private static readonly HashSet<ulong> returning = new HashSet<ulong>();

        // Called (host only) right before the game starts loading the lobby after a round.
        internal static void ArmForReturn(GameManager gm)
        {
            returning.Clear();
            foreach (var id in gm.NetworkManager.ConnectedClientsIds) returning.Add(id);
            hostLobbyLoaded = false;
            loaded.Clear();
        }

        internal static void EnsureHooked(GameManager gm)
        {
            var sm = gm.NetworkManager.SceneManager;
            if (sm == null || sm == hooked) return;
            hooked = sm;
            sm.OnLoadComplete += OnLoadComplete;
            sm.OnLoadEventCompleted += (scene, mode, done, timedOut) => { if (scene == LobbyScene) returning.Clear(); };
        }

        private static void OnLoadComplete(ulong clientId, string sceneName, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            try
            {
                var gm = GameManager.instance;
                if (sceneName != LobbyScene || returning.Count == 0 || !ChefLineup.IsHost(gm)) return;
                if (gm.CurrentGameState.Value != GameState.InLobby) return;

                if (clientId == gm.NetworkManager.LocalClientId) hostLobbyLoaded = true;
                else loaded.Add(clientId);
                if (!hostLobbyLoaded) return;

                SpawnIfMissing(gm, gm.NetworkManager.LocalClientId);
                foreach (var id in loaded) SpawnIfMissing(gm, id);
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning($"Early lobby spawn failed (the game will still spawn everyone once all have loaded): {e}");
            }
        }

        private static void SpawnIfMissing(GameManager gm, ulong clientId)
        {
            if (!returning.Contains(clientId) || !gm.NetworkManager.ConnectedClientsIds.Contains(clientId)) return;
            if (gm.GetControlledPlayerControllerForClient(clientId) != null) return;
            var spawn = Object.FindAnyObjectByType<RatSpawn>();
            if (spawn == null) return;

            // Same as the game's GameManager.CheckForNonExistingPlayers, for one player.
            var obj = Object.Instantiate(PrefabManager.instance.RatObject);
            obj.transform.position = spawn.transform.position;
            obj.GetComponent<PlayerController>().ControllingClientIdVar.Value = clientId;
            obj.SpawnWithOwnership(clientId, destroyWithScene: true);
            returning.Remove(clientId);
            Plugin.Log.LogInfo($"Lobby rat spawned early for {ChefLineup.NameOf(gm, clientId)}");
        }
    }
}
