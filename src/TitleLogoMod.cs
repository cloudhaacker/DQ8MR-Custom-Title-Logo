using System;
using System.Globalization;
using System.IO;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(CustomTitleLogo.TitleLogoMod), "Custom Title Logo", CustomTitleLogo.TitleLogoMod.Version, "cloudhaacker (ideas, design, testing) and Claude (code)")]

namespace CustomTitleLogo
{
    // Shows your own picture in place of the Dragon Quest VIII logo on the title screen.
    //
    // The mod ships with no artwork. Put a PNG at Mods/TitleLogo/logo.png (transparent background works best); without
    // it the title screen is left exactly as it is.
    //
    // How (game 2.5.1): the title screen's iTitleTopWindow.Init picks the logo by language and sets it on an NGUI
    // UISprite (sprite "_title_logo_e", "_j", "_f", ...). After that, this mod hides that sprite and puts a UITexture
    // with your PNG on it as its child: same place, fitted inside the logo's box without stretching. NGUI here is the
    // older kind where a widget's pixel size is its scale, so a child follows the logo's position and scale tweens by
    // itself; a small component copies the logo's fade (alpha) every frame.
    //
    // Optional Mods/TitleLogo/logo.txt:  scale = 1.0   x = 0   y = 0   (size multiplier and nudge in pixels)
    public class TitleLogoMod : MelonMod
    {
        public const string Version = "0.1.0";
        private const string ChildName = "CustomTitleLogo";
        private static Texture2D logo;
        private static bool triedLoad;

        public override void OnInitializeMelon()
        {
            try
            {
                var init = typeof(iTitleTopWindow).GetMethod("Init");
                HarmonyInstance.Patch(init, null, new HarmonyLib.HarmonyMethod(typeof(TitleLogoMod).GetMethod("AfterInit", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
                MelonLogger.Msg("Custom Title Logo " + Version + ": hooked the title screen; picture: " + LogoPath());
            }
            catch (Exception e)
            {
                MelonLogger.Warning("could not hook the title screen: " + e.Message);
            }
        }

        private static string Folder() { return Path.Combine(Path.Combine(MelonUtils.GameDirectory, "Mods"), "TitleLogo"); }
        private static string LogoPath() { return Path.Combine(Folder(), "logo.png"); }

        private static Texture2D Logo()
        {
            if (triedLoad) return logo;
            triedLoad = true;
            string path = LogoPath();
            if (!File.Exists(path))
            {
                MelonLogger.Msg("no picture at " + path + "; the title screen keeps its own logo");
                return null;
            }
            try
            {
                Texture2D t = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                if (!ImageConversion.LoadImage(t, File.ReadAllBytes(path)))
                {
                    MelonLogger.Warning(path + " is not a PNG or JPG Unity can read; keeping the game's logo");
                    return null;
                }
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                t.name = "CustomTitleLogo";
                t.hideFlags = HideFlags.DontUnloadUnusedAsset; // the game clears unused textures between scenes
                logo = t;
                MelonLogger.Msg("loaded " + path + " (" + t.width + "x" + t.height + ")");
            }
            catch (Exception e)
            {
                MelonLogger.Warning("could not read " + path + ": " + e.Message);
            }
            return logo;
        }

        private static void AfterInit(iTitleTopWindow __instance)
        {
            try
            {
                Texture2D tex = Logo();
                if (tex == null) return;
                foreach (UISprite sprite in __instance.GetComponentsInChildren<UISprite>(true))
                {
                    if (sprite.spriteName == null || !sprite.spriteName.StartsWith("_title_logo")) continue;
                    Replace(sprite, tex);
                }
            }
            catch (Exception e)
            {
                MelonLogger.Warning("could not replace the title logo (the game's own logo stays): " + e);
            }
        }

        private static void Replace(UISprite sprite, Texture2D tex)
        {
            Transform existing = sprite.transform.Find(ChildName);
            UITexture ut = existing != null ? existing.GetComponent<UITexture>() : null;
            if (ut == null)
            {
                GameObject go = new GameObject(ChildName);
                go.layer = sprite.gameObject.layer;
                go.transform.parent = sprite.transform;
                go.transform.localRotation = Quaternion.identity;
                ut = go.AddComponent<UITexture>();
                ut.mainTexture = tex;
                go.AddComponent<FollowAlpha>().Source = sprite;
            }
            float scale = 1f, dx = 0f, dy = 0f;
            ReadSettings(ref scale, ref dx, ref dy);

            // Fit the picture inside the logo's box (its pixel size is its scale), keeping the picture's shape.
            Vector3 box = sprite.transform.localScale;
            float boxW = Mathf.Abs(box.x), boxH = Mathf.Abs(box.y);
            float fit = Mathf.Min(boxW / tex.width, boxH / tex.height) * scale;
            float w = tex.width * fit, h = tex.height * fit;
            ut.pivot = sprite.pivot;
            ut.depth = sprite.depth;
            // As a child, everything is in fractions of the logo's box.
            ut.transform.localScale = new Vector3(w / boxW, h / boxH, 1f);
            ut.transform.localPosition = new Vector3(PivotShift(sprite.pivot, true) * (boxW - w) / boxW + dx / boxW, PivotShift(sprite.pivot, false) * (boxH - h) / boxH + dy / boxH, 0f);
            ut.color = new Color(1f, 1f, 1f, sprite.alpha);
            sprite.enabled = false;
            MelonLogger.Msg("title logo " + sprite.spriteName + " replaced: box " + boxW + "x" + boxH + ", pivot " + sprite.pivot + ", depth " + sprite.depth + ", picture drawn " + Mathf.Round(w) + "x" + Mathf.Round(h) + (scale != 1f || dx != 0f || dy != 0f ? " (logo.txt: scale " + scale + ", x " + dx + ", y " + dy + ")" : ""));
        }

        // A smaller picture is centred in the logo's box whatever corner the box is measured from.
        private static float PivotShift(UIWidget.Pivot p, bool horizontal)
        {
            string n = p.ToString();
            if (horizontal) return n.EndsWith("Left") ? 0.5f : n.EndsWith("Right") ? -0.5f : 0f;
            return n.StartsWith("Top") ? -0.5f : n.StartsWith("Bottom") ? 0.5f : 0f;
        }

        private static void ReadSettings(ref float scale, ref float dx, ref float dy)
        {
            string path = Path.Combine(Folder(), "logo.txt");
            if (!File.Exists(path)) return;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (line.StartsWith("#") || eq <= 0) continue;
                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                float v;
                if (!float.TryParse(line.Substring(eq + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) continue;
                if (key == "scale" && v > 0f) scale = v;
                else if (key == "x") dx = v;
                else if (key == "y") dy = v;
            }
        }
    }

    // Keeps the picture's fade in step with the game's logo (the logo itself is hidden, but its fade still runs).
    public class FollowAlpha : MonoBehaviour
    {
        public UISprite Source;
        private UITexture _tex;

        private void LateUpdate()
        {
            if (Source == null) return;
            if (_tex == null) _tex = GetComponent<UITexture>();
            if (_tex == null) return;
            float a = Source.alpha;
            if (!Mathf.Approximately(_tex.alpha, a)) _tex.alpha = a;
            if (Source.enabled) Source.enabled = false; // the game may switch it back on
        }
    }
}
