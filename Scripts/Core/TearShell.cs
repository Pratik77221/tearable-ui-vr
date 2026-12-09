using UnityEngine;
using UnityEngine.Events;

namespace TearableUI
{
    /// <summary>
    /// Marks a child of the content root as part of the paper itself (a background, frame or watermark):
    /// it is copied onto every torn piece instead of being handed to one of them.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Tearable UI VR/Tear Shell")]
    public class TearShell : MonoBehaviour
    {
        [SerializeField, HideInInspector] internal Vector2 baseOffsetMin, baseOffsetMax;
        [SerializeField, HideInInspector] internal bool hasBase;
    }
}
