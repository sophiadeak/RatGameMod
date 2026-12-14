using UnityEngine;

namespace MultiChef
{
    // Keeps the lobby's chef display in sync on the host, and draws the host-only
    // chef panel next to the game's lobby settings screen.
    internal class LobbyRunner : MonoBehaviour
    {
        private bool panelVisible = true;
        private Rect window = new Rect(16, 90, 280, 10);
        private float nextSync;
        private Rect compact;
        private string lastHiddenReason = "startup";

        // Why the panel isn't drawn right now (null = draw it). Logged on change to help debugging.
        private string HiddenReason()
        {
            if (!panelVisible) return $"hidden with {Plugin.PanelKey.Value}";
            var gm = GameManager.instance;
            if (gm == null) return "no game manager";
            if (!ChefLineup.IsHost(gm)) return "not hosting";
            if (gm.CurrentGameState.Value != GameState.InLobby) return $"game state {gm.CurrentGameState.Value}";
            if (GameCanvas.instance == null || !(GameCanvas.instance.CurrentScreen is LobbySettingsScreen || CompactScreen()))
                return $"screen {(GameCanvas.instance?.CurrentScreen != null ? GameCanvas.instance.CurrentScreen.GetType().Name : "none")}";
            return null;
        }

        private static bool InVersusLobby(GameManager gm) =>
            ChefLineup.IsHost(gm) && gm.CurrentGameState.Value == GameState.InLobby && ChefLineup.Applies(gm);

        private void Update()
        {
            var gm = GameManager.instance;
            if (gm == null) return;
            if (Time.unscaledTime < nextSync) return;
            nextSync = Time.unscaledTime + 0.25f;
            try
            {
                ChefLineup.RememberNames(gm); // also on clients' machines if they run the mod
                ShirtSync.Tick();
                if (!ChefLineup.IsHost(gm)) { ChefLineup.Pins.Clear(); return; }
                LobbyReturn.EnsureHooked(gm);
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

            string hidden = HiddenReason();
            if (hidden != lastHiddenReason)
            {
                Plugin.Log.LogInfo(hidden == null ? "Panel shown" : $"Panel hidden: {hidden}");
                lastHiddenReason = hidden;
            }
            if (hidden != null) return;

            // IMGUI draws in raw pixels, which is tiny on a Retina/4K screen: scale it to the screen height
            // (designed at 720p), times the user's PanelScale setting.
            float scale = Mathf.Max(1f, Screen.height / 720f) * Mathf.Clamp(Plugin.UIScale.Value, 0.25f, 4f);
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            // Keep the window on screen even if it was dragged away or the resolution changed.
            float vw = Screen.width / scale, vh = Screen.height / scale;
            window.x = Mathf.Clamp(window.x, 0f, Mathf.Max(0f, vw - window.width));
            window.y = Mathf.Clamp(window.y, 0f, Mathf.Max(0f, vh - 40f));
            if (CompactScreen())
                compact = GUILayout.Window(0x4D44, new Rect(16, 90, 240, 10), DrawWindow, "MultiChef (host)");
            else
                window = GUILayout.Window(0x4D43, window, DrawWindow, "MultiChef (host)");
            GUI.matrix = oldMatrix;
        }

        // While walking around the lobby the cursor is locked, so show a small read-only summary
        // that points to the Game settings screen, where the full panel can be clicked.
        private static bool CompactScreen() => GameCanvas.instance != null && GameCanvas.instance.CurrentScreen is GameScreen;

        private void DrawWindow(int id)
        {
            var gm = GameManager.instance;
            if (CompactScreen())
            {
                if (ChefLineup.Applies(gm))
                    GUILayout.Label($"Chefs: {ChefLineup.EffectiveCount(gm)} ({gm.ChefClientNameVar.Value})");
                else
                    GUILayout.Label("Only active in Versus mode.");
                GUILayout.Label("Open Game settings to change.");
                return;
            }
            if (!ChefLineup.Applies(gm))
            {
                GUILayout.Label("MultiChef only changes Versus mode.\nSwitch Game mode to Versus to pick chefs.");
                GUILayout.Label($"{Plugin.PanelKey.Value} hides this panel.");
                GUI.DragWindow();
                return;
            }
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
