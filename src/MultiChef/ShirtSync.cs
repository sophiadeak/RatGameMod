using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace MultiChef
{
    // Shares each player's chef shirt pick between players who have the mod.
    // Clients send their pick to the host; the host sends the full table to everyone.
    // Uses Netcode "named messages": players without the mod never register these names,
    // so they ignore them and keep seeing the normal chef.
    internal static class ShirtSync
    {
        private const string MsgPick = "MultiChef.ShirtPick";
        private const string MsgTable = "MultiChef.ShirtTable";

        internal static readonly Dictionary<ulong, int> Picks = new Dictionary<ulong, int>();
        private static CustomMessagingManager registeredOn;
        private static NetworkManager callbacksOn;
        private static bool active;

        internal static int Get(ulong clientId) => Picks.TryGetValue(clientId, out var v) ? ChefShirt.Clamp(v) : 0;

        // Called a few times a second from LobbyRunner.
        internal static void Tick()
        {
            var nm = NetworkManager.Singleton;
            bool nowActive = nm != null && nm.IsListening && (nm.IsServer || nm.IsConnectedClient);
            if (!nowActive)
            {
                if (active) { Picks.Clear(); registeredOn = null; }
                active = false;
                return;
            }
            if (active && registeredOn == nm.CustomMessagingManager) return;

            active = true;
            registeredOn = nm.CustomMessagingManager;
            registeredOn.RegisterNamedMessageHandler(MsgPick, OnPick);
            registeredOn.RegisterNamedMessageHandler(MsgTable, OnTable);
            if (nm.IsServer && callbacksOn != nm)
            {
                callbacksOn = nm;
                nm.OnClientConnectedCallback += id => { if (nm.IsServer) SendTable(id); };
                nm.OnClientDisconnectCallback += id => { if (nm.IsServer && Picks.Remove(id)) SendTable(null); };
            }
            Picks.Clear();
            Picks[nm.LocalClientId] = ChefShirt.Clamp(Plugin.ChefShirtColor.Value);
            if (!nm.IsServer) SendPick();
            Plugin.Log.LogInfo($"Shirt sync ready ({(nm.IsServer ? "host" : "client")}), my shirt: {ChefShirt.Options[Get(nm.LocalClientId)].Name}");
        }

        // The local player changed their pick in the customization screen.
        internal static void SetMyPick(int option)
        {
            Plugin.ChefShirtColor.Value = ChefShirt.Clamp(option); // saved to the config file
            var nm = NetworkManager.Singleton;
            if (!active || nm == null) return;
            Picks[nm.LocalClientId] = Plugin.ChefShirtColor.Value;
            if (nm.IsServer) SendTable(null); else SendPick();
            ApplyAll();
        }

        private static void SendPick()
        {
            var nm = NetworkManager.Singleton;
            using (var w = new FastBufferWriter(8, Allocator.Temp))
            {
                w.WriteValueSafe(ChefShirt.Clamp(Plugin.ChefShirtColor.Value));
                nm.CustomMessagingManager.SendNamedMessage(MsgPick, NetworkManager.ServerClientId, w, NetworkDelivery.Reliable);
            }
        }

        private static void SendTable(ulong? to)
        {
            var nm = NetworkManager.Singleton;
            using (var w = new FastBufferWriter(4 + Picks.Count * 12, Allocator.Temp))
            {
                w.WriteValueSafe(Picks.Count);
                foreach (var kv in Picks) { w.WriteValueSafe(kv.Key); w.WriteValueSafe(kv.Value); }
                if (to.HasValue)
                {
                    if (to.Value != nm.LocalClientId)
                        nm.CustomMessagingManager.SendNamedMessage(MsgTable, to.Value, w, NetworkDelivery.Reliable);
                }
                else
                {
                    foreach (var id in nm.ConnectedClientsIds)
                        if (id != nm.LocalClientId)
                            nm.CustomMessagingManager.SendNamedMessage(MsgTable, id, w, NetworkDelivery.Reliable);
                }
            }
        }

        private static void OnPick(ulong sender, FastBufferReader reader)
        {
            try
            {
                var nm = NetworkManager.Singleton;
                if (nm == null || !nm.IsServer) return;
                reader.ReadValueSafe(out int pick);
                Picks[sender] = ChefShirt.Clamp(pick);
                SendTable(null);
                ApplyAll();
            }
            catch (System.Exception e) { Plugin.Log.LogWarning($"Bad shirt pick from {sender}: {e.Message}"); }
        }

        private static void OnTable(ulong sender, FastBufferReader reader)
        {
            try
            {
                var nm = NetworkManager.Singleton;
                if (nm == null || nm.IsServer || sender != NetworkManager.ServerClientId) return;
                reader.ReadValueSafe(out int count);
                if (count < 0 || count > 64) return;
                Picks.Clear();
                for (int i = 0; i < count; i++)
                {
                    reader.ReadValueSafe(out ulong id);
                    reader.ReadValueSafe(out int pick);
                    Picks[id] = ChefShirt.Clamp(pick);
                }
                Picks[nm.LocalClientId] = ChefShirt.Clamp(Plugin.ChefShirtColor.Value);
                ApplyAll();
            }
            catch (System.Exception e) { Plugin.Log.LogWarning($"Bad shirt table: {e.Message}"); }
        }

        // Recolors every human chef currently in the game.
        internal static void ApplyAll()
        {
            var gm = GameManager.instance;
            if (gm == null) return;
            foreach (var chef in gm.ChefControllers)
                ApplyTo(chef);
        }

        internal static void ApplyTo(ChefController chef)
        {
            if (chef == null || chef.IsBotVar.Value) return;
            ChefShirt.Apply(chef.gameObject, Get(chef.OwnerClientId));
        }
    }
}
