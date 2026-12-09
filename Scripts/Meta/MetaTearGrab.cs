#if TEARABLEUI_META
using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using Oculus.Interaction.Input;
using UnityEngine;

namespace TearableUI.Meta
{
    /// <summary>
    /// Connects Meta Interaction SDK grabs (hands or controllers) to a <see cref="TearablePanel"/>.
    /// Put it on the panel instead of a Grabbable and point the panel's HandGrabInteractable /
    /// GrabInteractable at it ("Tools/Tearable UI VR/Make Selected Panel Tearable (Meta)" does this for you).
    /// One grab moves the panel; two grabs pulled against each other tear it.
    /// While a grab is held, its position is read from the hand (wrist plus the pinch offset taken at grab
    /// time) or the controller every frame, not from the SDK's pointer pose. The pointer pose eases toward
    /// the hand and restarts when the other hand grabs, so it would let only one hand drive a tear.
    /// </summary>
    [AddComponentMenu("Tearable UI VR/Meta/Meta Tear Grab")]
    public class MetaTearGrab : PointableElement
    {
        [SerializeField] TearablePanel _panel;
        [Tooltip("Controller vibration while a crack is opening and when it tears (Touch controllers only).")]
        [SerializeField] bool _haptics = true;
        [Range(0f, 1f)] [SerializeField] float _hapticStrength = 0.35f;

        float _lastProgress;
        float _pulseUntil;

        /// <summary>Where a held grab really is: a tracked hand (wrist + offset) or an interactor transform.</summary>
        sealed class Source
        {
            public IHand hand;
            public Transform follow;
            public Pose offset;
            public Pose last;
        }

        readonly Dictionary<int, Source> _sources = new Dictionary<int, Source>();
        readonly List<int> _ids = new List<int>();

        public TearablePanel Panel => _panel;

        protected override void Awake()
        {
            base.Awake();
            if (_panel == null) _panel = GetComponentInParent<TearablePanel>();
            // Two hands hold a panel at once: don't restart one hand's grab when the other grabs, and keep
            // the drawn hand on the real hand instead of snapping it to the panel.
            foreach (var hgi in GetComponentsInChildren<HandGrabInteractable>(true))
            {
                hgi.ResetGrabOnGrabsUpdated = false;
                hgi.HandAlignment = HandAlignType.None;
            }
            foreach (var gi in GetComponentsInChildren<GrabInteractable>(true)) gi.ResetGrabOnGrabsUpdated = false;
        }

        void Update()
        {
            if (_panel == null || _sources.Count == 0) return;
            _ids.Clear();
            _ids.AddRange(_sources.Keys);
            foreach (int id in _ids)
            {
                var src = _sources[id];
                if (TryLivePose(src, out var pose)) src.last = pose;
                _panel.UpdateHold(id, src.last);
            }
        }

        static bool TryLivePose(Source src, out Pose pose)
        {
            if (src.hand != null)
            {
                if (src.hand.GetRootPose(out var wrist))
                {
                    pose = PoseUtils.Multiply(wrist, src.offset);
                    return true;
                }
            }
            else if (src.follow != null)
            {
                pose = PoseUtils.Multiply(src.follow.GetPose(), src.offset);
                return true;
            }
            pose = default;
            return false;
        }

        /// <summary>Works out what to follow for this grab and where on the hand the grab point sits.</summary>
        static Source MakeSource(in PointerEvent evt)
        {
            if (evt.Data is IHandGrabInteractor hgi && hgi.Hand != null && hgi.Hand.GetRootPose(out var wrist))
            {
                // the grab point is where the pinching fingertips are, carried rigidly by the wrist
                var grab = evt.Pose;
                if (hgi.PinchPoint != null && hgi.PinchPoint.gameObject.activeInHierarchy)
                    grab = new Pose(hgi.PinchPoint.position, wrist.rotation);
                var src = new Source { hand = hgi.Hand, offset = PoseUtils.Delta(wrist, grab) };
                src.last = PoseUtils.Multiply(wrist, src.offset);
                return src;
            }
            Transform follow = null;
            if (evt.Data is GrabInteractor gi && gi.Rigidbody != null) follow = gi.Rigidbody.transform;
            else if (evt.Data is Component c) follow = c.transform;
            if (follow == null) return null;
            // controllers: the grab point is the controller itself, so the panel moves 1:1 with it
            var f = new Source { follow = follow, offset = Pose.identity };
            f.last = follow.GetPose();
            return f;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_panel != null)
            {
                _panel.onTearProgress.AddListener(OnProgress);
                _panel.onTorn.AddListener(OnTorn);
                _panel.onTearCancelled.AddListener(StopHaptics);
            }
        }

        protected override void OnDisable()
        {
            if (_panel != null)
            {
                _panel.onTearProgress.RemoveListener(OnProgress);
                _panel.onTorn.RemoveListener(OnTorn);
                _panel.onTearCancelled.RemoveListener(StopHaptics);
            }
            _sources.Clear();
            StopHaptics();
            base.OnDisable();
        }

        protected override void PointableElementUpdated(PointerEvent evt)
        {
            base.PointableElementUpdated(evt);
            if (_panel == null) return;
            switch (evt.Type)
            {
                case PointerEventType.Select:
                {
                    var src = MakeSource(evt);
                    if (src != null) _sources[evt.Identifier] = src;
                    _panel.BeginHold(evt.Identifier, src != null ? src.last : evt.Pose);
                    break;
                }
                case PointerEventType.Move:
                    // followed grabs are updated every frame in Update
                    if (!_sources.ContainsKey(evt.Identifier)) _panel.UpdateHold(evt.Identifier, evt.Pose);
                    break;
                case PointerEventType.Unselect:
                case PointerEventType.Cancel:
                    _sources.Remove(evt.Identifier);
                    _panel.EndHold(evt.Identifier);
                    break;
            }
        }

        void OnProgress(float p)
        {
            if (!_haptics) return;
            float rate = Mathf.Max(0f, p - _lastProgress);
            _lastProgress = p;
            if (Time.time < _pulseUntil) return;
            Vibrate(0.6f, Mathf.Clamp01(0.08f + rate * 12f) * _hapticStrength);
        }

        void OnTorn(TearablePanel a, TearablePanel b)
        {
            _lastProgress = 0f;
            if (!_haptics) return;
            Vibrate(0.9f, _hapticStrength);
            _pulseUntil = Time.time + 0.09f;
            CancelInvoke(nameof(StopHaptics));
            Invoke(nameof(StopHaptics), 0.09f);
        }

        void StopHaptics()
        {
            _lastProgress = 0f;
            Vibrate(0f, 0f);
        }

        static void Vibrate(float frequency, float amplitude)
        {
            var connected = OVRInput.GetConnectedControllers();
            if ((connected & OVRInput.Controller.LTouch) != 0)
                OVRInput.SetControllerVibration(frequency, amplitude, OVRInput.Controller.LTouch);
            if ((connected & OVRInput.Controller.RTouch) != 0)
                OVRInput.SetControllerVibration(frequency, amplitude, OVRInput.Controller.RTouch);
        }

        #region Inject
        public void InjectPanel(TearablePanel panel) => _panel = panel;
        #endregion
    }
}
#endif
