using TearableUI.Demo;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TearableUI.EditorTools
{
    /// <summary>
    /// Builds the hand-made demo panels (game pause menu, music player) as ordinary world-space uGUI canvases (1 canvas unit = 1 mm).
    /// They are plain UI: nothing in them knows about tearing until <see cref="TearableUISetup.MakeTearable"/> runs.
    /// </summary>
    public static class TearableUIDemoPanels
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        // The palette the builders below draw with. Each demo panel swaps in its own (see WithPalette).
        static Color Graphite, Card, CardHi, Line, Ink, Soft, Faint, Accent, Teal, Rose;
        static TearableUIDemoPanels() => Use(Graphite_);

        /// <summary>Colours for one demo panel style.</summary>
        public struct Palette { public string panel, card, cardHi, line, ink, soft, faint, accent, teal, rose; }

        /// <summary>Neutral graphite with orange (scene hint and buttons).</summary>
        public static readonly Palette Graphite_ = new Palette { panel = "#1D1F24", card = "#272A31", cardHi = "#30343C", line = "#3A3E47",
            ink = "#F2F1EE", soft = "#A3A7B0", faint = "#6D717A", accent = "#F08A3C", teal = "#5DB8A2", rose = "#E26A7C" };
        /// <summary>Game menu: deep navy with gold.</summary>
        public static readonly Palette Arcade = new Palette { panel = "#131833", card = "#1D2447", cardHi = "#28315C", line = "#323C6B",
            ink = "#F4F6FF", soft = "#A8B0D8", faint = "#6E77A6", accent = "#FFC447", teal = "#5FD3B8", rose = "#FF6B8B" };
        /// <summary>Media app: warm daylight paper with tomato red.</summary>
        public static readonly Palette Daylight = new Palette { panel = "#F4EFE7", card = "#E9E2D7", cardHi = "#DED5C7", line = "#D2C8B8",
            ink = "#24211D", soft = "#6E675D", faint = "#9B9286", accent = "#E2533D", teal = "#2E8C7A", rose = "#D9475F" };

        static void Use(Palette p)
        {
            Graphite = Hex(p.panel); Card = Hex(p.card); CardHi = Hex(p.cardHi); Line = Hex(p.line); Ink = Hex(p.ink);
            Soft = Hex(p.soft); Faint = Hex(p.faint); Accent = Hex(p.accent); Teal = Hex(p.teal); Rose = Hex(p.rose);
        }

        static T WithPalette<T>(Palette p, System.Func<T> build)
        {
            Use(p);
            try { return build(); }
            finally { Use(Graphite_); }
        }

        // ---------------------------------------------------------------- primitives
        public static Canvas NewCanvas(string name, float w, float h, bool paper = true, float scale = 0.001f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 4f;
            go.AddComponent<GraphicRaycaster>();
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = Vector3.one * scale;
            if (!paper) return canvas;

            var shadow = Stretch(rt, "Shadow", -14f);
            Img(shadow, TearableUIArt.Shadow, new Color(0f, 0f, 0f, 0.55f), 0.39f);
            var bg = Stretch(rt, "Background", 0f);
            Img(bg, TearableUIArt.Rounded, Graphite, 0.45f);
            Stretch(rt, "Content", 0f);
            return canvas;
        }

        public static RectTransform Content(Canvas c) => (RectTransform)c.transform.Find("Content");

        /// <summary>Rectangle from the parent's top-left, in mm.</summary>
        public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = New(parent, name);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Full-width strip at a distance from the parent's top.</summary>
        public static RectTransform Strip(Transform parent, string name, float left, float top, float right, float h)
        {
            var rt = New(parent, name);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(left, -top - h);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Anchored(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = New(parent, name);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name, float inset)
        {
            var rt = New(parent, name);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static RectTransform New(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static Image Img(RectTransform rt, Sprite sprite, Color color, float multiplier = 1f)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = multiplier;
            }
            else img.preserveAspect = true;
            return img;
        }

        static Image Pill(RectTransform rt, Color color, float height) => Img(rt, TearableUIArt.Rounded, color, 16f / height);

        public static TextMeshProUGUI Txt(RectTransform rt, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool bold = false)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            return t;
        }

        static Image Icon(Transform parent, Sprite sprite, Color color, float size)
        {
            var rt = Anchored(parent, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            return Img(rt, sprite, color);
        }

        static Button RoundButton(Transform parent, string name, Vector2 anchor, Vector2 pos, float size, Color fill, Sprite icon, Color iconColor, float iconSize)
        {
            var rt = Anchored(parent, name, anchor, pos, new Vector2(size, size));
            var bg = Img(rt, TearableUIArt.Circle, fill);
            bg.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            b.colors = colors;
            Icon(rt, icon, iconColor, iconSize);
            return b;
        }

        // ---------------------------------------------------------------- panel 1: game pause menu
        public static Canvas PauseMenu() => WithPalette(Arcade, BuildPauseMenu);

        static Canvas BuildPauseMenu()
        {
            var c = NewCanvas("Pause Menu Panel", 340f, 250f);
            var content = Content(c);

            var header = Box(content, "Header", 18f, 16f, 304f, 34f);
            Txt(Strip(header, "Title", 0f, 0f, 0f, 20f), "Paused", 15f, Ink, bold: true);
            var dot = Anchored(header, "Round Dot", new Vector2(0f, 0f), new Vector2(1f, 3f), new Vector2(5f, 5f));
            Img(dot, TearableUIArt.Circle, Accent);
            Txt(Strip(header, "Subtitle", 9f, 22f, 0f, 12f), "Round 2 of 5  ·  1:42 left", 7f, Soft);

            MenuButton(content, "Resume", 18f, 60f, TearableUIArt.Play, "Resume", "Back to the match", true);
            MenuButton(content, "Restart", 176f, 60f, TearableUIArt.Restart, "Restart", "Start this round over", false);
            MenuButton(content, "Settings", 18f, 142f, TearableUIArt.Gear, "Settings", "Comfort, audio, controls", false);
            MenuButton(content, "Quit", 176f, 142f, TearableUIArt.Exit, "Quit to lobby", "Progress is saved", false);

            Txt(Box(content, "Footer", 18f, 226f, 304f, 12f), "Grab two edges and pull to tear  ·  every piece still works", 6.5f, Faint);
            return c;
        }

        // A large menu button sized for ray and poke: round icon, label and a short hint.
        static void MenuButton(Transform parent, string name, float x, float y, Sprite icon, string label, string hint, bool primary)
        {
            var card = Box(parent, name, x, y, 146f, 74f);
            var bg = Img(card, TearableUIArt.Rounded, primary ? Accent : Card, 0.8f);
            bg.raycastTarget = true;
            var b = card.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            b.colors = colors;

            var ink = primary ? Graphite : Ink;
            var disc = Anchored(card, "Icon Disc", new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(34f, 34f));
            Img(disc, TearableUIArt.Circle, primary ? new Color(1f, 1f, 1f, 0.28f) : CardHi);
            Icon(disc, icon, ink, 20f);

            Txt(Strip(card, "Label", 54f, 22f, 8f, 16f), label, 11f, ink, bold: true);
            var hintText = Txt(Strip(card, "Hint", 54f, 39f, 8f, 11f), hint, 6.5f,
                primary ? new Color(Graphite.r, Graphite.g, Graphite.b, 0.75f) : Soft);

            var block = card.gameObject.AddComponent<TearBlock>();
            block.compactBelow = 0.125f;
            block.hideWhenCompact = new[] { hintText.gameObject };
        }

        // ---------------------------------------------------------------- panel 2: music player
        public static Canvas Player() => WithPalette(Daylight, BuildPlayer);

        static Canvas BuildPlayer()
        {
            var c = NewCanvas("Player Panel", 300f, 300f);
            var content = Content(c);

            var art = Box(content, "Cover", 18f, 18f, 120f, 120f);
            Img(art, TearableUIArt.Cover, Color.white);

            var info = Box(content, "Track Info", 150f, 18f, 132f, 120f);
            Txt(Strip(info, "Kicker", 0f, 4f, 0f, 10f), "NOW PLAYING", 6.5f, Accent, bold: true);
            Txt(Strip(info, "Title", 0f, 18f, 0f, 20f), "Paper Planes", 14f, Ink, bold: true);
            Txt(Strip(info, "Artist", 0f, 40f, 0f, 12f), "Low Orbit", 8.5f, Soft);
            var track = Strip(info, "Progress", 0f, 92f, 0f, 5f);
            Pill(track, Line, 5f);
            var fill = New(track, "Fill");
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.33f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            Pill(fill, Accent, 5f);
            var elapsed = Txt(Strip(info, "Elapsed", 0f, 101f, 60f, 10f), "1:12", 6.5f, Soft);
            Txt(Strip(info, "Length", 60f, 101f, 0f, 10f), "3:40", 6.5f, Soft, TextAlignmentOptions.MidlineRight);

            var controls = Box(content, "Controls", 18f, 150f, 264f, 56f);
            var center = new Vector2(0.5f, 0.5f);
            RoundButton(controls, "Previous", center, new Vector2(-60f, 0f), 34f, CardHi, TearableUIArt.Prev, Ink, 16f);
            var play = RoundButton(controls, "Play", center, Vector2.zero, 50f, Accent, TearableUIArt.Pause, Graphite, 22f);
            RoundButton(controls, "Next", center, new Vector2(60f, 0f), 34f, CardHi, TearableUIArt.Next, Ink, 16f);
            var like = RoundButton(controls, "Like", new Vector2(1f, 0.5f), new Vector2(-4f, 0f), 28f, Card, TearableUIArt.Heart, Rose, 14f);
            like.transition = Selectable.Transition.ColorTint;

            var player = controls.gameObject.AddComponent<TearDemoPlayer>();
            player.playButton = play;
            player.playIcon = play.transform.Find("Icon").GetComponent<Image>();
            player.playSprite = TearableUIArt.Play;
            player.pauseSprite = TearableUIArt.Pause;
            player.progressFill = fill;
            player.elapsedLabel = elapsed;

            var next = Box(content, "Up Next", 18f, 216f, 264f, 66f);
            Img(next, TearableUIArt.Rounded, Card, 0.8f);
            Txt(Strip(next, "Label", 12f, 8f, 12f, 10f), "UP NEXT", 6.5f, Faint, bold: true);
            QueueRow(next, 22f, "Static Bloom", "Mira Vale", "3:12");
            QueueRow(next, 42f, "Night Ferry", "Ohm Garden", "4:05");
            return c;
        }

        static void QueueRow(Transform parent, float top, string title, string artist, string length)
        {
            var row = Strip(parent, title, 12f, top, 12f, 18f);
            Txt(Strip(row, "Title", 0f, 0f, 44f, 10f), title, 8f, Ink);
            Txt(Strip(row, "Artist", 0f, 10f, 44f, 8f), artist, 6f, Soft);
            Txt(Anchored(row, "Length", new Vector2(1f, 0.5f), Vector2.zero, new Vector2(40f, 12f)), length, 7f, Soft, TextAlignmentOptions.MidlineRight);
        }

        // ---------------------------------------------------------------- helpers for the scene
        /// <summary>A small rounded label floating in the scene (not tearable).</summary>
        public static Canvas Hint(string text, float w, float h)
        {
            var c = NewCanvas("Tearable UI VR Hint", w, h, false);
            var bg = Stretch((RectTransform)c.transform, "Background", 0f);
            Img(bg, TearableUIArt.Rounded, new Color(Graphite.r, Graphite.g, Graphite.b, 0.82f), 16f / h);
            var t = Txt(Stretch(bg, "Text", 0f), text, 7.5f, Ink, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.Normal;
            return c;
        }

        /// <summary>A small pill button floating in the scene.</summary>
        public static (Canvas canvas, Button button) PillButton(string name, string label, float w, float h)
        {
            var c = NewCanvas(name, w, h, false);
            var bg = Stretch((RectTransform)c.transform, "Button", 0f);
            var img = Pill(bg, CardHi, h);
            img.raycastTarget = true;
            var b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            Txt(Stretch(bg, "Label", 0f), label, 8f, Ink, TextAlignmentOptions.Center, true);
            return (c, b);
        }
    }
}
