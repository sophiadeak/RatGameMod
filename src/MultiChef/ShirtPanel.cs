using UnityEngine;

namespace MultiChef
{
    // A "Chef shirt" picker shown next to the game's rat customization screen in the lobby.
    // Any player with the mod can use it (not just the host).
    internal class ShirtPanel : MonoBehaviour
    {
        private Rect window = new Rect(16, 90, 230, 10);
        private GUIStyle swatch;

        private static bool OnCustomizationScreen() =>
            GameCanvas.instance != null && GameCanvas.instance.CurrentScreen is CustomizationScreen;

        private void OnGUI()
        {
            if (!OnCustomizationScreen()) return;
            float scale = Mathf.Max(1f, Screen.height / 720f) * Mathf.Clamp(Plugin.UIScale.Value, 0.25f, 4f);
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float vw = Screen.width / scale, vh = Screen.height / scale;
            window.x = Mathf.Clamp(window.x, 0f, Mathf.Max(0f, vw - window.width));
            window.y = Mathf.Clamp(window.y, 0f, Mathf.Max(0f, vh - 40f));
            window = GUILayout.Window(0x4D45, window, Draw, "Chef shirt (MultiChef)");
            GUI.matrix = old;
        }

        private void Draw(int id)
        {
            if (swatch == null)
            {
                swatch = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
                swatch.normal.textColor = swatch.hover.textColor = swatch.active.textColor = Color.white;
            }
            GUILayout.Label("Your shirt when you're a chef:");
            int current = ChefShirt.Clamp(Plugin.ChefShirtColor.Value);
            var oldBg = GUI.backgroundColor;
            for (int i = 0; i < ChefShirt.Options.Length; i++)
            {
                var opt = ChefShirt.Options[i];
                GUI.backgroundColor = i == 0 ? new Color(0.25f, 0.24f, 0.30f) : opt.Color;
                string label = (i == current ? "> " : "   ") + opt.Name + (i == current ? "  (picked)" : "");
                if (GUILayout.Button(label, swatch, GUILayout.Height(24)) && i != current)
                    ShirtSync.SetMyPick(i);
            }
            GUI.backgroundColor = oldBg;
            GUILayout.Space(4);
            GUILayout.Label("Only players with MultiChef see shirt colors.");
            GUI.DragWindow();
        }
    }
}
