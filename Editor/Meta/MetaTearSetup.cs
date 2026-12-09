#if TEARABLEUI_META
using System.Linq;
using Oculus.Interaction;
using Oculus.Interaction.Editor.QuickActions;
using Oculus.Interaction.HandGrab;
using TearableUI.Meta;
using UnityEditor;
using UnityEngine;

namespace TearableUI.EditorTools.Meta
{
    /// <summary>
    /// Adds Meta Interaction SDK input to tearable panels: hand grab and controller grab on the panel's
    /// edges (routed to <see cref="MetaTearGrab"/> instead of a Grabbable), plus ray and poke on the canvas
    /// so its buttons keep working. Runs automatically when a panel is made tearable.
    /// </summary>
    [InitializeOnLoad]
    public static class MetaTearSetup
    {
        const string AutoKey = "TearableUI.Meta.AutoAddGrab";
        const string AutoMenu = "Tools/Tearable UI VR/Meta/Add Meta Input Automatically";

        static MetaTearSetup()
        {
            TearableUISetup.PanelMadeTearable += p =>
            {
                if (EditorPrefs.GetBool(AutoKey, true)) AddMetaInput(p);
            };
        }

        [MenuItem(AutoMenu, priority = 40)]
        static void ToggleAuto() => EditorPrefs.SetBool(AutoKey, !EditorPrefs.GetBool(AutoKey, true));

        [MenuItem(AutoMenu, true)]
        static bool ToggleAutoValidate()
        {
            Menu.SetChecked(AutoMenu, EditorPrefs.GetBool(AutoKey, true));
            return true;
        }

        [MenuItem("Tools/Tearable UI VR/Meta/Add Meta Input to Selected Panel", priority = 41)]
        static void AddToSelected()
        {
            foreach (var go in Selection.gameObjects)
            {
                var canvas = go.GetComponentInParent<Canvas>(true);
                if (canvas == null) continue;
                var panel = canvas.rootCanvas.GetComponent<TearablePanel>();
                if (panel == null) panel = TearableUISetup.MakeTearable(canvas.rootCanvas); // adds Meta input through the hook
                else AddMetaInput(panel);
            }
        }

        /// <summary>Adds hand/controller grab (edges) and ray/poke (canvas) to a configured tearable panel.</summary>
        public static MetaTearGrab AddMetaInput(TearablePanel panel, bool canvasInteraction = true)
        {
            var go = panel.gameObject;
            if (!panel.IsConfigured) panel.Configure();

            var grab = go.GetComponent<MetaTearGrab>();
            if (grab == null) grab = Undo.AddComponent<MetaTearGrab>(go);
            Undo.RecordObject(grab, "Add Meta Input");
            grab.InjectPanel(panel);

            bool hasGrab = go.GetComponentsInChildren<HandGrabInteractable>(true).Any() ||
                           go.GetComponentsInChildren<GrabInteractable>(true).Any();
            if (!hasGrab) QuickActionsAPI.AddGrabInteraction(go);

            var rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                Undo.RecordObject(rb, "Add Meta Input");
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.None;
            }

            // Grabs go to the tear handler, not to a Grabbable that would move the panel on its own.
            foreach (var hgi in go.GetComponentsInChildren<HandGrabInteractable>(true))
            {
                Undo.RecordObject(hgi, "Add Meta Input");
                hgi.InjectOptionalPointableElement(grab);
                if (rb != null) hgi.InjectRigidbody(rb);
                // both hands hold at once: no grab restart when the second hand grabs, no hand snapping
                hgi.ResetGrabOnGrabsUpdated = false;
                hgi.HandAlignment = HandAlignType.None;
                EditorUtility.SetDirty(hgi);
            }
            foreach (var gi in go.GetComponentsInChildren<GrabInteractable>(true))
            {
                Undo.RecordObject(gi, "Add Meta Input");
                gi.InjectOptionalPointableElement(grab);
                if (rb != null) gi.InjectRigidbody(rb);
                gi.ResetGrabOnGrabsUpdated = false;
                EditorUtility.SetDirty(gi);
            }
            foreach (var g in go.GetComponents<Grabbable>()) Undo.DestroyObjectImmediate(g);
            foreach (var t in go.GetComponents<MonoBehaviour>().Where(m => m is ITransformer).ToList())
                Undo.DestroyObjectImmediate(t);

            if (canvasInteraction && go.GetComponentInChildren<PointableCanvas>(true) == null)
            {
                QuickActionsAPI.AddRayCanvasInteraction(go);
                QuickActionsAPI.AddPokeCanvasInteraction(go);
            }

            EditorUtility.SetDirty(grab);
            return grab;
        }
    }
}
#endif
