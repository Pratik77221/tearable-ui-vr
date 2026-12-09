#if TEARABLEUI_META
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using P = TearableUI.EditorTools.TearableUIDemoPanels;

namespace TearableUI.EditorTools.Meta
{
    /// <summary>
    /// A Quick Settings panel made only from the Meta Interaction SDK's UI Set (Quest Dark): its backplate,
    /// system shelf buttons, switches, sliders and buttons, with Horizon OS icons. It shows that panels built
    /// with another UI kit tear the same way as hand-made ones. Sizes are in UI Set units (0.5 mm).
    /// </summary>
    public static class MetaQuickSettingsPanel
    {
        const string Kit = "Packages/com.meta.xr.sdk.interaction/Runtime/Sample/Objects/UISet/Prefabs/";
        const string Icons = "Packages/com.meta.xr.sdk.interaction/Runtime/Sample/Textures/OCUIIconSet/OCUI_24_Filled_2x.png";
        const float W = 600f, H = 640f, Pad = 32f, Inner = W - Pad * 2f;

        static Dictionary<string, Sprite> _icons;
        static TMP_FontAsset _font;
        static Color _ink = Color.white, _soft = new Color(1f, 1f, 1f, 0.6f);

        public static Canvas Build()
        {
            _icons = AssetDatabase.LoadAllAssetsAtPath(Icons).OfType<Sprite>()
                .ToDictionary(s => s.name.Replace("icon_", "").Replace("_24_Filled", ""), s => s);
            var shelfPrefab = Load("Button/UnityUIToggleBased/ButtonShelf_IconAndLabel_Toggle");
            var label = shelfPrefab.transform.Find("Content/Background/Elements/Label (1)").GetComponent<TMP_Text>();
            _font = label.font;
            _ink = label.color;
            var sliderLabel = Load("Slider/SmallSlider_LabelsAndIcons").transform.Find("LabelsText/TextLeft").GetComponent<TMP_Text>();
            _soft = sliderLabel.color;

            var c = P.NewCanvas("Meta Quick Settings Panel", W, H, false, 0.0005f);
            var rt = (RectTransform)c.transform;
            var shadow = P.Stretch(rt, "Shadow", -28f);
            P.Img(shadow, TearableUIArt.Shadow, new Color(0f, 0f, 0f, 0.5f), 0.2f);
            var plate = Part("Backplate/EmptyUIBackplateWithCanvas", "CanvasRoot/UIBackplate", rt, "Background");
            Strip(plate, typeof(Mask), typeof(LayoutGroup));
            Fill(plate);
            var content = P.Stretch(rt, "Content", 0f);

            // header: title on the left, connection and battery on the right
            var header = P.Box(content, "Header", Pad, 28f, Inner, 36f);
            Text(P.Strip(header, "Title", 0f, 0f, 120f, 36f), "Quick settings", 26f, _ink, bold: true);
            var status = P.Anchored(header, "Status", new Vector2(1f, 0.5f), Vector2.zero, new Vector2(120f, 24f));
            IconAt(status, "wifi-on", new Vector2(-78f, 0f), 22f, _ink);
            IconAt(status, "battery-midhigh", new Vector2(-50f, 0f), 22f, _ink);
            Text(P.Anchored(status, "Charge", new Vector2(1f, 0.5f), Vector2.zero, new Vector2(38f, 24f)), "87%", 15f, _ink, TextAlignmentOptions.MidlineRight);

            // system shelf: four toggle tiles
            var tiles = new[] { ("Wi-Fi", "wifi-on", true), ("Bluetooth", "bluetooth", true), ("Cast", "headset-casting", false), ("Mute mic", "microphone-off", false) };
            float tw = (Inner - 12f * 3f) / 4f;
            for (int i = 0; i < tiles.Length; i++)
            {
                var (name, icon, on) = tiles[i];
                var tile = Place(Object.Instantiate(shelfPrefab), content, name, Pad + i * (tw + 12f), 84f, tw, 84f);
                tile.Find("Content/Background/Elements/Icon").GetComponent<Image>().sprite = Icon(icon);
                tile.Find("Content/Background/Elements/Label (1)").GetComponent<TMP_Text>().text = name;
                tile.GetComponent<Toggle>().isOn = on;
            }

            // device section: three switch rows on one Horizon OS section card
            var section = P.Box(content, "Device", Pad, 188f, Inner, 196f);
            var card = Part("Patterns/ContentUIExample1",
                "CanvasRoot/UIBackplate+VerticalLayoutGroup/VerticalColumn/Scroll View/Viewport/Content/Horizontal (1)/Section", section, "Section Background");
            foreach (Transform k in card.Cast<Transform>().ToList()) Object.DestroyImmediate(k.gameObject);
            Strip(card, typeof(LayoutGroup));
            Fill(card);
            SwitchRow(section, 12f, "pass-through", "Passthrough", "See your room around you", true);
            SwitchRow(section, 72f, "hand-tracking", "Hand tracking", "Use your hands, no controllers", true);
            SwitchRow(section, 132f, "guardian", "Boundary", "Warn me near the edge of my space", false);

            SliderRow(content, "Brightness", 404f, "screen-brightness-low", "screen-brightness-on", 0.7f);
            SliderRow(content, "Volume", 480f, "volume-low", "volume-on", 0.45f);

            // system buttons
            var recenter = Place(Object.Instantiate(Load("Button/UnityUIButtonBased/SecondaryButton_IconAndLabel_UnityUIButton")),
                content, "Recenter", Pad, 568f, (Inner - 12f) / 2f, 48f);
            ButtonLook(recenter, "reorient", "Recenter view");
            var done = Place(Object.Instantiate(Load("Button/UnityUIButtonBased/PrimaryButton_IconAndLabel_UnityUIButton")),
                content, "Done", Pad + (Inner + 12f) / 2f, 568f, (Inner - 12f) / 2f, 48f);
            ButtonLook(done, "check", "Done");

            foreach (var t in c.GetComponentsInChildren<TMP_Text>(true)) if (_font != null) t.font = _font;
            return c;
        }

