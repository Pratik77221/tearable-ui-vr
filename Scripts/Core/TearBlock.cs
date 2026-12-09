using UnityEngine;
using UnityEngine.Events;

namespace TearableUI
{
    /// <summary>
    /// Optional settings for one block of a tearable panel (a direct child of its content root).
    /// Blocks without this component get one automatically the first time the panel is set up.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Tearable UI VR/Tear Block")]
    public class TearBlock : MonoBehaviour
    {
        [Tooltip("Placement order when a piece rearranges its content. 0 keeps the original reading order.")]
        public int order;
        [Tooltip("Let this block widen to fill its row after a tear.")]
        public bool stretch = true;
        [Tooltip("Below this width (m) the block switches to its compact form. 0 = never.")]
        public float compactBelow;
        [Tooltip("Hidden while the block is compact.")]
        public GameObject[] hideWhenCompact = new GameObject[0];
        [Tooltip("Shown only while the block is compact.")]
        public GameObject[] showWhenCompact = new GameObject[0];
        public UnityEvent<bool> onCompactChanged = new UnityEvent<bool>();

        [SerializeField, HideInInspector] internal Vector2 designSize;
        [SerializeField, HideInInspector] internal Vector2 designTopLeft;
        [SerializeField, HideInInspector] internal bool hasDesign;
        [SerializeField, HideInInspector] internal bool fullBleed;

        bool _compact;
        bool _compactKnown;

        public bool IsCompact => _compact;
        /// <summary>Size of the block on the untorn panel, in canvas units.</summary>
        public Vector2 DesignSize => designSize;

        internal void SetCompact(bool compact)
        {
            if (_compactKnown && compact == _compact) return;
            _compact = compact;
            _compactKnown = true;
            foreach (var go in hideWhenCompact) if (go) go.SetActive(!compact);
            foreach (var go in showWhenCompact) if (go) go.SetActive(compact);
            onCompactChanged.Invoke(compact);
        }
    }
}
