using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TearableUI.EditorTools
{
    /// <summary>Procedurally drawn sprites for the demo panels (so the package needs no image files).</summary>
    public static class TearableUIArt
    {
        public static string Folder => TearableUISetup.Root + "/Textures/";
        public const float PixelsPerUnit = 400f; // sprite pixels per canvas unit (mm) at multiplier 1

        public static Sprite Rounded => Get("TearableUI_Rounded", 128, (x, y, s) => RoundRect(x, y, s, 32f), 34);
        public static Sprite Shadow => Get("TearableUI_Shadow", 128, (x, y, s) => ShadowRect(x, y, s), 52);
        public static Sprite Circle => Get("TearableUI_Circle", 128, (x, y, s) => Disc(x, y, s), 0);
        public static Sprite Play => Get("TearableUI_IconPlay", 128, (x, y, s) => Tri(x, y, s, 0.36f, 0.72f, 0.24f), 0);
        public static Sprite Pause => Get("TearableUI_IconPause", 128, (x, y, s) => Bars(x, y, s), 0);
        public static Sprite Next => Get("TearableUI_IconNext", 128, (x, y, s) => Math.Max(Tri(x, y, s, 0.24f, 0.64f, 0.26f), Box(x, y, s, 0.66f, 0.26f, 0.76f, 0.74f)), 0);
        public static Sprite Prev => Get("TearableUI_IconPrev", 128, (x, y, s) => Math.Max(Tri(s - 1 - x, y, s, 0.24f, 0.64f, 0.26f), Box(s - 1 - x, y, s, 0.66f, 0.26f, 0.76f, 0.74f)), 0);
        public static Sprite Heart => Get("TearableUI_IconHeart", 128, (x, y, s) => HeartShape(x, y, s), 0);
        public static Sprite Restart => Get("TearableUI_IconRestart", 128, (x, y, s) => RestartShape(x, y, s), 0);
        public static Sprite Gear => Get("TearableUI_IconGear", 128, (x, y, s) => GearShape(x, y, s), 0);
        public static Sprite Exit => Get("TearableUI_IconExit", 128, (x, y, s) => ExitShape(x, y, s), 0);
        public static Sprite Cover => GetColor("TearableUI_Cover", 256, CoverArt);

        static Sprite Get(string name, int size, Func<int, int, int, float> alpha, int border)
        {
            string path = Folder + name + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y, size)) * 255f));
            tex.SetPixels32(px);
            return Save(tex, path, border);
        }

        static Sprite GetColor(string name, int size, Func<int, int, int, Color> color)
        {
            string path = Folder + name + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = color(x, y, size);
            tex.SetPixels(px);
            return Save(tex, path, 0);
        }

        static Sprite Save(Texture2D tex, string path, int border)
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.sRGBTexture = true;
            imp.spritePixelsPerUnit = PixelsPerUnit;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Trilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = new Vector4(border, border, border, border);
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------------------------------------------------------------- shapes (alpha 0..1, 1px antialias)
        static float Aa(float d) => Mathf.Clamp01(0.5f - d);

        static float RoundRect(int x, int y, int s, float r)
        {
            float cx = x + 0.5f - s * 0.5f, cy = y + 0.5f - s * 0.5f;
            float h = s * 0.5f - 1f;
            float qx = Mathf.Abs(cx) - (h - r), qy = Mathf.Abs(cy) - (h - r);
            float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
            return Aa(d);
        }

        static float ShadowRect(int x, int y, int s)
        {
            float cx = x + 0.5f - s * 0.5f, cy = y + 0.5f - s * 0.5f;
            float r = 30f, h = s * 0.5f - 22f;
            float qx = Mathf.Abs(cx) - (h - r), qy = Mathf.Abs(cy) - (h - r);
            float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
            float t = Mathf.Clamp01(1f - (d + 6f) / 26f);
            return t * t * (3f - 2f * t);
        }

        static float Disc(int x, int y, int s)
        {
            float cx = x + 0.5f - s * 0.5f, cy = y + 0.5f - s * 0.5f;
            return Aa(Mathf.Sqrt(cx * cx + cy * cy) - (s * 0.5f - 1.5f));
        }

        static float Box(int x, int y, int s, float x0, float y0, float x1, float y1)
        {
            float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
            float d = Mathf.Max(Mathf.Max(x0 - u, u - x1), Mathf.Max(y0 - v, v - y1)) * s;
            return Aa(d);
        }

        // Rounded-ish play triangle pointing right, between left..right, vertically centred.
        static float Tri(int x, int y, int s, float left, float right, float halfH)
        {
            float u = (x + 0.5f) / s, v = (y + 0.5f) / s - 0.5f;
            if (u < left) return Aa((left - u) * s);
            float t = (u - left) / (right - left);
            float lim = halfH * (1f - t);
            float d = Mathf.Max(Mathf.Abs(v) - lim, u - right) * s;
            return Aa(d * 0.9f);
        }

        static float Bars(int x, int y, int s) =>
            Math.Max(Box(x, y, s, 0.28f, 0.24f, 0.43f, 0.76f), Box(x, y, s, 0.57f, 0.24f, 0.72f, 0.76f));

        static float HeartShape(int x, int y, int s)
        {
            float u = ((x + 0.5f) / s - 0.5f) * 2.6f, v = ((y + 0.5f) / s - 0.42f) * 2.6f;
            float a = u * u + v * v - 1f;
            float f = a * a * a - u * u * v * v * v;
            return Mathf.Clamp01(-f * 18f);
        }

        // Circular arrow: a ring with a gap at the top right and an arrowhead pointing into the gap.
        static float RestartShape(int x, int y, int s)
        {
            float u = (x + 0.5f) / s - 0.5f, v = (y + 0.5f) / s - 0.5f;
            float r = Mathf.Sqrt(u * u + v * v), ang = Mathf.Atan2(v, u) * Mathf.Rad2Deg;
            const float R = 0.25f, T = 0.075f;
            float ring = (Mathf.Abs(r - R) - T * 0.5f) * s;
            if (ang > 30f && ang < 100f) ring = Mathf.Max(ring, 1f);
            // arrowhead at the 30 degree end, pointing counter-clockwise (into the gap)
            float a0 = 30f * Mathf.Deg2Rad;
            var p = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * R;
            var t = new Vector2(-Mathf.Sin(a0), Mathf.Cos(a0));
            var n = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
            var q = new Vector2(u, v) - p;
            float along = Vector2.Dot(q, t), across = Vector2.Dot(q, n);
            const float H = 0.17f, W = 0.13f;
            float head = Mathf.Max(-along, Mathf.Abs(across) - W * (1f - along / H)) * s;
            return Mathf.Max(Aa(ring), Aa(head * 0.9f));
        }

        // Eight-tooth gear with a round hole.
        static float GearShape(int x, int y, int s)
        {
            float u = (x + 0.5f) / s - 0.5f, v = (y + 0.5f) / s - 0.5f;
            float r = Mathf.Sqrt(u * u + v * v), ang = Mathf.Atan2(v, u);
            float tooth = Mathf.Clamp(Mathf.Cos(ang * 8f) * 2.2f, -1f, 1f) * 0.5f + 0.5f;
            float outer = 0.27f + 0.08f * tooth;
            float d = Mathf.Max(r - outer, 0.11f - r) * s;
            return Aa(d);
        }

        // Door bracket on the left and an arrow leaving to the right.
        static float ExitShape(int x, int y, int s)
        {
            float door = Math.Max(Box(x, y, s, 0.22f, 0.2f, 0.3f, 0.8f),
                Math.Max(Box(x, y, s, 0.22f, 0.72f, 0.5f, 0.8f), Box(x, y, s, 0.22f, 0.2f, 0.5f, 0.28f)));
            float arrow = Math.Max(Box(x, y, s, 0.4f, 0.46f, 0.66f, 0.54f), Tri(x, y, s, 0.62f, 0.84f, 0.17f));
            return Math.Max(door, arrow);
        }

        // Abstract warm cover: soft gradient, two overlapping discs and rounded corners.
        static Color CoverArt(int x, int y, int s)
        {
            float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
            var top = new Color(0.95f, 0.52f, 0.26f);
            var bottom = new Color(0.36f, 0.18f, 0.42f);
            var c = Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, v * 0.85f + u * 0.15f));
            float d1 = Vector2.Distance(new Vector2(u, v), new Vector2(0.62f, 0.58f));
            float d2 = Vector2.Distance(new Vector2(u, v), new Vector2(0.38f, 0.38f));
            c = Color.Lerp(c, new Color(1f, 0.85f, 0.55f), Mathf.Clamp01((0.22f - d1) * s * 0.5f) * 0.85f);
            c = Color.Lerp(c, new Color(0.15f, 0.1f, 0.2f), Mathf.Clamp01((0.18f - d2) * s * 0.5f) * 0.55f);
            float grain = (Mathf.PerlinNoise(u * 40f, v * 40f) - 0.5f) * 0.05f;
            c += new Color(grain, grain, grain);
            c.a = RoundRect(x, y, s, 26f);
            return c;
        }
    }
}
