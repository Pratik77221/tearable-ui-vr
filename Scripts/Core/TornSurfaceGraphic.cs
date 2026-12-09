using UnityEngine;

namespace TearableUI
{
    /// <summary>Stencil mask in the torn shape; sits under a uGUI Mask that clips the panel's content.</summary>
    [AddComponentMenu("")]
    public class TornSurfaceGraphic : TornShapeGraphic
    {
        protected override Shader ShapeShader => TearSettings.Default.MaskShader;
    }
}
