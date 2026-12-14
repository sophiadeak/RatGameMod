using UnityEngine;

namespace MultiChef
{
    // Keeps the lobby's chef display in sync on the host, and draws the host-only
    // chef panel next to the game's lobby settings screen.
    internal class LobbyRunner : MonoBehaviour
    {
        private bool panelVisible = true;
        private Rect window = new Rect(16, 90, 270, 10);
        private float nextSync;

        private static bool InVersusLobby(GameManager gm) =>
            ChefLineup.IsHost(gm) && gm.CurrentGameState.Value == GameState.InLobby && ChefLineup.Applies(gm);

        private void Update()
        {
            var gm = GameManager.instance;
            if (!ChefLineup.IsHost(gm)) { ChefLineup.Pins.Clear(); return; }
            if (Time.unscaledTime < nextSync) return;
            nextSync = Time.unscaledTime + 0.25f;
            try
            {
                if (InVersusLobby(gm)) ChefLineup.SyncToLobby(gm);
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning($"Lobby sync failed: {e}");
                nextSync = Time.unscaledTime + 5f;
            }
        }

        private void OnGUI()
        {
            // Input System projects can't use UnityEngine.Input, so read the toggle key from IMGUI events.
            var ev = Event.current;
            if (ev.type == EventType.KeyDown && ev.keyCode == Plugin.PanelKey.Value)
            {
                panelVisible = !panelVisible;
                ev.Use();
            }

            if (!panelVisible) return;
            var gm = GameManager.instance;
            if (!InVersusLobby(gm)) return;
            if (!(GameCanvas.instance != null && GameCanvas.instance.CurrentScreen is LobbySettingsScreen)) return;

            // IMGUI draws in raw pixels, which is tiny on a Retina/4K screen: scale it to the screen height
            // (designed at 720p), times the user's UIScale setting.
            float scale = Mathf.Max(1f, Screen.height / 720f) * Mathf.Clamp(Plugin.UIScale.Value, 0.25f, 4f);
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            window = GUILayout.Window(0x4D43, window, DrawWindow, "MultiChef (host)");
            GUI.matrix = oldMatrix;
        }

        private void DrawWindow(int id)
        {
            var gm = GameManager.instance;
            var players = ChefLineup.Players(gm);
            int max = ChefLineup.MaxChefs(players.Count);
            int n = ChefLineup.EffectiveCount(gm);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Chefs: {Plugin.ChefCount.Value}", GUILayout.Width(90));
            GUI.enabled = Plugin.ChefCount.Value > 1;
            if (GUILayout.Button("-", GUILayout.Width(30))) SetCount(gm, Plugin.ChefCount.Value - 1);
            GUI.enabled = Plugin.ChefCount.Value < 8;
            if (GUILayout.Button("+", GUILayout.Width(30))) SetCount(gm, Plugin.ChefCount.Value + 1);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            if (n < Plugin.ChefCount.Value)
                GUILayout.Label($"Only {n} with {players.Count} player(s) in the lobby.");

            GUILayout.Space(6);
            GUILayout.Label("Pick chefs (unpicked slots are random):");
            foreach (var pid in players)
            {
                bool picked = ChefLineup.Pins.Contains(pid);
                GUI.enabled = picked || ChefLineup.Pins.Count < n;
                bool now = GUILayout.Toggle(picked, " " + ChefLineup.NameOf(gm, pid));
                GUI.enabled = true;
                if (now != picked)
                {
                    ChefLineup.TogglePin(gm, pid);
                    ChefLineup.SyncToLobby(gm);
                }
            }

            GUILayout.Space(6);
            GUILayout.Label($"Lobby shows: {gm.ChefClientNameVar.Value}");
            GUILayout.Label($"{Plugin.PanelKey.Value} hides this panel.");
            GUI.DragWindow();
        }

        private static void SetCount(GameManager gm, int value)
        {
            Plugin.ChefCount.Value = Mathf.Clamp(value, 1, 8); // saved to the config file automatically
            ChefLineup.SyncToLobby(gm);
        }
    }
}
