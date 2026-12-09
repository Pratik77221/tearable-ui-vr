using UnityEditor;
using UnityEngine;

namespace TearableUI.EditorTools
{
    [CustomEditor(typeof(TearablePanel))]
    [CanEditMultipleObjects]
    public class TearablePanelEditor : UnityEditor.Editor
    {
        static readonly string[] Main = { "contentRoot", "layoutMode", "settings", "tearable" };
        static readonly string[] Flow = { "flowPadding", "flowSpacing" };
        static readonly string[] Events = { "onTearStarted", "onTearProgress", "onTearCancelled", "onTorn" };
        bool _events;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var panel = (TearablePanel)target;

            if (!panel.IsConfigured)
            {
                EditorGUILayout.HelpBox("Not set up yet. Set Up moves the panel's content under a torn-shape mask and adds the torn edge, grab zones and paper back. It also runs automatically when play starts.", MessageType.Info);
                if (GUILayout.Button("Set Up Panel", GUILayout.Height(26)))
                    foreach (var t in targets) TearableUISetup.MakeTearable(((TearablePanel)t).GetComponent<Canvas>());
            }
            else
            {
                var size = panel.RectTransform.rect.size / panel.UnitsPerMeter;
                EditorGUILayout.HelpBox(
                    $"{(panel.Generation == 0 ? "Untorn panel" : $"Piece (torn {panel.Generation}x)")}  ·  {size.x:0.000} × {size.y:0.000} m  ·  layout: {panel.EffectiveMode}",
                    MessageType.None);
            }

            foreach (var p in Main) EditorGUILayout.PropertyField(serializedObject.FindProperty(p));
            if (panel.EffectiveMode == TearLayoutMode.Flow)
                foreach (var p in Flow) EditorGUILayout.PropertyField(serializedObject.FindProperty(p));

            _events = EditorGUILayout.Foldout(_events, "Events", true);
            if (_events)
                foreach (var p in Events) EditorGUILayout.PropertyField(serializedObject.FindProperty(p));
            serializedObject.ApplyModifiedProperties();

            if (!panel.IsConfigured) return;
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Refresh Shape")) foreach (var t in targets) ((TearablePanel)t).Refresh();
                using (new EditorGUI.DisabledScope(!Application.isPlaying))
                    if (GUILayout.Button("Reflow")) foreach (var t in targets) ((TearablePanel)t).Reflow(true);
            }

            if (!Application.isPlaying) return;
            EditorGUILayout.LabelField("Test a tear", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!panel.CanTear(TearAxis.Vertical, 0.5f)))
                    if (GUILayout.Button("Tear Down the Middle")) panel.Tear(TearAxis.Vertical, 0.5f);
                using (new EditorGUI.DisabledScope(!panel.CanTear(TearAxis.Horizontal, 0.5f)))
                    if (GUILayout.Button("Tear Across")) panel.Tear(TearAxis.Horizontal, 0.5f, 0.45f, false);
            }
        }
    }
}
