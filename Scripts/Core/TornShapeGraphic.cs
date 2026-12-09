using System;
using UnityEngine;
using UnityEngine.UI;

namespace TearableUI
{
    /// <summary>Which edges of a piece are torn, and the noise that shapes each torn edge.</summary>
    [Serializable]
    public struct TornEdges
    {
        [Tooltip("1 where the edge is torn: x = left, y = right, z = bottom, w = top.")]
        public Vector4 torn;
        public Vector4 seed;
        [Tooltip("Offset along each edge, so both halves of one tear keep the same jagged line.")]
        public Vector4 phase;
        [Tooltip("Course each torn edge took as the hands steered it (offsets at 0, 1/3, 2/3 and the end of the tear).")]
        public Vector4 courseL, courseR, courseB, courseT;
        [Tooltip("Length each edge's tear ran: x = left, y = right, z = bottom, w = top. Negative when it started at the top or right; 0 for a straight edge.")]
        public Vector4 courseLen;

        public void SetCourse(int edge, Vector4 course, float len)
        {
            switch (edge)
            {
                case 0: courseL = course; break;
                case 1: courseR = course; break;
                case 2: courseB = course; break;
                default: courseT = course; break;
            }
            courseLen[edge] = len;
        }

        public float MaxCourse()
        {
            float m = 0f;
            for (int i = 0; i < 4; i++)
            {
                if (torn[i] < 0.5f || Mathf.Abs(courseLen[i]) < 0.001f) continue;
                var c = i == 0 ? courseL : i == 1 ? courseR : i == 2 ? courseB : courseT;
                m = Mathf.Max(m, TearCourse.MaxAbs(c));
            }
            return m;
        }
    }

    /// <summary>Everything the torn-paper shaders need to draw one piece (see TearEdge.hlsl).</summary>
    public struct TearShape
    {
        public Vector4 rect, torn, seed, phase, jag, crack, crack2;
        public Vector4 courseL, courseR, courseB, courseT, courseLen, crackCourse;
    }

    /// <summary>
    /// The course a hand-steered tear takes, matching TearCourse() in TearEdge.hlsl: an offset across
    /// the line at t = 0, 1/3, 2/3 and 1 of its length, joined with a Catmull-Rom curve.
    /// </summary>
    public static class TearCourse
    {
        public static float At(float t, Vector4 u)
        {
            t = Mathf.Clamp01(t) * 3f;
            float seg = Mathf.Min(Mathf.Floor(t), 2f);
            float f = t - seg;
            float a0, a1, a2, a3;
            if (seg < 0.5f) { a0 = 2f * u.x - u.y; a1 = u.x; a2 = u.y; a3 = u.z; }
            else if (seg < 1.5f) { a0 = u.x; a1 = u.y; a2 = u.z; a3 = u.w; }
            else { a0 = u.y; a1 = u.z; a2 = u.w; a3 = 2f * u.w - u.z; }
            return 0.5f * (2f * a1 + (a2 - a0) * f + (2f * a0 - 5f * a1 + 4f * a2 - a3) * f * f
                + (3f * a1 - a0 - 3f * a2 + a3) * f * f * f);
        }

        /// <summary><paramref name="a"/> = coordinate along the line; <paramref name="len"/> negative when the tear started at the high end.</summary>
        public static float Along(float a, Vector4 u, float len)
        {
            if (Mathf.Abs(len) < 0.001f) return 0f;
            float t = len > 0f ? a / len : (-len - a) / -len;
            return At(t, u);
        }

        public static void Range(Vector4 u, out float min, out float max)
        {
            min = float.MaxValue; max = float.MinValue;
            for (int i = 0; i <= 24; i++)
            {
                float v = At(i / 24f, u);
                min = Mathf.Min(min, v); max = Mathf.Max(max, v);
            }
        }

        public static float MaxAbs(Vector4 u)
        {
            Range(u, out float min, out float max);
            return Mathf.Max(Mathf.Abs(min), Mathf.Abs(max));
        }
    }

    /// <summary>
    /// Base for the two graphics that draw a piece's torn shape. Each graphic owns its own material
    /// instance (never serialized), so pieces cloned from one another never share shape values.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(CanvasRenderer))]
    public abstract class TornShapeGraphic : MaskableGraphic
    {
        protected static readonly int RectId = Shader.PropertyToID("_TearRect");
        protected static readonly int TornId = Shader.PropertyToID("_TearEdgeTorn");
        protected static readonly int SeedId = Shader.PropertyToID("_TearEdgeSeed");
        protected static readonly int PhaseId = Shader.PropertyToID("_TearEdgePhase");
        protected static readonly int JagId = Shader.PropertyToID("_TearJag");
        protected static readonly int CrackId = Shader.PropertyToID("_TearCrack");
        protected static readonly int Crack2Id = Shader.PropertyToID("_TearCrack2");
        protected static readonly int CourseLId = Shader.PropertyToID("_TearCourseL");
        protected static readonly int CourseRId = Shader.PropertyToID("_TearCourseR");
        protected static readonly int CourseBId = Shader.PropertyToID("_TearCourseB");
        protected static readonly int CourseTId = Shader.PropertyToID("_TearCourseT");
        protected static readonly int CourseLenId = Shader.PropertyToID("_TearCourseLen");
        protected static readonly int CrackCourseId = Shader.PropertyToID("_TearCrackCourse");

