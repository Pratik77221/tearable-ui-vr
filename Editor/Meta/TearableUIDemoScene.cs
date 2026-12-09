#if TEARABLEUI_META
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Meta.XR.BuildingBlocks;
using Meta.XR.BuildingBlocks.Editor;
using Oculus.Interaction.Editor.QuickActions;
using Oculus.Interaction.OVR.Editor.QuickActions;
using TearableUI.Demo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TearableUI.EditorTools.Meta
{
    /// <summary>
    /// Builds the demo scene: Camera Rig and Passthrough building blocks, the Meta interaction rig (hands and
    /// controllers), and three everyday panels made tearable with the same one-step setup any other panel
    /// would use. It goes in the package's Scenes folder when the package can be written to, otherwise in
    /// Assets/Tearable UI VR Demo/.
    /// </summary>
    public static class TearableUIDemoScene
    {
        public static string ScenePath => TearableUISetup.IsWritable
            ? TearableUISetup.Root + "/Scenes/TearableUI_Demo.unity"
            : "Assets/Tearable UI VR Demo/TearableUI_Demo.unity";
        const string CameraRigBlock = "e47682b9-c270-40b1-b16d-90b627a5ce1b";
        const string PassthroughBlock = "f0540b20-dfd6-420e-b20d-c270f88dc77e";
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

        // Within arm's reach for a standing user (floor-level tracking origin).
        const float Radius = 0.46f, Height = 1.18f, Spread = 44f;

        public static string Status = "idle";

        [MenuItem("Tools/Tearable UI VR/Build Demo Scene (Meta Quest)", priority = 60)]
        static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        /// <summary>Creates (or replaces) the demo scene. Does not touch any other scene or project setting.</summary>
        public static async void Build()
        {
            try
            {
                Status = "running";
                TearableUISetup.EnsureDefaultAssets();

                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                var cam = GameObject.Find("Main Camera");
                if (cam) UnityEngine.Object.DestroyImmediate(cam);

                Status = "adding building blocks";
                await AddBlock(CameraRigBlock);
                await AddBlock(PassthroughBlock);

                Status = "adding interaction rig";
                if (!UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Any(t => t.name.Contains("InteractionRig")))
                    OVRQuickActionsAPI.AddOVRInteractionRig();
                FloorLevel();

                Status = "building panels";
                var root = new GameObject("Tearable UI VR Demo").transform;
                var settings = Place(MetaQuickSettingsPanel.Build(), root, -Spread);
                var menu = Place(TearableUIDemoPanels.PauseMenu(), root, 0f);
                var player = Place(TearableUIDemoPanels.Player(), root, Spread);

                var panels = new[] { settings, menu, player }
                    .Select(c => TearableUISetup.MakeTearable(c))
                    .ToArray();
                foreach (var p in panels)
                    if (p.GetComponent<TearableUI.Meta.MetaTearGrab>() == null) MetaTearSetup.AddMetaInput(p);

                var hint = TearableUIDemoPanels.Hint("Grab a panel with both hands and pull one hand down or away to rip it.\nRip the pieces again. Every piece keeps working.", 300f, 30f);
                Place(hint, root, 0f, Height + 0.165f, Radius + 0.04f);
                var (resetCanvas, resetButton) = TearableUIDemoPanels.PillButton("Reset Panels", "New panels", 90f, 24f);
                Place(resetCanvas, root, 0f, Height - 0.16f, Radius - 0.02f, -14f);
                resetButton.gameObject.AddComponent<TearDemoReset>().panels = panels;
                QuickActionsAPI.AddRayCanvasInteraction(resetCanvas.gameObject);
                QuickActionsAPI.AddPokeCanvasInteraction(resetCanvas.gameObject);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.SaveAssets();
                Status = $"done: {ScenePath} with {panels.Length} tearable panels";
                Debug.Log("[Tearable UI VR] " + Status);
            }
            catch (Exception e)
            {
                Status = "error: " + e;
                Debug.LogException(e);
            }
        }

        static Canvas Place(Canvas c, Transform root, float yaw, float y = Height, float radius = Radius, float pitch = 0f)
        {
            float a = yaw * Mathf.Deg2Rad;
            c.transform.SetParent(root, false);
            c.transform.localPosition = new Vector3(Mathf.Sin(a) * radius, y, Mathf.Cos(a) * radius);
            c.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            return c;
        }

        static void FloorLevel()
        {
            var mgr = UnityEngine.Object.FindAnyObjectByType<OVRManager>();
            if (mgr == null) return;
            var so = new SerializedObject(mgr);
            var origin = so.FindProperty("_trackingOriginType");
            if (origin != null) origin.intValue = (int)OVRManager.TrackingOrigin.FloorLevel;
            so.ApplyModifiedProperties();
        }

        static Type UtilsType => typeof(BlockData).Assembly.GetType("Meta.XR.BuildingBlocks.Editor.Utils");

        static async Task AddBlock(string id)
        {
            var data = (BlockData)UtilsType.GetMethod("GetBlockData", Any, null, new[] { typeof(string) }, null).Invoke(null, new object[] { id });
            if (data == null) throw new Exception("Building block not found: " + id);
            var existing = (ICollection)UtilsType.GetMethod("GetBlocks", Any, null, new[] { typeof(string) }, null).Invoke(null, new object[] { id });
            if (data.IsSingleton && existing.Count > 0) return;
            await (Task)typeof(BlockData).GetMethod("AddToProject", Any).Invoke(data, new object[] { null, null });
        }
    }
}
#endif