        static void SwitchRow(RectTransform section, float y, string icon, string title, string description, bool on)
        {
            var row = P.Strip(section, title, 16f, y, 16f, 52f);
            IconAt(row, icon, new Vector2(12f, 0f), 26f, _ink, new Vector2(0f, 0.5f));
            Text(P.Strip(row, "Title", 46f, 6f, 72f, 22f), title, 17f, _ink, bold: true);
            Text(P.Strip(row, "Description", 46f, 28f, 72f, 18f), description, 13f, _soft);
            var sw = Object.Instantiate(Load("Button/UnityUIToggleBased/ToggleButton_Switch")).transform as RectTransform;
            sw.name = "Switch";
            sw.SetParent(row, false);
            sw.anchorMin = sw.anchorMax = sw.pivot = new Vector2(1f, 0.5f);
            sw.anchoredPosition = new Vector2(-8f, 0f);
            sw.sizeDelta = new Vector2(48f, 28f);
            sw.GetComponent<Toggle>().isOn = on;
        }

        static void SliderRow(RectTransform content, string title, float y, string low, string high, float value)
        {
            var box = P.Box(content, title, Pad, y, Inner, 64f);
            Text(P.Strip(box, "Label", 0f, 0f, 0f, 22f), title, 16f, _ink, bold: true);
            var s = (RectTransform)Object.Instantiate(Load("Slider/SmallSlider_LabelsAndIcons")).transform;
            s.name = "Slider";
            s.SetParent(box, false);
            s.anchorMin = new Vector2(0f, 1f);
            s.anchorMax = new Vector2(1f, 1f);
            s.pivot = new Vector2(0.5f, 1f);
            s.offsetMin = new Vector2(0f, -64f);
            s.offsetMax = new Vector2(0f, -28f);
            s.Find("LabelsText").gameObject.SetActive(false);
            var icons = s.Find("LabelsIcon");
            icons.gameObject.SetActive(true);
            icons.Find("IconLeft").GetComponent<Image>().sprite = Icon(low);
            icons.Find("IconRight").GetComponent<Image>().sprite = Icon(high);
            s.GetComponentInChildren<Slider>(true).value = value;
        }

        static void ButtonLook(RectTransform button, string icon, string text)
        {
            var elements = button.Find("Content/Background/Elements");
            elements.Find("Icon").GetComponent<Image>().sprite = Icon(icon);
            elements.Find("Text/Label").GetComponent<TMP_Text>().text = text;
        }

        // ---------------------------------------------------------------- helpers
        static GameObject Load(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + path + ".prefab");
            if (go == null) throw new System.Exception("Meta UI Set prefab not found: " + path);
            return go;
        }

        // Copies one object (and its children) out of a UI Set prefab.
        static RectTransform Part(string prefab, string path, Transform parent, string name)
        {
            var src = Load(prefab).transform.Find(path);
            if (src == null) throw new System.Exception($"'{path}' not found in {prefab}");
            var copy = (RectTransform)Object.Instantiate(src.gameObject).transform;
            copy.name = name;
            copy.SetParent(parent, false);
            copy.SetAsFirstSibling();
            return copy;
        }

        static RectTransform Place(GameObject go, Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = (RectTransform)go.transform;
            go.name = name;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            return rt;
        }

        static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }

        static void Strip(Component on, params System.Type[] types)
        {
            foreach (var t in types)
                foreach (var c in on.GetComponents(t)) Object.DestroyImmediate(c);
            foreach (var f in on.GetComponents<ContentSizeFitter>()) Object.DestroyImmediate(f);
        }

        static Sprite Icon(string name) => _icons.TryGetValue(name, out var s) ? s : _icons["unknown-controller"];

        static void IconAt(Transform parent, string icon, Vector2 pos, float size, Color color, Vector2? anchor = null)
        {
            var a = anchor ?? new Vector2(1f, 0.5f);
            var rt = P.Anchored(parent, "Icon " + icon, a, pos, new Vector2(size, size));
            P.Img(rt, Icon(icon), color).preserveAspect = true;
        }

        static TextMeshProUGUI Text(RectTransform rt, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool bold = false)
        {
            var t = P.Txt(rt, text, size, color, align, bold);
            if (_font != null) t.font = _font;
            return t;
        }
    }
}
#endif
