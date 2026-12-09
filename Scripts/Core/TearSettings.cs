using UnityEngine;

namespace TearableUI
{
    /// <summary>
    /// Tuning for tearing: gesture thresholds, the look of torn edges, reflow timing and sound.
    /// Distances are in metres. A project-wide default lives at Resources/TearableUISettings; any
    /// <see cref="TearablePanel"/> can point at its own asset instead.
    /// </summary>
    [CreateAssetMenu(menuName = "Tearable UI VR/Tear Settings", fileName = "TearableUISettings")]
    public class TearSettings : ScriptableObject
    {
        [Header("Gesture")]
        [Tooltip("How far the two hands must move against each other before a crack appears (m).")]
        public float startShear = 0.012f;
        [Tooltip("How far the two hands must move against each other to finish the tear (m).")]
        public float fullShear = 0.065f;
        [Tooltip("How quickly the tear follows the hands (per second). Lower is smoother but laggier; 0 turns smoothing off.")]
        [Range(0f, 60f)] public float gestureSmoothing = 22f;
        [Tooltip("The hands must be at least this far apart to tear (m). Small, so both hands can pinch one edge side by side like real paper.")]
        public float minHandGap = 0.025f;
        [Tooltip("How strongly a paper-style twist counts: one hand pulls toward you, the other pushes away. 0 turns it off.")]
        public float twistGain = 1.4f;
        [Tooltip("How strongly turning the hands steers a tear. The tear runs at right angles to the line between the hands; 0 keeps every tear straight.")]
        public float steering = 0.6f;
        [Tooltip("Steepest angle a steered tear can turn to (degrees).")]
        [Range(0f, 60f)] public float maxSteerAngle = 35f;
        [Tooltip("Furthest a steered tear can wander from where it started (m).")]
        public float maxCurve = 0.035f;
        [Tooltip("A tear that would leave a piece narrower than this is refused (m).")]
        public float minPieceSize = 0.06f;
        [Tooltip("A hand tear that would run through a button or card moves to the nearest gap between blocks when one is this close (m). 0 tears exactly between the hands.")]
        public float snapToGap = 0f;
        [Tooltip("Width of the grab band along each edge of a panel (m).")]
        public float grabBand = 0.05f;
        [Tooltip("Depth of the grab band in front of and behind the panel (m).")]
        public float grabDepth = 0.05f;

        [Header("Torn edge look")]
        [Tooltip("Slow drift of a torn line off its course, like hand-torn paper (m). 0 gives a cleaner cut.")]
        public float wanderAmplitude = 0.008f;
        [Tooltip("How rough a torn edge is around its course (m).")]
        public float jagAmplitude = 0.0048f;
        [Tooltip("Typical length of one wiggle along a torn edge (m).")]
        public float jagWavelength = 0.028f;
        [Tooltip("Fine fibre roughness on top of the wiggle (m).")]
        public float fibreAmplitude = 0.0008f;
        public float fibreWavelength = 0.0014f;
        [Tooltip("Width of the exposed paper strip inside a torn edge (m).")]
        public float rimWidth = 0.0028f;
        [Tooltip("Length of stray fibres sticking out of a torn edge (m).")]
        public float hairLength = 0.0022f;
        public float hairWavelength = 0.0007f;
        [Tooltip("Soft contact shadow outside a torn edge (m).")]
        public float shadowWidth = 0.005f;
        [Tooltip("Half width of the crack at the edge where it started, at full tear (m).")]
        public float crackOpening = 0.007f;
        [Tooltip("Space kept around untorn edges so a panel's own drop shadow is not clipped (m).")]
        public float edgeMargin = 0.03f;
        [Tooltip("Backgrounds reach this far past a torn edge, so their rounded corners never show along a tear (m).")]
        public float tornOverscan = 0.05f;
        public Color edgeColor = new Color(0.97f, 0.95f, 0.9f, 0.95f);
        public Color shadowColor = new Color(0f, 0f, 0f, 0.22f);

        [Header("Paper back")]
        [Tooltip("Show a paper back on the rear of every panel (only visible from behind).")]
        public bool paperBack = true;
        public Material paperBackMaterial;
        public Color paperBackColor = new Color(0.93f, 0.91f, 0.86f, 1f);

        [Header("After a tear")]
        [Tooltip("How far the two pieces drift apart when the tear completes (m).")]
        public float separation = 0.018f;
        [Tooltip("Seconds for blocks to slide into their new places.")]
        public float reflowDuration = 0.5f;
        [Tooltip("Delay between one block starting to move and the next (s).")]
        public float reflowStagger = 0.035f;
        [Tooltip("Let a piece grow taller when its content needs more room after reflowing.")]
        public bool growToFitContent = true;

        [Header("Sound")]
        public bool sound = true;
        [Range(0f, 1f)] public float volume = 0.3f;

        [Header("Shaders")]
        public Shader tornMaskShader;
        public Shader tornRimShader;

        static TearSettings _default;

        /// <summary>The project default (Resources/TearableUISettings), or built-in values when there is none.</summary>
        public static TearSettings Default
        {
            get
            {
                if (_default != null) return _default;
                _default = Resources.Load<TearSettings>("TearableUISettings");
                if (_default == null)
                {
                    _default = CreateInstance<TearSettings>();
                    _default.name = "TearableUISettings (built-in)";
                    _default.hideFlags = HideFlags.DontSave;
                }
                return _default;
            }
        }

        public Shader MaskShader => tornMaskShader != null ? tornMaskShader : Shader.Find("TearableUI/TornMask");
        public Shader RimShader => tornRimShader != null ? tornRimShader : Shader.Find("TearableUI/TornRim");
    }
}
