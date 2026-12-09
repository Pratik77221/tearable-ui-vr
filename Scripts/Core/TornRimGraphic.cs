using System;
using UnityEngine;

namespace TearableUI
{
    /// <summary>Draws the visible torn edge (fibres, exposed paper strip, contact shadow, crack tip glow).</summary>
    [AddComponentMenu("")]
    public class TornRimGraphic : TornShapeGraphic
    {
        static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
        static readonly int RimId = Shader.PropertyToID("_TearRim");

        [NonSerialized] Color _rimColor = new Color(0.97f, 0.95f, 0.9f, 0.95f);
        [NonSerialized] Color _shadowColor = new Color(0, 0, 0, 0.22f);
        [NonSerialized] Vector4 _rim = new Vector4(2.4f, 1.6f, 6f, 1.6f);

        protected override Shader ShapeShader => TearSettings.Default.RimShader;

        public void SetLook(Color rimColor, Color shadowColor, Vector4 rim)
        {
            _rimColor = rimColor;
            _shadowColor = shadowColor;
            _rim = rim;
            SetMaterialDirty();
        }

        protected override void Apply(Material m)
        {
            base.Apply(m);
            m.SetColor(RimColorId, _rimColor);
            m.SetColor(ShadowColorId, _shadowColor);
            m.SetVector(RimId, _rim);
        }
    }
}
