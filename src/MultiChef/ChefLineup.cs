using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Collections;
using Unity.Netcode;

namespace MultiChef
{
    // Host-side state for who will be chef next round.
    // Pins = players picked by name; any remaining chef slots are filled at random at round start.
    internal static class ChefLineup
    {
        internal static readonly List<ulong> Pins = new List<ulong>();
        private static readonly System.Random Rng = new System.Random();

        // FixedString64Bytes holds 61 UTF-8 bytes.
        private const int MaxLabelBytes = 61;

        internal static bool IsHost(GameManager gm)
        {
            if (gm == null) return false;
            try
            {
                var nm = gm.NetworkManager;
                return nm != null && nm.IsListening && nm.IsServer && gm.IsSpawned;
            }
            catch { return false; }
        }

        // Only Versus with human chefs is ours; Co-op (bot chef), Party and test mode stay vanilla.
        internal static bool Applies(GameManager gm) =>
            gm.GameModeVar.Value == GameMode.Versus && !gm.InTestModeVar.Value && gm.ChefClientIdVar.Value != GameManager.CHEF_BOT;

        internal static List<ulong> Players(GameManager gm) => gm.NetworkManager.ConnectedClientsIds.ToList();

        internal static int MaxChefs(int players) =>
            System.Math.Max(1, Plugin.KeepOneRat.Value ? players - 1 : players);

        internal static int EffectiveCount(GameManager gm) =>
            System.Math.Max(1, System.Math.Min(Plugin.ChefCount.Value, MaxChefs(Players(gm).Count)));

        // Last known name per client id. Player objects are replaced between lobby and round,
        // so names can be briefly (or, for the score screen, permanently) unavailable.
        internal static readonly Dictionary<ulong, string> KnownNames = new Dictionary<ulong, string>();

        internal static string LiveName(GameManager gm, ulong id)
        {
            var pc = gm.GetControlledPlayerControllerForClient(id);
            string name = pc != null ? pc.UserNameVar.Value.ToString() : null;
            if (!string.IsNullOrWhiteSpace(name)) { KnownNames[id] = name; return name; }
            return KnownNames.TryGetValue(id, out var known) ? known : null;
        }

        internal static string NameOf(GameManager gm, ulong id) => LiveName(gm, id) ?? $"Player {id}";

        internal static void RememberNames(GameManager gm)
        {
            foreach (var pc in gm.AllPlayerControllers)
            {
                if (pc == null) continue;
                string name = pc.UserNameVar.Value.ToString();
                if (!string.IsNullOrWhiteSpace(name)) KnownNames[pc.ControllingClientIdVar.Value] = name;
            }
        }

        internal static void Prune(GameManager gm)
        {
            var players = Players(gm);
            Pins.RemoveAll(id => !players.Contains(id));
            int n = EffectiveCount(gm);
            if (Pins.Count > n) Pins.RemoveRange(n, Pins.Count - n);
            // Keep pins in connection order so the cycle below has a stable position.
            Pins.Sort((a, b) => players.IndexOf(a).CompareTo(players.IndexOf(b)));
        }

        internal static void TogglePin(GameManager gm, ulong id)
        {
            if (Pins.Remove(id)) return;
            if (Pins.Count >= EffectiveCount(gm)) return;
            Pins.Add(id);
            Prune(gm);
        }

        // Replaces the vanilla "change chef" cycle (Random -> each player) with a cycle over every
        // lineup that fits the chef count: all random, then one named chef, then two named chefs, ...
        // This is what unmodded clients drive with the normal arrows / lobby interactable.
        internal static void Cycle(GameManager gm, int change)
        {
            Prune(gm);
            var players = Players(gm);
            int n = EffectiveCount(gm);
            var options = new List<List<ulong>>();
            for (int k = 0; k <= System.Math.Min(n, players.Count); k++)
                AddCombinations(players, k, 0, new List<ulong>(), options);

            int current = options.FindIndex(o => o.SequenceEqual(Pins));
            if (current < 0) current = 0;
            int next = ((current + change) % options.Count + options.Count) % options.Count;
            Pins.Clear();
            Pins.AddRange(options[next]);
        }

        private static void AddCombinations(List<ulong> players, int k, int start, List<ulong> cur, List<List<ulong>> outList)
        {
            if (cur.Count == k) { outList.Add(new List<ulong>(cur)); return; }
            for (int i = start; i < players.Count; i++)
            {
                cur.Add(players[i]);
                AddCombinations(players, k, i + 1, cur, outList);
                cur.RemoveAt(cur.Count - 1);
            }
        }

        // Writes the lineup into the game's synced chef variables so every client's lobby
        // (settings screen and the in-world "Chef: ..." sign) shows it.
        internal static void SyncToLobby(GameManager gm)
        {
            Prune(gm);
            int n = EffectiveCount(gm);
            int randoms = n - Pins.Count;

            ulong id;
            if (Pins.Count > 0) id = Pins[0];
            else if (n > 1) id = gm.NetworkManager.LocalClientId; // any connected id: clients only show the name when id != Random
            else id = GameManager.CHEF_RANDOM;

            string label = (Pins.Count == 0 && n == 1) ? RandomWord() : BuildLabel(gm, randoms);
            var fs = new FixedString64Bytes(label);

            if (gm.ChefClientIdVar.Value != id) gm.ChefClientIdVar.Value = id;
            if (!gm.ChefClientNameVar.Value.Equals(fs)) gm.ChefClientNameVar.Value = fs;
        }

        internal static string RandomWord()
        {
            try { return "label_random".Translate(); } catch { return "Random"; }
        }

        internal static string BuildLabel(GameManager gm, int randoms)
        {
            var names = Pins.Select(id => NameOf(gm, id)).ToList();
            string rnd = randoms == 0 ? null : randoms == 1 ? RandomWord() : $"{randoms}x {RandomWord()}";
            for (int maxLen = 24; maxLen >= 3; maxLen--)
            {
                var parts = names.Select(s => s.Length > maxLen ? s.Substring(0, maxLen - 1) + "." : s).ToList();
                if (rnd != null) parts.Add(rnd);
                string label = string.Join(", ", parts);
                if (Encoding.UTF8.GetByteCount(label) <= MaxLabelBytes) return label;
            }
            return $"{Pins.Count + randoms} chefs";
        }

        // Called on the host at round start.
        internal static List<ulong> PickChefs(GameManager gm)
        {
            Prune(gm);
            var players = Players(gm);
            int n = EffectiveCount(gm);
            var chefs = new List<ulong>(Pins);
            foreach (var id in players.Where(p => !chefs.Contains(p)).OrderBy(_ => Rng.Next()))
            {
                if (chefs.Count >= n) break;
                chefs.Add(id);
            }
            Plugin.Log.LogInfo($"Chefs this round: {string.Join(", ", chefs.Select(c => NameOf(gm, c)))} " +
                               $"({Pins.Count} picked, {chefs.Count - Pins.Count} random, {players.Count} players)");
            return chefs;
        }
    }
}
