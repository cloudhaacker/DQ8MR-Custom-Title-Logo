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
    // with your PNG on it as its child: same place, fitted inside the logo's box without stretching, drawn with the
    // transparent shader. NGUI here is the older kind where a widget is a 1x1 square sized by its transforms, so a
    // child follows the logo's position and scale tweens by itself; a small component copies the logo's fade.
    //
    // Optional Mods/TitleLogo/logo.txt:  scale = 1.0   x = 0   y = 0   (size multiplier and nudge in pixels)
    public class TitleLogoMod : MelonMod
    {
        public const string Version = "0.1.1";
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
                // UITexture draws with "Unlit/Texture" (no transparency) unless told otherwise; 0.1.0 showed a black box
                // with streaks where the PNG is see-through.
                Shader blend = Shader.Find("Unlit/Transparent Colored");
                if (blend != null) ut.shader = blend;
                else MelonLogger.Warning("shader Unlit/Transparent Colored not found; the picture may show a background");
                ut.mainTexture = tex;
                go.AddComponent<FollowAlpha>().Source = sprite;
            }
            float scale = 1f, dx = 0f, dy = 0f;
            ReadSettings(ref scale, ref dx, ref dy);

            // In this NGUI a widget is a 1x1 square sized by the scale of its transform and its parents (0.1.0 read
            // the logo's own scale, 1x1, and stretched the picture). As the logo's child, 1 unit = the logo's box, so
            // the picture's size is a fraction of it; the box's real shape comes from its scale in the world.
            Vector3 world = sprite.transform.lossyScale;
            float boxW = Mathf.Abs(world.x), boxH = Mathf.Abs(world.y);
            float boxAspect = boxW / Mathf.Max(1e-6f, boxH);
            float picAspect = tex.width / (float)tex.height;
            float sx = 1f, sy = 1f;
            if (picAspect > boxAspect) sy = boxAspect / picAspect;
            else sx = picAspect / boxAspect;
            sx *= scale;
            sy *= scale;
            // Pixels on the 2D screen: the UI root's scale turns world units into pixels.
            Vector3 rootScale = sprite.transform.root.lossyScale;
            float pxW = boxW / Mathf.Max(1e-6f, Mathf.Abs(rootScale.x)), pxH = boxH / Mathf.Max(1e-6f, Mathf.Abs(rootScale.y));
            ut.pivot = sprite.pivot;
            ut.depth = sprite.depth;
            ut.transform.localScale = new Vector3(sx, sy, 1f);
            ut.transform.localPosition = new Vector3(PivotShift(sprite.pivot, true) * (1f - sx) + dx / Mathf.Max(1f, pxW), PivotShift(sprite.pivot, false) * (1f - sy) + dy / Mathf.Max(1f, pxH), 0f);
            ut.color = new Color(1f, 1f, 1f, sprite.alpha);
            sprite.enabled = false;
            MelonLogger.Msg("title logo " + sprite.spriteName + " replaced: box about " + Mathf.Round(pxW) + "x" + Mathf.Round(pxH) + " px (shape " + boxAspect.ToString("0.00") + "), picture " + tex.width + "x" + tex.height + " (shape " + picAspect.ToString("0.00") + ") drawn at " + Mathf.Round(pxW * sx) + "x" + Mathf.Round(pxH * sy) + " px, pivot " + sprite.pivot + ", depth " + sprite.depth + ", shader " + (ut.shader != null ? ut.shader.name : "none") + (scale != 1f || dx != 0f || dy != 0f ? " (logo.txt: scale " + scale + ", x " + dx + ", y " + dy + ")" : ""));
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
