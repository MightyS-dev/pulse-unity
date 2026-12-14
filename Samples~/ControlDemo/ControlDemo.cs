using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Mightys.Pulse.Samples
{
    // Shows every App Control screen without a server: pick a screen, a language and a theme. Add this component to an empty
    // GameObject, or call ControlDemo.Create() from your own bootstrap code. Nothing is sent anywhere.
    public sealed class ControlDemo : MonoBehaviour
    {
        private static readonly ControlKind[] Kinds =
        {
            ControlKind.UpdateRequired, ControlKind.UpdateSuggested, ControlKind.VersionBlocked, ControlKind.Maintenance,
            ControlKind.MaintenanceUpcoming, ControlKind.Announcement, ControlKind.WhatsNew
        };
        private static readonly string[] Languages = { "en", "de", "fr", "es", "it", "pt-BR", "ja", "ko", "zh-Hans", "tr", "ru", "sr-Latn" };

        private int language;
        private bool dark = true, testBuild;
        private bool proofRunning;

        /// <summary>Creates a camera (when the scene has none) and the demo component.</summary>
        public static ControlDemo Create()
        {
            if (Camera.allCamerasCount == 0)
            {
                var camera = new GameObject("Demo Camera", typeof(Camera)).GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.16f, 0.35f, 0.62f);
            }
            return new GameObject("App Control demo").AddComponent<ControlDemo>();
        }

        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
                if (args[i] == "-controlproof") { proofRunning = true; StartCoroutine(Proof(args[i + 1])); }
        }

        private void OnGUI()
        {
            if (proofRunning || PulseControlPreview.IsShowing) return;
            var scale = Mathf.Max(1f, Screen.width / 540f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var y = 16f;
            foreach (var kind in Kinds)
            {
                if (GUI.Button(new Rect(16, y, 250, 34), kind.ToString())) PulseControlPreview.Show(kind, Languages[language], dark, testBuild);
                y += 40f;
            }
            if (GUI.Button(new Rect(16, y, 250, 34), "Language: " + Languages[language])) language = (language + 1) % Languages.Length;
            if (GUI.Button(new Rect(16, y + 40, 250, 34), dark ? "Theme: dark" : "Theme: light")) dark = !dark;
            if (GUI.Button(new Rect(16, y + 80, 250, 34), testBuild ? "Test build strip: on" : "Test build strip: off")) testBuild = !testBuild;
        }

        // Proof run: ControlDemo -controlproof <folder> goes through the screens, languages and themes and saves one picture each.
        private IEnumerator Proof(string folder)
        {
            Directory.CreateDirectory(folder);
            yield return null;
            var shapes = new[] { new Vector2Int(590, 1278), new Vector2Int(1278, 590), new Vector2Int(820, 1180) };
            var names = new[] { "portrait", "landscape", "tablet" };
            for (var s = 0; s < shapes.Length; s++)
            {
                Screen.SetResolution(shapes[s].x, shapes[s].y, false);
                for (var f = 0; f < 20; f++) yield return null;
                Debug.Log("[proof] " + names[s] + " screen " + Screen.width + "x" + Screen.height + " safe " + Screen.safeArea);
                foreach (var kind in s == 0 ? Kinds : new[] { ControlKind.UpdateRequired, ControlKind.UpdateSuggested, ControlKind.Maintenance, ControlKind.Announcement })
                    foreach (var code in s == 0 ? new[] { "en", "de" } : new[] { "de" })
                        foreach (var theme in s == 0 ? new[] { true, false } : new[] { true })
                            yield return Shot(folder, names[s] + "_" + kind + "_" + code + (theme ? "_dark" : "_light"), kind, code, theme, false, null);
                if (s != 0) continue;
                foreach (var code in Languages)
                    yield return Shot(folder, "portrait_UpdateRequired_" + code + "_dark", ControlKind.UpdateRequired, code, true, false, null);
                yield return Shot(folder, "portrait_Maintenance_ja_light", ControlKind.Maintenance, "ja", false, false, null);
                yield return Shot(folder, "portrait_WhatsNew_zh-Hans_dark", ControlKind.WhatsNew, "zh-Hans", true, false, null);
                yield return Shot(folder, "portrait_UpdateRequired_en_dark_testbuild", ControlKind.UpdateRequired, "en", true, true, null);
                yield return Shot(folder, "portrait_Maintenance_de_light_testbuild", ControlKind.Maintenance, "de", false, true, null);
                var longText = "This is a very long announcement body used to check that the card never overflows the screen. ";
                for (var i = 0; i < 6; i++) longText += longText;
                yield return Shot(folder, "portrait_Announcement_en_dark_longbody", ControlKind.Announcement, "en", true, false, longText);
                yield return Shot(folder, "portrait_Announcement_en_light_longbody", ControlKind.Announcement, "en", false, false, longText);
            }
            PulseControlPreview.Hide();
            File.WriteAllText(Path.Combine(folder, "_done.txt"), "done");
        }

        private static IEnumerator Shot(string folder, string name, ControlKind kind, string code, bool dark, bool testBuild, string body)
        {
            PulseControlPreview.Show(kind, code, dark, testBuild, body);
            for (var f = 0; f < 6; f++) yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            for (var f = 0; f < 4; f++) yield return null;
        }
    }
}
