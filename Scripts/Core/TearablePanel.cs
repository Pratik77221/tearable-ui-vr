using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TearableUI
{
    /// <summary>Direction of the tear line. Vertical splits a panel into left and right pieces.</summary>
    public enum TearAxis { Vertical = 0, Horizontal = 1 }

    /// <summary>How a piece rearranges its content after a tear.</summary>
    public enum TearLayoutMode
    {
        [Tooltip("Keep Layout Group when the content root has one, otherwise Flow.")]
        Auto,
        [Tooltip("Blocks slide into rows that fit the new piece.")]
        Flow,
        [Tooltip("The content root's own Layout Group arranges the blocks.")]
        KeepLayoutGroup,
        [Tooltip("Nothing moves: each piece keeps a copy of everything and shows only what is on it.")]
        Crop
    }

    [Serializable] public class TearProgressEvent : UnityEvent<float> { }
    [Serializable] public class TearEvent : UnityEvent<TearablePanel, TearablePanel> { }

    /// <summary>
    /// Makes a world-space uGUI canvas tearable. Hold two edges of the panel and pull them against each
    /// other: a crack opens along the line between your hands and, when it reaches the far side, the
    /// panel splits into two pieces. Each piece rearranges the blocks it was handed so they fit.
    ///
    /// Input is fed through <see cref="BeginHold"/>, <see cref="UpdateHold"/> and <see cref="EndHold"/>
    /// (see the Meta Interaction SDK adapter), or call <see cref="Tear"/> from code.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    [AddComponentMenu("Tearable UI VR/Tearable Panel")]
    public class TearablePanel : MonoBehaviour
    {
        [Tooltip("Children of this object are the blocks that get handed to the pieces. Found automatically when empty.")]
        public RectTransform contentRoot;
        public TearLayoutMode layoutMode = TearLayoutMode.Auto;
        [Tooltip("Optional. Uses Resources/TearableUISettings (or built-in values) when empty.")]
        public TearSettings settings;
        [Tooltip("Turn off to stop this panel (and the pieces made from it) from tearing.")]
        public bool tearable = true;

        [Tooltip("Space around blocks when a piece rearranges them (canvas units).")]
        public float flowPadding = 16f;
        [Tooltip("Space between blocks when a piece rearranges them (canvas units).")]
        public float flowSpacing = 12f;

        public UnityEvent onTearStarted = new UnityEvent();
        public TearProgressEvent onTearProgress = new TearProgressEvent();
        public UnityEvent onTearCancelled = new UnityEvent();
        [Tooltip("Called on the original panel with (piece kept by this panel, new piece).")]
        public TearEvent onTorn = new TearEvent();

        [SerializeField, HideInInspector] TornSurfaceGraphic surface;
        [SerializeField, HideInInspector] TornRimGraphic rim;
        [SerializeField, HideInInspector] Transform grabZones;
        [SerializeField, HideInInspector] MeshRenderer paperBack;
        [SerializeField, HideInInspector] TearAudio audioPlayer;
        [SerializeField, HideInInspector] TornEdges edges;
        [SerializeField, HideInInspector] int generation;
        [SerializeField, HideInInspector] bool configured;

        /// <summary>Every enabled tearable panel and piece.</summary>
        public static readonly List<TearablePanel> All = new List<TearablePanel>();
        /// <summary>Raised for every tear: (piece that kept the original object, new piece).</summary>
        public static event Action<TearablePanel, TearablePanel> AnyTorn;
        /// <summary>Raised when a piece changes size (after a tear or when it grows to fit its content).</summary>
        public event Action<TearablePanel> Resized;

        public TearSettings Settings => settings != null ? settings : TearSettings.Default;
        public RectTransform RectTransform => (RectTransform)transform;
        public Canvas Canvas => GetComponent<Canvas>();
        public bool IsConfigured => configured;
        /// <summary>0 for an untorn panel, +1 for each tear that led to this piece.</summary>
        public int Generation => generation;
        public TornEdges Edges => edges;
        /// <summary>Progress of the crack that is opening right now (0 when none).</summary>
        public float TearProgress => _progress;
        public int HoldCount => _holds.Count;
        public float UnitsPerMeter
        {
            get
            {
                float s = Mathf.Abs(transform.lossyScale.x);
                return s > 1e-6f ? 1f / s : 1000f;
            }
        }

        // ------------------------------------------------------------------ runtime state
        class Hold
        {
            public int id;
            public Pose pose;
            public Vector3 offsetPos;
            public Quaternion offsetRot;
        }

        struct Tween
        {
            public RectTransform rt;
            public Vector2 fromPos, toPos, fromSize, toSize;
            public float start, duration;
        }

        struct Frozen
        {
            public RectTransform rt;
            public Vector3 position;
            public Quaternion rotation;
            public Vector2 size;
        }

        readonly List<Hold> _holds = new List<Hold>();
        readonly Dictionary<int, TearablePanel> _forwarded = new Dictionary<int, TearablePanel>();
        readonly List<Tween> _tweens = new List<Tween>();

        // two-hand gesture
        bool _twoHand, _gestureValid, _gestureStarted;
        Vector2 _a0, _b0;
        Vector3 _p0, _m0, _d0w;
        Quaternion _r0;
        TearAxis _axis;
        float _pos, _side, _seed, _progress, _lastProgress;
        float _effort;            // smoothed hand movement against each other (m), filters tracking jitter
        Vector4 _course;          // course of the crack opening now (see TearCourse)
        int _courseFrozen;        // how many of its control points the crack has already passed
        float _tanSum, _line0;    // steering: summed tangent in the current third, start angle of the hand line
        int _tanN;
        Vector3 _drift, _driftLeft;
        bool _programmatic;
        Vector2 _lastSize;
        [NonSerialized] Mesh _backMesh;
        MaterialPropertyBlock _mpb;

        // ------------------------------------------------------------------ lifecycle
        void Awake()
        {
            if (Application.isPlaying && !configured) Configure();
        }

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
            if (configured) Refresh();
        }

        void OnDisable()
        {
            All.Remove(this);
        }

        void OnDestroy()
        {
            if (_backMesh != null)
            {
                if (Application.isPlaying) Destroy(_backMesh);
                else DestroyImmediate(_backMesh);
            }
        }

        /// <summary>Re-applies the torn shape, grab zones and paper back (after editing the panel's size).</summary>
        public void Refresh()
        {
            _lastSize = RectTransform.rect.size;
            ApplyOverscan();
            ApplyShape();
            UpdateGrabZones();
            UpdatePaperBack();
        }

        // Stretched backgrounds reach past torn edges so their rounded corners are cut off by the tear.
        void ApplyOverscan()
        {
            if (surface == null) return;
            float o = Settings.tornOverscan * UnitsPerMeter;
            var grow = new Vector4(edges.torn.x > 0.5f ? o : 0f, edges.torn.y > 0.5f ? o : 0f,
                edges.torn.z > 0.5f ? o : 0f, edges.torn.w > 0.5f ? o : 0f);
            foreach (var shell in surface.GetComponentsInChildren<TearShell>(true))
            {
                var rt = shell.transform as RectTransform;
                if (rt == null || rt.anchorMin != Vector2.zero || rt.anchorMax != Vector2.one) continue;
                if (!shell.hasBase)
                {
                    shell.baseOffsetMin = rt.offsetMin;
                    shell.baseOffsetMax = rt.offsetMax;
                    shell.hasBase = true;
                }
                var min = shell.baseOffsetMin - new Vector2(grow.x, grow.z);
                var max = shell.baseOffsetMax + new Vector2(grow.y, grow.w);
                if (rt.offsetMin != min) rt.offsetMin = min;
                if (rt.offsetMax != max) rt.offsetMax = max;
            }
        }

        void LateUpdate()
        {
            if (!configured) return;
            if (RectTransform.rect.size != _lastSize) Refresh();
            if (!Application.isPlaying) return;

            float dt = Time.deltaTime;
            if (_holds.Count == 1) FollowOneHand();
            else if (_holds.Count >= 2) TwoHandGesture();
            if (!_twoHand && !_programmatic && _progress > 0f)
            {
                // a crack that was let go of closes again
                _progress = Mathf.MoveTowards(_progress, 0f, dt * 3f);
                ApplyShape();
            }

            if (audioPlayer != null && dt > 0f) audioPlayer.Tearing(Mathf.Max(0f, _progress - _lastProgress) / dt);
            _lastProgress = _progress;

            UpdateDrift(dt);
            UpdateTweens();
        }

        // ------------------------------------------------------------------ input
        /// <summary>A hand or controller (id) grabbed the panel at a pose.</summary>
        public void BeginHold(int id, Pose pose)
        {
            if (_forwarded.TryGetValue(id, out var to) && to != null) { to.BeginHold(id, pose); return; }
            _forwarded.Remove(id);
            if (FindHold(id) != null) { UpdateHold(id, pose); return; }
            if (_holds.Count >= 2) return;
            var hold = new Hold { id = id, pose = pose };
            _holds.Add(hold);
            if (_holds.Count == 1) SetFollowOffset(hold);
            else StartTwoHand();
        }

        public void UpdateHold(int id, Pose pose)
        {
            if (_forwarded.TryGetValue(id, out var to))
            {
                if (to != null) to.UpdateHold(id, pose);
                return;
            }
            var h = FindHold(id);
            if (h != null) h.pose = pose;
        }

        Hold FindHold(int id)
        {
            for (int i = 0; i < _holds.Count; i++)
                if (_holds[i].id == id) return _holds[i];
            return null;
        }

        public void EndHold(int id)
        {
            if (_forwarded.TryGetValue(id, out var to))
            {
                _forwarded.Remove(id);
                if (to != null) to.EndHold(id);
                return;
            }
            int i = _holds.FindIndex(x => x.id == id);
            if (i < 0) return;
            _holds.RemoveAt(i);
            if (_twoHand)
            {
                _twoHand = false;
                if (_gestureStarted) onTearCancelled.Invoke();
                _gestureStarted = false;
            }
            if (_holds.Count == 1) SetFollowOffset(_holds[0]);
        }

        /// <summary>Releases every hold (for example when the app loses input focus).</summary>
        public void ReleaseAll()
        {
            foreach (var id in _holds.Select(h => h.id).Concat(_forwarded.Keys).ToList()) EndHold(id);
        }

        void SetFollowOffset(Hold h)
        {
            var inv = Quaternion.Inverse(h.pose.rotation);
            h.offsetRot = inv * transform.rotation;
            h.offsetPos = inv * (transform.position - _drift - h.pose.position);
        }

        void FollowOneHand()
        {
            var h = _holds[0];
            transform.SetPositionAndRotation(h.pose.position + h.pose.rotation * h.offsetPos + _drift,
                h.pose.rotation * h.offsetRot);
        }

        void StartTwoHand()
        {
            var a = _holds[0];
            var b = _holds[1];
            _twoHand = true;
            _gestureStarted = false;
            _p0 = transform.position - _drift;
            _r0 = transform.rotation;
            _m0 = (a.pose.position + b.pose.position) * 0.5f;
            _d0w = b.pose.position - a.pose.position;
            _a0 = WorldToPaper(a.pose.position);
            _b0 = WorldToPaper(b.pose.position);

            var size = RectTransform.rect.size;
            var d = _b0 - _a0;
            float upm = UnitsPerMeter;
            var s = Settings;
            _axis = Mathf.Abs(d.x) >= Mathf.Abs(d.y) ? TearAxis.Vertical : TearAxis.Horizontal;
            var mid = (_a0 + _b0) * 0.5f;
            int ax = (int)_axis == 0 ? 0 : 1;
            float len = size[ax];
            float minPiece = s.minPieceSize * upm;
            _pos = SnapToGap(_axis, Mathf.Clamp(mid[ax], minPiece, len - minPiece), s.snapToGap * upm, minPiece);
            _side = _axis == TearAxis.Vertical ? (mid.y > size.y * 0.5f ? 1f : 0f) : (mid.x > size.x * 0.5f ? 1f : 0f);
            _seed = UnityEngine.Random.Range(1f, 997f);
            _gestureValid = tearable && len >= 2f * minPiece && d.magnitude / upm >= s.minHandGap;
            _progress = 0f;
            _effort = 0f;
            _course = Vector4.zero;
            _courseFrozen = 0;
            _tanSum = 0f;
            _tanN = 0;
            _line0 = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Steers the opening crack. It runs at right angles to the line between the hands, so turning
        /// the hands (or pulling one round the other) bends it. The parts it has already torn stay put:
        /// the course is fixed a third at a time as the crack passes each control point.
        /// </summary>
        void Steer(Vector2 pa, Vector2 pb, float progress)
        {
            var s = Settings;
            if (s.steering <= 0f) return;
            float upm = UnitsPerMeter;
            int ax = _axis == TearAxis.Vertical ? 0 : 1;
            float len = RectTransform.rect.size[ax];
            float ang = Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg;
            float phi = Mathf.Clamp(Mathf.DeltaAngle(_line0, ang) * s.steering, -s.maxSteerAngle, s.maxSteerAngle);
            float tan = Mathf.Tan(phi * Mathf.Deg2Rad);
            // which way a turn moves the line across, for the four places a tear can start
            float dir = _axis == TearAxis.Vertical ? (_side > 0.5f ? 1f : -1f) : (_side > 0.5f ? -1f : 1f);
            float minPiece = s.minPieceSize * upm;
            float limit = s.maxCurve * upm;
            float lo = Mathf.Max(-limit, minPiece * 0.5f - _pos), hi = Mathf.Min(limit, len - minPiece * 0.5f - _pos);
            float step = len / 3f;

            _tanSum += tan;
            _tanN++;
            float avg = _tanSum / _tanN;
            while (_courseFrozen < 3 && progress >= (_courseFrozen + 1) / 3f)
            {
                _course[_courseFrozen + 1] = Mathf.Clamp(_course[_courseFrozen] + dir * avg * step, lo, hi);
                _courseFrozen++;
                _tanSum = tan;
                _tanN = 1;
                avg = tan;
            }
            for (int j = _courseFrozen + 1; j <= 3; j++)
                _course[j] = Mathf.Clamp(_course[_courseFrozen] + dir * avg * step * (j - _courseFrozen), lo, hi);
        }

        /// <summary>
        /// Moves a tear line that would cut through a block to the middle of the nearest gap between
        /// blocks, when that gap is within <paramref name="radius"/> and leaves both pieces big enough.
        /// </summary>
        float SnapToGap(TearAxis axis, float pos, float radius, float minPiece)
        {
            if (radius <= 0f || contentRoot == null) return pos;
            int ax = (int)axis;
            float len = RectTransform.rect.size[ax];
            var spans = new List<Vector2>();
            var corners = new Vector3[4];
            foreach (Transform t in contentRoot)
            {
                if (!t.gameObject.activeInHierarchy || t.GetComponent<TearBlock>() == null) continue;
                ((RectTransform)t).GetWorldCorners(corners);
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (var c in corners) { float v = WorldToPaper(c)[ax]; lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); }
                spans.Add(new Vector2(lo, hi));
            }
            if (spans.Count < 2) return pos;
            spans.Sort((a, b) => a.x.CompareTo(b.x));
            // merge overlapping spans; the space between merged spans is a gap the tear can run along
            var merged = new List<Vector2> { spans[0] };
            for (int i = 1; i < spans.Count; i++)
            {
                var last = merged[merged.Count - 1];
                if (spans[i].x <= last.y) merged[merged.Count - 1] = new Vector2(last.x, Mathf.Max(last.y, spans[i].y));
                else merged.Add(spans[i]);
            }
            bool inside = merged.Any(m => pos > m.x && pos < m.y);
            if (!inside) return pos;
            float best = pos, bestDist = radius;
            for (int i = 0; i + 1 < merged.Count; i++)
            {
                float g = (merged[i].y + merged[i + 1].x) * 0.5f;
                if (g < minPiece || g > len - minPiece) continue;
                float dist = Mathf.Abs(g - pos);
                if (dist <= bestDist) { bestDist = dist; best = g; }
            }
            return best;
        }

        void TwoHandGesture()
        {
            var a = _holds[0];
            var b = _holds[1];
            var m = (a.pose.position + b.pose.position) * 0.5f;
            transform.SetPositionAndRotation(_p0 + (m - _m0) + _drift, _r0);
            if (!_gestureValid) return;

            float upm = UnitsPerMeter;
            var s = Settings;
            var r = (WorldToPaper(b.pose.position) - WorldToPaper(a.pose.position)) - (_b0 - _a0);
            var d0 = _b0 - _a0;
            float sep, perp;
            if (_axis == TearAxis.Vertical) { sep = r.x * Mathf.Sign(d0.x); perp = r.y; }
            else { sep = r.y * Mathf.Sign(d0.y); perp = r.x; }
            sep /= upm;
            perp /= upm;
            // Paper-style twist: one hand pulls toward you while the other pushes away (out of the panel's
            // plane). Measured in world metres along the panel normal, which stays fixed during the gesture.
            float twist = Vector3.Dot((b.pose.position - a.pose.position) - _d0w, _r0 * Vector3.forward) * s.twistGain;
            // Either hand, or both, can move: only the hands' movement against each other counts.
            float e = Mathf.Sqrt(perp * perp + Mathf.Max(0f, sep) * Mathf.Max(0f, sep) + twist * twist);
            // Light smoothing: hand tracking jitters by a few millimetres, which would flicker the crack.
            float dt = Time.deltaTime;
            _effort = dt > 0f ? Mathf.Lerp(_effort, e, 1f - Mathf.Exp(-dt * s.gestureSmoothing)) : e;
            if (s.gestureSmoothing <= 0f) _effort = e;
            float raw = (_effort - s.startShear) / Mathf.Max(0.001f, s.fullShear - s.startShear);
            // An opened crack closes only slowly, so a small wobble back does not undo it.
            float p = Mathf.Max(Mathf.Clamp01(raw), _progress - dt * 1.5f);
            if (p > 0f && !_gestureStarted)
            {
                _gestureStarted = true;
                onTearStarted.Invoke();
            }
            var before = _course;
            if (p > 0f) Steer(WorldToPaper(a.pose.position), WorldToPaper(b.pose.position), p);
            if (!Mathf.Approximately(p, _progress))
            {
                _progress = p;
                onTearProgress.Invoke(p);
                ApplyShape();
            }
            else if (_course != before) ApplyShape();
            // The smoothed value only approaches the hands, so tear once the hands are there and it has nearly caught up.
            float rawNow = (e - s.startShear) / Mathf.Max(0.001f, s.fullShear - s.startShear);
            if (rawNow >= 1f && raw >= 0.85f) CommitGesture();
        }

        void CommitGesture()
        {
            var a = _holds[0];
            var b = _holds[1];
            int ax = _axis == TearAxis.Vertical ? 0 : 1;
            bool aMin = WorldToPaper(a.pose.position)[ax] <= WorldToPaper(b.pose.position)[ax];
            var keep = aMin ? a : b;
            var give = aMin ? b : a;
            _twoHand = false;
            _gestureStarted = false;

            var piece = Split(_axis, _pos, _seed, _course, _side);
            _course = Vector4.zero;
            if (piece == null) return;

            _holds.Clear();
            _holds.Add(keep);
            SetFollowOffset(keep);
            _forwarded[give.id] = piece;
            piece.AdoptHold(give);
        }

        void AdoptHold(Hold h)
        {
            var copy = new Hold { id = h.id, pose = h.pose };
            _holds.Clear();
            _holds.Add(copy);
            SetFollowOffset(copy);
        }

        // ------------------------------------------------------------------ public tearing API
        /// <summary>True when a tear along this axis at this position (0..1 across the panel) is allowed.</summary>
        public bool CanTear(TearAxis axis, float normalized)
        {
            if (!tearable || !configured) return false;
            float len = RectTransform.rect.size[(int)axis];
            float minPiece = Settings.minPieceSize * UnitsPerMeter;
            float pos = normalized * len;
            return pos >= minPiece - 0.01f && len - pos >= minPiece - 0.01f;
        }

        /// <summary>Opens a crack over <paramref name="duration"/> seconds, then splits the panel.</summary>
        /// <param name="fromEnd">Start the crack at the top (vertical tear) or right (horizontal tear).</param>
        public void Tear(TearAxis axis, float normalized = 0.5f, float duration = 0.45f, bool fromEnd = true)
        {
            if (!CanTear(axis, normalized) || _programmatic) return;
            StartCoroutine(TearRoutine(axis, normalized, duration, fromEnd));
        }

        /// <summary>Splits the panel immediately. Returns the new piece, or null when the tear is not allowed.</summary>
        public TearablePanel TearNow(TearAxis axis, float normalized = 0.5f)
        {
            if (!CanTear(axis, normalized)) return null;
            float len = RectTransform.rect.size[(int)axis];
            return Split(axis, normalized * len, UnityEngine.Random.Range(1f, 997f));
        }

        IEnumerator TearRoutine(TearAxis axis, float normalized, float duration, bool fromEnd)
        {
            _programmatic = true;
            _axis = axis;
            _pos = normalized * RectTransform.rect.size[(int)axis];
            _side = fromEnd ? 1f : 0f;
            _seed = UnityEngine.Random.Range(1f, 997f);
            _course = Vector4.zero;
            onTearStarted.Invoke();
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                _progress = Mathf.SmoothStep(0f, 1f, t / duration);
                onTearProgress.Invoke(_progress);
                ApplyShape();
                yield return null;
            }
            _programmatic = false;
            Split(axis, _pos, _seed);
        }

        // ------------------------------------------------------------------ split
        TearablePanel Split(TearAxis axis, float pos, float seed) => Split(axis, pos, seed, Vector4.zero, 0f);

        /// <param name="course">Course the hands steered the tear along (see <see cref="TearCourse"/>).</param>
        /// <param name="side">1 when the tear started at the top (vertical) or right (horizontal).</param>
        TearablePanel Split(TearAxis axis, float pos, float seed, Vector4 course, float side)
        {
            var s = Settings;
            var mode = EffectiveMode;
            int ax = (int)axis;
            var size = RectTransform.rect.size;
            // Centre the pieces' shared boundary on the curved line, so neither piece is cut deep into.
            bool curved = course != Vector4.zero;
            float courseLen = curved ? (side > 0.5f ? -size[ax == 0 ? 1 : 0] : size[ax == 0 ? 1 : 0]) : 0f;
            if (curved)
            {
                TearCourse.Range(course, out float cmin, out float cmax);
                float mid = (cmin + cmax) * 0.5f;
                pos += mid;
                course -= new Vector4(mid, mid, mid, mid);
            }
            if (pos <= 0f || pos >= size[ax]) return null;
            // where the line crosses a given point along it
            float CutAt(float along) => pos + TearCourse.Along(along, course, courseLen);

            // Who gets which block: decided by the block's centre on the untorn panel.
            var blocks = new List<(RectTransform rt, bool min)>();
            if (contentRoot != null && mode != TearLayoutMode.Crop)
            {
                // Blocks clearly on one side go to that side. Blocks the cut runs through (full-width rows,
                // for example) are shared out top to bottom to whichever piece holds less so far, so one
                // piece is not left empty.
                var straddling = new List<(RectTransform rt, float area, float order)>();
                float areaMin = 0f, areaMax = 0f;
                var corners = new Vector3[4];
                foreach (var child in Children(contentRoot))
                {
                    if (child.GetComponent<TearShell>() != null) continue;
                    EnsureBlock(child);
                    child.GetWorldCorners(corners);
                    Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = new Vector2(float.MinValue, float.MinValue);
                    foreach (var w in corners) { var q = WorldToPaper(w); lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
                    float span = Mathf.Max(0.001f, hi[ax] - lo[ax]);
                    float area = span * Mathf.Max(0.001f, hi[1 - ax] - lo[1 - ax]);
                    float cut = CutAt((lo[1 - ax] + hi[1 - ax]) * 0.5f);
                    float before = Mathf.Clamp(cut - lo[ax], 0f, span) / span;
                    if (before > 0.25f && before < 0.75f)
                    {
                        // order along the cut: top first for a vertical cut, left first for a horizontal one
                        straddling.Add((child, area, ax == 0 ? -hi.y : lo.x));
                        continue;
                    }
                    bool min = (lo[ax] + hi[ax]) * 0.5f < cut;
                    blocks.Add((child, min));
                    if (min) areaMin += area; else areaMax += area;
                }
                foreach (var b in straddling.OrderBy(x => x.order))
                {
                    bool min = areaMin <= areaMax;
                    blocks.Add((b.rt, min));
                    if (min) areaMin += b.area; else areaMax += b.area;
                }
                // keep the design order, so blocks are re-parented (and laid out) in the order they had
                blocks.Sort((a, b) => a.rt.GetSiblingIndex().CompareTo(b.rt.GetSiblingIndex()));
            }

            // Park the blocks outside the canvas so the copy is made without them.
            var holder = new GameObject("TearableUI (moving blocks)").transform;
            holder.SetPositionAndRotation(transform.position, transform.rotation);
            var frozen = new List<Frozen>();
            foreach (var b in blocks)
            {
                frozen.Add(Freeze(b.rt));
                b.rt.SetParent(holder, true);
            }

            _progress = 0f;
            _lastProgress = 0f;
            var cloneGo = Instantiate(gameObject, transform.parent);
            cloneGo.transform.SetPositionAndRotation(transform.position, transform.rotation);
            cloneGo.transform.localScale = transform.localScale;
            cloneGo.name = BaseName(name) + " (piece)";
            var piece = cloneGo.GetComponent<TearablePanel>();
            piece.generation = generation + 1;
            generation += 1;
            piece._drift = Vector3.zero;
            piece._driftLeft = Vector3.zero;

            // In Crop mode both pieces keep everything, frozen in place.
            var cropFrozenA = new List<Frozen>();
            var cropFrozenB = new List<Frozen>();
            if (mode == TearLayoutMode.Crop)
            {
                if (contentRoot != null) foreach (var c in Children(contentRoot)) cropFrozenA.Add(Freeze(c));
                if (piece.contentRoot != null) foreach (var c in Children(piece.contentRoot)) cropFrozenB.Add(Freeze(c));
            }

            Rect ra, rb;
            if (axis == TearAxis.Vertical)
            {
                ra = new Rect(0f, 0f, pos, size.y);
                rb = new Rect(pos, 0f, size.x - pos, size.y);
            }
            else
            {
                ra = new Rect(0f, 0f, size.x, pos);
                rb = new Rect(0f, pos, size.x, size.y - pos);
            }

            // The new edges follow the crack's line exactly (same seed, phase measured in this panel's frame).
            var ea = edges;
            var eb = edges;
            if (axis == TearAxis.Vertical)
            {
                ea.torn.y = 1f; ea.seed.y = seed; ea.phase.y = 0f; ea.SetCourse(1, course, courseLen);
                eb.torn.x = 1f; eb.seed.x = seed; eb.phase.x = 0f; eb.SetCourse(0, course, courseLen);
            }
            else
            {
                ea.torn.w = 1f; ea.seed.w = seed; ea.phase.w = 0f; ea.SetCourse(3, course, courseLen);
                eb.torn.z = 1f; eb.seed.z = seed; eb.phase.z = 0f; eb.SetCourse(2, course, courseLen);
            }
            edges = ea;
            piece.edges = eb;
            piece._progress = 0f;

            ResizeTo(ra);
            piece.ResizeTo(rb);

            foreach (var b in blocks)
                b.rt.SetParent(b.min ? contentRoot : piece.contentRoot, true);
            foreach (var f in frozen) Restore(f);
            foreach (var f in cropFrozenA) Restore(f);
            foreach (var f in cropFrozenB) Restore(f);
            Destroy(holder.gameObject);

            Reflow(true);
            piece.Reflow(true);

            var dir = axis == TearAxis.Vertical ? transform.right : transform.up;
            float half = s.separation * 0.5f;
            _driftLeft += -dir * half;
            piece._driftLeft += dir * half;

            if (audioPlayer != null) audioPlayer.Rip();
            onTorn.Invoke(this, piece);
            AnyTorn?.Invoke(this, piece);
            return piece;
        }

        static string BaseName(string n)
        {
            const string tag = " (piece)";
            while (n.EndsWith(tag)) n = n.Substring(0, n.Length - tag.Length);
            return n;
        }

        /// <summary>
        /// Changes the piece to the given rectangle, given in its current paper coordinates
        /// (origin at the bottom-left). The paper stays where it is in the world.
        /// </summary>
        public void ResizeTo(Rect pr)
        {
            var rt = RectTransform;
            var pivotWorld = PaperToWorld(pr.position + Vector2.Scale(rt.pivot, pr.size));
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, pr.width);
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, pr.height);
            transform.position = pivotWorld;
            edges.phase.x += pr.y;
            edges.phase.y += pr.y;
            edges.phase.z += pr.x;
            edges.phase.w += pr.x;
            Canvas.ForceUpdateCanvases();
            Refresh();
            Resized?.Invoke(this);
        }

        // ------------------------------------------------------------------ reflow
        public TearLayoutMode EffectiveMode
        {
            get
            {
                if (layoutMode != TearLayoutMode.Auto) return layoutMode;
                return contentRoot != null && contentRoot.GetComponent<LayoutGroup>() != null
                    ? TearLayoutMode.KeepLayoutGroup
                    : TearLayoutMode.Flow;
            }
        }

        /// <summary>Rearranges this piece's blocks to fit it.</summary>
        public void Reflow(bool animate)
        {
            if (contentRoot == null) return;
            var mode = EffectiveMode;
            if (mode == TearLayoutMode.Crop) return;
            var s = Settings;
            float upm = UnitsPerMeter;
            var blocks = contentRoot.Cast<Transform>()
                .Select(t => t.GetComponent<TearBlock>())
                .Where(b => b != null && b.gameObject.activeSelf)
                .ToList();

            if (mode == TearLayoutMode.KeepLayoutGroup)
            {
                float cw = contentRoot.rect.width;
                foreach (var b in blocks)
                    b.SetCompact(b.compactBelow > 0f && Mathf.Min(b.designSize.x, cw) / upm < b.compactBelow);
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
                if (s.growToFitContent)
                {
                    float need = LayoutUtility.GetPreferredHeight(contentRoot);
                    Grow(need - contentRoot.rect.height);
                }
                return;
            }

            // Keep content clear of torn edges that curve in towards it.
            var inset = CurveInsets();
            float width = contentRoot.rect.width - inset.x - inset.y;
            var placements = TearLayout.Flow(blocks, width, flowPadding, flowSpacing,
                (b, w) => Measure(b, w, upm), out float needed);
            for (int i = 0; i < placements.Count; i++)
            {
                var pl = placements[i];
                pl.pos += new Vector2(inset.x, inset.w);
                placements[i] = pl;
            }
            needed += inset.z + inset.w;

            if (s.growToFitContent) Grow(needed - contentRoot.rect.height);

            float now = Time.time;
            int k = 0;
            _tweens.RemoveAll(t => t.rt == null || t.rt.parent != contentRoot);
            foreach (var p in placements)
            {
                var rt = (RectTransform)p.block.transform;
                _tweens.RemoveAll(t => t.rt == rt);
                SetAnchorsKeepRect(rt, new Vector2(0f, 1f));
                var to = new Vector2(p.pos.x + rt.pivot.x * p.size.x, -p.pos.y - (1f - rt.pivot.y) * p.size.y);
                if (!animate || !Application.isPlaying || s.reflowDuration <= 0f)
                {
                    rt.anchoredPosition = to;
                    rt.sizeDelta = p.size;
                    continue;
                }
                _tweens.Add(new Tween
                {
                    rt = rt,
                    fromPos = rt.anchoredPosition,
                    toPos = to,
                    fromSize = rt.sizeDelta,
                    toSize = p.size,
                    start = now + k * s.reflowStagger,
                    duration = s.reflowDuration
                });
                k++;
            }
        }

        static float Measure(TearBlock b, float width, float upm)
        {
            b.SetCompact(b.compactBelow > 0f && width / upm < b.compactBelow);
            var rt = (RectTransform)b.transform;
            bool hasLayout = b.GetComponent<LayoutGroup>() != null;
            ILayoutElement text = null;
            if (!hasLayout)
                foreach (var e in b.GetComponents<ILayoutElement>())
                    if (!(e is Image) && !(e is RawImage) && !(e is LayoutElement)) { text = e; break; }
            if (!hasLayout && text == null) return b.designSize.y;

            float oldWidth = rt.rect.width;
            var anchorsEqual = rt.anchorMin == rt.anchorMax;
            if (anchorsEqual) rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            float h = LayoutUtility.GetPreferredHeight(rt);
            if (anchorsEqual) rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, oldWidth);
            return h > 1f ? h : b.designSize.y;
        }

        void Grow(float extra)
        {
            if (extra <= 0.5f) return;
            var size = RectTransform.rect.size;
            var children = contentRoot != null ? Children(contentRoot).Where(c => c.GetComponent<TearShell>() == null).Select(Freeze).ToList() : new List<Frozen>();
            // Grow away from torn edges where possible so the tear line stays where it is.
            bool up = edges.torn.z > 0.5f && edges.torn.w < 0.5f;
            ResizeTo(up ? new Rect(0f, 0f, size.x, size.y + extra) : new Rect(0f, -extra, size.x, size.y + extra));
            foreach (var f in children) Restore(f);
        }

        void UpdateTweens()
        {
            if (_tweens.Count == 0) return;
            float now = Time.time;
            for (int i = _tweens.Count - 1; i >= 0; i--)
            {
                var t = _tweens[i];
                if (t.rt == null) { _tweens.RemoveAt(i); continue; }
                float u = (now - t.start) / t.duration;
                if (u < 0f) continue;
                t.rt.anchoredPosition = Vector2.LerpUnclamped(t.fromPos, t.toPos, TearLayout.EaseOutBack(u));
                t.rt.sizeDelta = Vector2.Lerp(t.fromSize, t.toSize, TearLayout.EaseOutCubic(u));
                if (u >= 1f) _tweens.RemoveAt(i);
            }
        }

        void UpdateDrift(float dt)
        {
            if (_driftLeft.sqrMagnitude < 1e-10f) return;
            var step = _driftLeft * (1f - Mathf.Exp(-dt * 10f));
            _driftLeft -= step;
            _drift += step;
            if (_holds.Count == 0) transform.position += step;
        }

        // ------------------------------------------------------------------ rect helpers
        static List<RectTransform> Children(Transform t) =>
            t == null ? new List<RectTransform>() : t.Cast<Transform>().OfType<RectTransform>().ToList();

        static Frozen Freeze(RectTransform rt) =>
            new Frozen { rt = rt, position = rt.position, rotation = rt.rotation, size = rt.rect.size };

        static void Restore(Frozen f)
        {
            if (f.rt == null) return;
            f.rt.anchorMin = f.rt.anchorMax = new Vector2(0.5f, 0.5f);
            f.rt.sizeDelta = f.size;
            f.rt.SetPositionAndRotation(f.position, f.rotation);
        }

        static void SetAnchorsKeepRect(RectTransform rt, Vector2 anchor)
        {
            var parent = rt.parent as RectTransform;
            if (parent == null) return;
            var pr = parent.rect;
            var size = rt.rect.size;
            Vector2 pivotPos = rt.localPosition;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pivotPos - (pr.min + Vector2.Scale(anchor, pr.size));
        }

        static void StretchKeepRect(RectTransform rt)
        {
            var parent = rt.parent as RectTransform;
            if (parent == null || rt.localScale != Vector3.one) return;
            var pr = parent.rect;
            Vector2 lp = rt.localPosition;
            var min = lp + rt.rect.min;
            var max = lp + rt.rect.max;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = min - pr.min;
            rt.offsetMax = max - pr.max;
        }

        static Rect RectInParent(RectTransform rt)
        {
            Vector2 lp = rt.localPosition;
            var r = rt.rect;
            return new Rect(lp + r.min, r.size);
        }

        static float Coverage(RectTransform child, RectTransform parent)
        {
            var c = RectInParent(child);
            var p = parent.rect;
            float w = Mathf.Max(0f, Mathf.Min(c.xMax, p.xMax) - Mathf.Max(c.xMin, p.xMin));
            float h = Mathf.Max(0f, Mathf.Min(c.yMax, p.yMax) - Mathf.Max(c.yMin, p.yMin));
            return p.width * p.height > 0f ? w * h / (p.width * p.height) : 0f;
        }

        /// <summary>World point to paper coordinates (canvas units, origin at the piece's bottom-left).</summary>
        public Vector2 WorldToPaper(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            var r = RectTransform.rect;
            return new Vector2(local.x - r.xMin, local.y - r.yMin);
        }

        public Vector3 PaperToWorld(Vector2 paper, float z = 0f)
        {
            var r = RectTransform.rect;
            return transform.TransformPoint(new Vector3(paper.x + r.xMin, paper.y + r.yMin, z));
        }

        /// <summary>
        /// How far curved torn edges reach into this piece: x = left, y = right, z = bottom, w = top,
        /// in canvas units. Straight edges give 0.
        /// </summary>
        Vector4 CurveInsets()
        {
            var e = edges;
            var r = Vector4.zero;
            for (int i = 0; i < 4; i++)
            {
                if (e.torn[i] < 0.5f || Mathf.Abs(e.courseLen[i]) < 0.001f) continue;
                var c = i == 0 ? e.courseL : i == 1 ? e.courseR : i == 2 ? e.courseB : e.courseT;
                TearCourse.Range(c, out float min, out float max);
                // left/bottom edges move in when the course is positive, right/top when it is negative
                r[i] = i == 0 || i == 2 ? Mathf.Max(0f, max) : Mathf.Max(0f, -min);
            }
            return r;
        }

        // ------------------------------------------------------------------ shape
        TearShape BuildShape(out float extent)
        {
            var s = Settings;
            float upm = UnitsPerMeter;
            var size = RectTransform.rect.size;
            float amp = s.jagAmplitude * upm;
            float fibre = s.fibreAmplitude * upm;
            float margin = s.edgeMargin * upm;
            float wander = s.wanderAmplitude * upm;
            bool crack = _progress > 0f;
            // While a crack opens, reserve room for the furthest it can steer, so the quad keeps its size
            // and the canvas only updates material values each frame, not the mesh.
            float curve = Mathf.Max(edges.MaxCourse(), crack ? Mathf.Max(s.maxCurve * upm, TearCourse.MaxAbs(_course)) : 0f);
            extent = Mathf.Max(margin, amp + wander + curve + fibre * 1.8f + (s.hairLength + s.shadowWidth) * upm) + 1f;
            return new TearShape
            {
                rect = new Vector4(size.x, size.y, margin, wander),
                torn = edges.torn,
                seed = edges.seed,
                phase = edges.phase,
                jag = new Vector4(amp, 1f / Mathf.Max(0.0001f, s.jagWavelength * upm), fibre,
                    1f / Mathf.Max(0.0001f, s.fibreWavelength * upm)),
                crack = new Vector4(_axis == TearAxis.Vertical ? 0f : 1f, _pos, _progress, _side),
                crack2 = new Vector4(s.crackOpening * upm, _seed, 0f, crack ? 1f : 0f),
                courseL = edges.courseL,
                courseR = edges.courseR,
                courseB = edges.courseB,
                courseT = edges.courseT,
                courseLen = edges.courseLen,
                crackCourse = crack ? _course : Vector4.zero
            };
        }

        void ApplyShape()
        {
            if (surface == null && rim == null) return;
            var shape = BuildShape(out float extent);
            if (surface != null) surface.SetShape(shape, extent);
            if (rim != null)
            {
                var s = Settings;
                float upm = UnitsPerMeter;
                rim.SetLook(s.edgeColor, s.shadowColor, new Vector4(s.rimWidth * upm, s.hairLength * upm,
                    s.shadowWidth * upm, 1f / Mathf.Max(0.0001f, s.hairWavelength * upm)));
                rim.SetShape(shape, extent);
            }
            if (paperBack != null && paperBack.enabled)
            {
                shape.rect.z = 0f;
                _mpb ??= new MaterialPropertyBlock();
                paperBack.GetPropertyBlock(_mpb);
                TornShapeGraphic.Write(_mpb, shape);
                _mpb.SetColor("_BaseColor", Settings.paperBackColor);
                paperBack.SetPropertyBlock(_mpb);
            }
        }

        void UpdateGrabZones()
        {
            if (grabZones == null) return;
            var s = Settings;
            float upm = UnitsPerMeter;
            var r = RectTransform.rect;
            float band = s.grabBand * upm;
            float depth = s.grabDepth * upm;
            SetZone("Left", new Vector3(r.xMin, r.center.y), new Vector3(band, r.height + band, depth));
            SetZone("Right", new Vector3(r.xMax, r.center.y), new Vector3(band, r.height + band, depth));
            SetZone("Bottom", new Vector3(r.center.x, r.yMin), new Vector3(r.width + band, band, depth));
            SetZone("Top", new Vector3(r.center.x, r.yMax), new Vector3(r.width + band, band, depth));
        }

        void SetZone(string zone, Vector3 center, Vector3 size)
        {
            var t = grabZones.Find(zone);
            if (t == null) return;
            var box = t.GetComponent<BoxCollider>();
            if (box == null) return;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            box.center = center;
            box.size = size;
        }

        void UpdatePaperBack()
        {
            if (paperBack == null) return;
            var s = Settings;
            bool on = s.paperBack && s.paperBackMaterial != null;
            paperBack.enabled = on;
            if (!on) return;
            if (paperBack.sharedMaterial != s.paperBackMaterial) paperBack.sharedMaterial = s.paperBackMaterial;

            var mf = paperBack.GetComponent<MeshFilter>();
            if (_backMesh == null)
            {
                _backMesh = new Mesh { name = "TearableUI Paper Back", hideFlags = HideFlags.HideAndDontSave };
                _backMesh.MarkDynamic();
            }
            if (mf.sharedMesh != _backMesh) mf.sharedMesh = _backMesh;

            var r = RectTransform.rect;
            float upm = UnitsPerMeter;
            float e = (s.jagAmplitude + s.fibreAmplitude) * upm + 1f;
            float x0 = r.xMin - e, x1 = r.xMax + e, y0 = r.yMin - e, y1 = r.yMax + e;
            _backMesh.Clear();
            _backMesh.SetVertices(new List<Vector3> { new Vector3(x0, y0), new Vector3(x0, y1), new Vector3(x1, y1), new Vector3(x1, y0) });
            _backMesh.SetUVs(0, new List<Vector2> { new Vector2(-e, -e), new Vector2(-e, r.height + e), new Vector2(r.width + e, r.height + e), new Vector2(r.width + e, -e) });
            _backMesh.SetNormals(new List<Vector3> { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward });
            // Wound to face +Z, so it is seen only from behind the panel.
            _backMesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            _backMesh.RecalculateBounds();
            paperBack.transform.localPosition = new Vector3(0f, 0f, 0.0008f * upm);
            paperBack.transform.localRotation = Quaternion.identity;
            paperBack.transform.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ setup
        void EnsureBlock(RectTransform child)
        {
            var b = child.GetComponent<TearBlock>();
            if (b == null) b = child.gameObject.AddComponent<TearBlock>();
            if (!b.hasDesign && contentRoot != null) RecordDesign(b, contentRoot);
        }

        static void RecordDesign(TearBlock b, RectTransform root)
        {
            var rt = (RectTransform)b.transform;
            var cr = root.rect;
            var r = RectInParent(rt);
            b.designSize = r.size;
            b.designTopLeft = new Vector2(r.xMin - cr.xMin, cr.yMax - r.yMax);
            b.fullBleed = r.width >= cr.width - 1f;
            b.hasDesign = true;
        }

        /// <summary>
        /// Prepares the canvas for tearing: moves its visual children under a torn-shape mask, finds the
        /// content root, marks blocks, and adds the torn edge, grab zones and paper back. Safe to call again.
        /// </summary>
        public void Configure()
        {
            var canvas = Canvas;
            if (canvas.renderMode != RenderMode.WorldSpace)
                Debug.LogWarning($"[Tearable UI VR] '{name}' is not a world-space canvas; tearing is designed for world-space panels in VR/MR.", this);
            var rt = RectTransform;

            if (surface == null)
            {
                surface = NewChild<TornSurfaceGraphic>("TearSurface", rt);
                surface.transform.SetAsFirstSibling();
                surface.raycastTarget = false;
                var mask = surface.gameObject.AddComponent<Mask>();
                mask.showMaskGraphic = false;

                // a graphic on the canvas object itself becomes the first layer inside the mask
                var own = GetComponent<Graphic>();
                if (own != null)
                {
                    MoveGraphicToShell((RectTransform)surface.transform, own);
                }

                foreach (var child in rt.Cast<Transform>().ToList())
                {
                    if (child == surface.transform) continue;
                    if (child.GetComponentInChildren<Graphic>(true) == null) continue;
                    child.SetParent(surface.transform, false);
                }

                var lg = GetComponent<LayoutGroup>();
                if (lg != null)
                {
                    var copy = surface.gameObject.AddComponent(lg.GetType());
                    JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(lg), copy);
                    Kill(lg);
                }
            }

            if (contentRoot == null) contentRoot = FindContentRoot((RectTransform)surface.transform);
            // stretch everything between the surface and the content root so it follows the piece's size
            var chain = new List<RectTransform>();
            for (var t = contentRoot; t != null && t != surface.transform; t = t.parent as RectTransform) chain.Add(t);
            chain.Reverse();
            foreach (var c in chain) StretchKeepRect(c);
            Canvas.ForceUpdateCanvases();

            // Backgrounds on the surface and on every wrapper become shells: copied onto every piece.
            var levels = new List<RectTransform> { (RectTransform)surface.transform };
            levels.AddRange(chain);
            foreach (var level in levels)
            {
                var g = level.GetComponent<Graphic>();
                if (level != surface.transform && g != null && level.GetComponent<Mask>() == null &&
                    level.GetComponent<Selectable>() == null && level.GetComponent<TearShell>() == null)
                    MoveGraphicToShell(level, g);
                if (level == contentRoot) continue;
                foreach (var k in level.Cast<Transform>().OfType<RectTransform>().ToList())
                    if (k.childCount == 0 && k.GetComponent<Graphic>() != null && Coverage(k, level) > 0.8f &&
                        k.GetComponent<TearShell>() == null)
                    {
                        StretchKeepRect(k);
                        k.gameObject.AddComponent<TearShell>();
                    }
            }

            foreach (var child in Children(contentRoot))
            {
                if (child.GetComponent<TearShell>() != null) continue;
                var le = child.GetComponent<LayoutElement>();
                bool laidOut = contentRoot.GetComponent<LayoutGroup>() != null && (le == null || !le.ignoreLayout);
                if (!laidOut && child.childCount == 0 && child.GetComponent<Graphic>() != null && Coverage(child, contentRoot) > 0.8f)
                {
                    StretchKeepRect(child);
                    child.gameObject.AddComponent<TearShell>();
                    continue;
                }
                var b = child.GetComponent<TearBlock>();
                if (b == null) b = child.gameObject.AddComponent<TearBlock>();
                RecordDesign(b, contentRoot);
            }
            EstimateSpacing();

            if (rim == null)
            {
                rim = NewChild<TornRimGraphic>("TearRim", rt);
                rim.raycastTarget = false;
            }
            rim.transform.SetAsLastSibling();

            if (grabZones == null)
            {
                grabZones = new GameObject("TearGrabZones").transform;
                grabZones.SetParent(transform, false);
                foreach (var z in new[] { "Left", "Right", "Bottom", "Top" })
                {
                    var zt = new GameObject(z).transform;
                    zt.SetParent(grabZones, false);
                    zt.gameObject.AddComponent<BoxCollider>();
                }
            }

            if (paperBack == null)
            {
                var pb = new GameObject("TearPaperBack", typeof(MeshFilter), typeof(MeshRenderer));
                pb.transform.SetParent(transform, false);
                paperBack = pb.GetComponent<MeshRenderer>();
                paperBack.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                paperBack.receiveShadows = false;
            }

            if (audioPlayer == null)
            {
                var ap = new GameObject("TearAudio");
                ap.transform.SetParent(transform, false);
                audioPlayer = ap.AddComponent<TearAudio>();
            }
            audioPlayer.enabled = Settings.sound;
            audioPlayer.volume = Settings.volume;

            if (edges.seed == Vector4.zero)
                edges.seed = new Vector4(UnityEngine.Random.Range(1f, 997f), UnityEngine.Random.Range(1f, 997f),
                    UnityEngine.Random.Range(1f, 997f), UnityEngine.Random.Range(1f, 997f));

            configured = true;
            Refresh();
        }

        RectTransform FindContentRoot(RectTransform start)
        {
            var cur = start;
            for (int guard = 0; guard < 16; guard++)
            {
                if (cur.GetComponent<LayoutGroup>() != null) break;
                var kids = cur.Cast<Transform>().OfType<RectTransform>()
                    .Where(k => k.GetComponent<TearShell>() == null)
                    .Where(k => !(k.childCount == 0 && Coverage(k, cur) > 0.8f))
                    .ToList();
                if (kids.Count == 1 && kids[0].childCount > 0 && Coverage(kids[0], cur) > 0.8f &&
                    kids[0].GetComponent<TearBlock>() == null)
                {
                    cur = kids[0];
                    continue;
                }
                break;
            }
            return cur;
        }

        void EstimateSpacing()
        {
            var cr = contentRoot.rect;
            var rects = contentRoot.Cast<Transform>().OfType<RectTransform>()
                .Where(c => c.GetComponent<TearBlock>() != null)
                .Select(RectInParent).ToList();
            if (rects.Count == 0) return;
            var insets = new List<float>();
            foreach (var r in rects)
            {
                insets.Add(r.xMin - cr.xMin);
                insets.Add(cr.yMax - r.yMax);
                insets.Add(cr.xMax - r.xMax);
            }
            var positive = insets.Where(v => v > 0.5f).ToList();
            flowPadding = positive.Count > 0 ? Mathf.Clamp(positive.Min(), 0f, 80f) : 0f;

            float gap = float.MaxValue;
            for (int i = 0; i < rects.Count; i++)
                for (int j = 0; j < rects.Count; j++)
                {
                    if (i == j) continue;
                    var a = rects[i];
                    var b = rects[j];
                    bool rowOverlap = a.yMin < b.yMax - 0.5f && b.yMin < a.yMax - 0.5f;
                    bool colOverlap = a.xMin < b.xMax - 0.5f && b.xMin < a.xMax - 0.5f;
                    if (rowOverlap && b.xMin >= a.xMax - 0.5f) gap = Mathf.Min(gap, b.xMin - a.xMax);
                    if (colOverlap && a.yMin >= b.yMax - 0.5f) gap = Mathf.Min(gap, a.yMin - b.yMax);
                }
            flowSpacing = gap < float.MaxValue && gap > 0.5f ? Mathf.Clamp(gap, 4f, 48f) : Mathf.Max(8f, flowPadding * 0.75f);
        }

        // Moves a background graphic off an object that also holds content, into its own full-size first child.
        static void MoveGraphicToShell(RectTransform owner, Graphic g)
        {
            var bg = new GameObject("Background", typeof(RectTransform));
            var bgrt = (RectTransform)bg.transform;
            bgrt.SetParent(owner, false);
            bgrt.SetAsFirstSibling();
            Stretch(bgrt);
            var copy = bg.AddComponent(g.GetType());
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(g), copy);
            ((Graphic)copy).raycastTarget = false;
            var shadow = g.GetComponent<Shadow>();
            Kill(g);
            if (shadow != null)
            {
                var sc = bg.AddComponent(shadow.GetType());
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(shadow), sc);
                Kill(shadow);
            }
            bg.AddComponent<LayoutElement>().ignoreLayout = true;
            bg.AddComponent<TearShell>();
        }

        static T NewChild<T>(string n, RectTransform parent) where T : Component
        {
            var go = new GameObject(n, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            Stretch(rt);
            return go.AddComponent<T>();
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }

        static void Kill(UnityEngine.Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
