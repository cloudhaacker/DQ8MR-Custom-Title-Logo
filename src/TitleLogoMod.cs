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
    // The picture is Mods/TitleLogo/logo.png. The release ships the Dragon Quest VIII: Masterpiece Reborn logo there
    // (made by the Masterpiece Reborn team, included with their permission); any PNG can replace it. Without a picture
    // the title screen is left exactly as it is.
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
        public const string Version = "1.0.0";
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
            if (existing != null) return; // already done for this title screen
            GameObject go = new GameObject(ChildName);
            go.layer = sprite.gameObject.layer;
            go.transform.parent = sprite.transform;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = Vector3.one;
            UITexture ut = go.AddComponent<UITexture>();

            // The port loads Android menus and swaps their shaders for PC ones (PCShaderSwap); a plain
            // Shader.Find("Unlit/Transparent Colored") gave an opaque picture with a black box in 0.1.0 and 0.1.1. The
            // logo's own atlas material is known to draw transparency here, so the picture borrows its shader.
            Shader shader = null;
            string from = null;
            try
            {
                if (sprite.atlas != null && sprite.atlas.spriteMaterial != null) { shader = sprite.atlas.spriteMaterial.shader; from = "the logo's own atlas"; }
            }
            catch (Exception) { }
            if (shader == null) { try { shader = PCShaderSwap.Find("Unlit/Transparent Colored"); from = "PCShaderSwap"; } catch (Exception) { } }
            if (shader == null) { shader = Shader.Find("Unlit/Transparent Colored"); from = "Shader.Find"; }
            Material mat = new Material(shader);
            mat.mainTexture = tex;
            mat.name = "CustomTitleLogo";
            mat.hideFlags = HideFlags.DontUnloadUnusedAsset;
            ut.material = mat;
            ut.pivot = sprite.pivot;
            ut.depth = sprite.depth;
            ut.color = new Color(1f, 1f, 1f, sprite.alpha);

            float scale = 1f, dx = 0f, dy = 0f;
            ReadSettings(ref scale, ref dx, ref dy);
            LogoFollower f = go.AddComponent<LogoFollower>();
            f.Source = sprite;
            f.Picture = ut;
            f.PicAspect = tex.width / (float)tex.height;
            f.Scale = scale;
            f.Dx = dx;
            f.Dy = dy;
            f.Label = "title logo " + sprite.spriteName + ": picture " + tex.width + "x" + tex.height + ", shader " + (shader != null ? shader.name : "none") + " (from " + from + ")"
                + (scale != 1f || dx != 0f || dy != 0f ? ", logo.txt: scale " + scale + ", x " + dx + ", y " + dy : "");
            sprite.enabled = false;
            MelonLogger.Msg(f.Label + "; sizing it once the logo has its size");
        }

        internal static float PivotShiftFor(UIWidget.Pivot p, bool horizontal) { return PivotShift(p, horizontal); }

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

    // Keeps the picture fitted to the game's logo, every frame: in this NGUI (2.x) a widget is a 1x1 square sized by
    // its transform, and the title screen sizes the logo only after it is set up (it was 1x1 then: 0.1.0 and 0.1.1
    // stretched the picture to the box). As the logo's child, 1 unit = the logo's box, so the picture's scale is a
    // fraction of it; the box's shape comes from its world scale. Also copies the logo's fade (alpha).
    public class LogoFollower : MonoBehaviour
    {
        public UISprite Source;
        public UITexture Picture;
        public float PicAspect = 1f, Scale = 1f, Dx, Dy;
        public string Label;
        private Vector3 _lastWorld = new Vector3(-1f, -1f, -1f);
        private bool _logged;
        private int _frames;

        private void LateUpdate()
        {
            if (Source == null || Picture == null) return;
            if (Source.enabled) Source.enabled = false; // the game may switch it back on
            float a = Source.alpha;
            if (!Mathf.Approximately(Picture.alpha, a)) Picture.alpha = a;

            Vector3 world = Source.transform.lossyScale;
            if (!_logged && ++_frames == 120)
            {
                _logged = true; // never got a pixel size from the logo's own scale: report what there is
                MelonLogger.Msg(Label + "; after 120 frames: logo scale " + Source.transform.localScale + ", world " + world + ", root " + Source.transform.root.lossyScale + ", picture scale " + Picture.transform.localScale);
            }
            if (world == _lastWorld) return;
            _lastWorld = world;
            float boxW = Mathf.Abs(world.x), boxH = Mathf.Abs(world.y);
            if (boxW <= 0f || boxH <= 0f) return;
            float boxAspect = boxW / boxH;
            float sx = 1f, sy = 1f;
            if (PicAspect > boxAspect) sy = boxAspect / PicAspect;
            else sx = PicAspect / boxAspect;
            sx *= Scale;
            sy *= Scale;
            // The logo's size in pixels: its own scale in NGUI 2.x (once the title screen has set it).
            Vector3 local = Source.transform.localScale;
            float pxW = Mathf.Abs(local.x), pxH = Mathf.Abs(local.y);
            Picture.transform.localScale = new Vector3(sx, sy, 1f);
            Picture.transform.localPosition = new Vector3(
                TitleLogoMod.PivotShiftFor(Source.pivot, true) * (1f - sx) + (pxW > 2f ? Dx / pxW : 0f),
                TitleLogoMod.PivotShiftFor(Source.pivot, false) * (1f - sy) + (pxH > 2f ? Dy / pxH : 0f), 0f);
            Picture.MarkAsChanged();
            if (!_logged && pxW > 2f && pxH > 2f)
            {
                _logged = true;
                MelonLogger.Msg(Label + "; logo box " + Mathf.Round(pxW) + "x" + Mathf.Round(pxH) + " px (shape " + boxAspect.ToString("0.00") + "), picture drawn " + Mathf.Round(pxW * sx) + "x" + Mathf.Round(pxH * sy) + " px, pivot " + Source.pivot + ", depth " + Source.depth);
            }
        }
    }
}
