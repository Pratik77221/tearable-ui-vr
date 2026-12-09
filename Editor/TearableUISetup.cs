using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TearableUI.EditorTools
{
    /// <summary>Menu items that make any world-space canvas tearable, and the package's default assets.</summary>
    public static class TearableUISetup
    {
        static string _root;

        /// <summary>
        /// The package's folder: Packages/com.tearableui.vr when installed from a Git URL, or wherever the
        /// folder was copied under Assets.
        /// </summary>
        public static string Root => _root ??= FindRoot();

        /// <summary>True when the package can be written to (copied into Assets or embedded in Packages).</summary>
        public static bool IsWritable
        {
            get
            {
                if (Root.StartsWith("Assets/", StringComparison.Ordinal)) return true;
                var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(Root);
                return info != null && (info.source == UnityEditor.PackageManager.PackageSource.Embedded ||
                                        info.source == UnityEditor.PackageManager.PackageSource.Local);
            }
        }

        public static string SettingsPath => Root + "/Resources/TearableUISettings.asset";
        public static string PaperBackGraphPath => Root + "/Shaders/TearableUI_PaperBack.shadergraph";
        public static string PaperBackMaterialPath => Root + "/Materials/TearableUI_PaperBack.mat";

        static string FindRoot()
        {
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TearableUISetup).Assembly);
            if (info != null) return info.assetPath;
            // copied into Assets: this file lives in <root>/Editor/
            foreach (var guid in AssetDatabase.FindAssets("TearableUISetup t:MonoScript"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("/Editor/TearableUISetup.cs", StringComparison.Ordinal))
                    return path.Substring(0, path.Length - "/Editor/TearableUISetup.cs".Length);
            }
            return "Assets/TearableUI";
        }

        /// <summary>
        /// Raised after a panel has been made tearable from the editor. Input integrations hook in here
        /// (the Meta Interaction SDK integration adds its grab interaction this way).
        /// </summary>
        public static event Action<TearablePanel> PanelMadeTearable;

        [MenuItem("Tools/Tearable UI VR/Make Selected Panel Tearable", priority = 0)]
        static void MakeSelectedTearable()
        {
            var canvases = Selection.gameObjects
                .Select(g => g.GetComponentInParent<Canvas>(true))
                .Where(c => c != null)
                .Select(c => c.rootCanvas)
                .Distinct()
                .ToList();
            foreach (var c in canvases) MakeTearable(c);
            if (canvases.Count > 0) Selection.objects = canvases.Select(c => (UnityEngine.Object)c.gameObject).ToArray();
        }

        [MenuItem("Tools/Tearable UI VR/Make Selected Panel Tearable", true)]
        static bool CanMakeSelectedTearable() =>
            Selection.gameObjects.Any(g => g.GetComponentInParent<Canvas>(true) != null);

        /// <summary>Adds and configures a <see cref="TearablePanel"/> on a world-space canvas.</summary>
        public static TearablePanel MakeTearable(Canvas canvas)
        {
            EnsureDefaultAssets();
            var go = canvas.gameObject;
            if (canvas.renderMode != RenderMode.WorldSpace)
                Debug.LogWarning($"[Tearable UI VR] '{go.name}' is not a world-space canvas. Tearable UI VR is made for world-space panels in VR and MR.", go);

            Undo.RegisterFullObjectHierarchyUndo(go, "Make Panel Tearable");
            var panel = go.GetComponent<TearablePanel>();
            if (panel == null) panel = Undo.AddComponent<TearablePanel>(go);
            panel.Configure();
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Tear") && t.parent == go.transform) Undo.RegisterCreatedObjectUndo(t.gameObject, "Make Panel Tearable");

            PanelMadeTearable?.Invoke(panel);
            EditorUtility.SetDirty(panel);
            if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(go.scene);
            return panel;
        }

        [MenuItem("Tools/Tearable UI VR/Create or Repair Default Settings", priority = 20)]
        static void RepairSettings()
        {
            var s = EnsureDefaultAssets();
            Selection.activeObject = s;
            EditorGUIUtility.PingObject(s);
        }

        /// <summary>Creates Resources/TearableUISettings (with shader references, so builds include them) and the paper back material.</summary>
        public static TearSettings EnsureDefaultAssets()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(PaperBackMaterialPath);
            var graph = AssetDatabase.LoadAssetAtPath<Shader>(PaperBackGraphPath);
            if (mat == null && graph != null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PaperBackMaterialPath));
                mat = new Material(graph) { name = "TearableUI_PaperBack", enableInstancing = true };
                AssetDatabase.CreateAsset(mat, PaperBackMaterialPath);
            }

            var s = AssetDatabase.LoadAssetAtPath<TearSettings>(SettingsPath);
            if (s == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                s = ScriptableObject.CreateInstance<TearSettings>();
                AssetDatabase.CreateAsset(s, SettingsPath);
            }
            bool dirty = false;
            if (s.tornMaskShader == null) { s.tornMaskShader = Shader.Find("TearableUI/TornMask"); dirty = true; }
            if (s.tornRimShader == null) { s.tornRimShader = Shader.Find("TearableUI/TornRim"); dirty = true; }
            if (s.paperBackMaterial == null && mat != null) { s.paperBackMaterial = mat; dirty = true; }
            if (dirty)
            {
                EditorUtility.SetDirty(s);
                AssetDatabase.SaveAssets();
            }
            return s;
        }
    }
}