        [NonSerialized] Material _instance;
        [NonSerialized] protected TearShape shape;
        [NonSerialized] float _extent;
        [NonSerialized] bool _hasShape;

        protected abstract Shader ShapeShader { get; }

        protected override void OnEnable()
        {
            // Graphic does not require a CanvasRenderer in every uGUI version; without one nothing draws.
            if (GetComponent<CanvasRenderer>() == null) gameObject.AddComponent<CanvasRenderer>();
            base.OnEnable();
        }

        public override Material material
        {
            get
            {
                if (_instance == null)
                {
                    var sh = ShapeShader;
                    if (sh == null) return defaultMaterial;
                    _instance = new Material(sh) { name = sh.name + " (piece)", hideFlags = HideFlags.HideAndDontSave };
                    if (_hasShape) Apply(_instance);
                }
                return _instance;
            }
            set { /* the torn shape always uses its own material */ }
        }

        public override Material materialForRendering
        {
            get
            {
                var m = base.materialForRendering;
                if (m != null && _hasShape) Apply(m);
                // A Mask on this object also renders an "unmask" copy after the children; keep it in step.
                if (_hasShape && canvasRenderer != null)
                    for (int i = 0; i < canvasRenderer.popMaterialCount; i++)
                    {
                        var pop = canvasRenderer.GetPopMaterial(i);
                        if (pop != null) Apply(pop);
                    }
                return m;
            }
        }

        public void SetShape(in TearShape s, float extent)
        {
            bool geometry = !_hasShape || s.rect != shape.rect || !Mathf.Approximately(extent, _extent);
            shape = s;
            _extent = extent;
            _hasShape = true;
            if (_instance != null) Apply(_instance);
            if (geometry) SetVerticesDirty();
            SetMaterialDirty();
        }

        protected virtual void Apply(Material m)
        {
            m.SetVector(RectId, shape.rect);
            m.SetVector(TornId, shape.torn);
            m.SetVector(SeedId, shape.seed);
            m.SetVector(PhaseId, shape.phase);
            m.SetVector(JagId, shape.jag);
            m.SetVector(CrackId, shape.crack);
            m.SetVector(Crack2Id, shape.crack2);
            m.SetVector(CourseLId, shape.courseL);
            m.SetVector(CourseRId, shape.courseR);
            m.SetVector(CourseBId, shape.courseB);
            m.SetVector(CourseTId, shape.courseT);
            m.SetVector(CourseLenId, shape.courseLen);
            m.SetVector(CrackCourseId, shape.crackCourse);
        }

        /// <summary>Writes a shape's values into a property block (used for the paper back).</summary>
        public static void Write(MaterialPropertyBlock b, in TearShape s)
        {
            b.SetVector(RectId, s.rect);
            b.SetVector(TornId, s.torn);
            b.SetVector(SeedId, s.seed);
            b.SetVector(PhaseId, s.phase);
            b.SetVector(JagId, s.jag);
            b.SetVector(CrackId, s.crack);
            b.SetVector(Crack2Id, s.crack2);
            b.SetVector(CourseLId, s.courseL);
            b.SetVector(CourseRId, s.courseR);
            b.SetVector(CourseBId, s.courseB);
            b.SetVector(CourseTId, s.courseT);
            b.SetVector(CourseLenId, s.courseLen);
            b.SetVector(CrackCourseId, s.crackCourse);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float w = _hasShape ? shape.rect.x : r.width;
            float h = _hasShape ? shape.rect.y : r.height;
            float e = _extent;
            var c = (Color32)color;
            // vertices in local space, uv0 = paper coordinates (origin at the bottom-left of the piece)
            vh.AddVert(new Vector3(r.xMin - e, r.yMin - e), c, new Vector4(-e, -e));
            vh.AddVert(new Vector3(r.xMin - e, r.yMin + h + e), c, new Vector4(-e, h + e));
            vh.AddVert(new Vector3(r.xMin + w + e, r.yMin + h + e), c, new Vector4(w + e, h + e));
            vh.AddVert(new Vector3(r.xMin + w + e, r.yMin - e), c, new Vector4(w + e, -e));
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        public override bool Raycast(Vector2 sp, Camera eventCamera) => false;

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_instance != null)
            {
                if (Application.isPlaying) Destroy(_instance);
                else DestroyImmediate(_instance);
            }
        }
    }
}
