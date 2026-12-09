// Tearable UI VR - shared torn-paper edge maths.
// Used by the TearableUI/TornMask and TearableUI/TornRim UI shaders and by the Shader Graph "Custom Function"
// node in TearableUI_PaperBack.shadergraph (function TearPaper_float / TearPaper_half).
//
// All values are in "paper coordinates": x right, y up, origin at the bottom-left corner of the piece,
// measured in canvas units (the same units as the canvas RectTransform).
//
// Rect      x = width, y = height, z = margin kept around untorn edges, w = wander (slow drift of a torn line)
// EdgeTorn  1 where an edge is torn: x = left, y = right, z = bottom, w = top
// EdgeSeed  noise seed per edge (same order)
// EdgePhase offset along each edge, so the two halves of one tear share exactly the same jagged line
// Jag       x = jag amplitude, y = jag frequency (1/units), z = fibre amplitude, w = fibre frequency
// Crack     x = axis (0 = vertical line, 1 = horizontal line), y = line position across the axis,
//           z = progress 0..1, w = start side (0 = from bottom/left, 1 = from top/right)
// Crack2    x = half opening at the start side, y = seed, z = phase, w = active (0/1)

#ifndef TEARABLEUI_TEAR_EDGE_INCLUDED
#define TEARABLEUI_TEAR_EDGE_INCLUDED

#define TEARABLEUI_BIG 100000.0

float TearHash(float n)
{
    n = frac(n * 0.1031);
    n *= n + 33.33;
    n *= n + n;
    return frac(n);
}

// Smooth 1D value noise in -1..1.
float TearNoise(float x)
{
    float i = floor(x);
    float f = frac(x);
    float u = f * f * (3.0 - 2.0 * f);
    return lerp(TearHash(i), TearHash(i + 1.0), u) * 2.0 - 1.0;
}

// How far a torn line wanders from its straight position at coordinate t along the line (canvas units).
// Hand-torn paper never runs straight: a slow drift (wander) carries the line off course, a rough jag
// breaks it up, and small sharp teeth appear where fibres snap.
float TearJag(float t, float seed, float4 jag, float wander)
{
    float s = seed * 13.17;
    float x = t * jag.y;
    float j = 0.58 * TearNoise(x + s)
            + 0.28 * TearNoise(x * 2.63 + s * 1.7)
            + 0.14 * TearNoise(x * 6.91 + s * 2.9);
    float drift = 0.7 * TearNoise(x * 0.19 + s * 0.53) + 0.3 * TearNoise(x * 0.41 + s * 0.77);
    float teeth = abs(TearNoise(t * jag.w * 0.35 + s * 4.1)) * 2.0 - 1.0;
    return j * jag.x + drift * wander + TearNoise(t * jag.w + s * 3.3) * jag.z + teeth * jag.z * 0.8;
}

// ---------------------------------------------------------------- course of a hand-steered tear
// A torn line does not have to run straight: while the hands tear, they steer it. Its course is an
// offset across the line, given at four points spread from where the tear started (t = 0) to where it
// ended (t = 1) and joined with a smooth Catmull-Rom curve.
//
// _TearCourseL/R/B/T  course of each torn edge (offsets at t = 0, 1/3, 2/3, 1), canvas units
// _TearCourseLen      length each edge's tear ran (L, R, B, T); negative when it started at the high end
//                     (top or right). 0 means a straight edge.
// _TearCrackCourse    course of the crack that is opening now (its length and start come from Rect/Crack)
//
// They are plain uniforms rather than function inputs so the Shader Graph node keeps its inputs.
float4 _TearCourseL, _TearCourseR, _TearCourseB, _TearCourseT, _TearCourseLen, _TearCrackCourse;

float TearCourseAt(float t, float4 u)
{
    t = saturate(t) * 3.0;
    float seg = min(floor(t), 2.0);
    float f = t - seg;
    float a0, a1, a2, a3;
    if (seg < 0.5)      { a0 = 2.0 * u.x - u.y; a1 = u.x; a2 = u.y; a3 = u.z; }
    else if (seg < 1.5) { a0 = u.x; a1 = u.y; a2 = u.z; a3 = u.w; }
    else                { a0 = u.y; a1 = u.z; a2 = u.w; a3 = 2.0 * u.w - u.z; }
    return 0.5 * (2.0 * a1 + (a2 - a0) * f + (2.0 * a0 - 5.0 * a1 + 4.0 * a2 - a3) * f * f
                + (3.0 * a1 - a0 - 3.0 * a2 + a3) * f * f * f);
}

// a = coordinate along the line, len = signed length (see above)
float TearCourse(float a, float4 u, float len)
{
    if (abs(len) < 0.001) return 0.0;
    float t = len > 0.0 ? a / len : (-len - a) / -len;
    return TearCourseAt(t, u);
}

// paperDist    > 0 inside the paper, < 0 outside (roughly in canvas units)
// tornDist     the same, but only against torn edges and the open crack
// straightDist the same, but only against untorn edges
// along        coordinate along the nearest torn edge (used for fibre noise)
void TearPaperDistances(float2 p, float4 rect, float4 edgeTorn, float4 edgeSeed, float4 edgePhase,
                        float4 jag, float4 crack, float4 crack2,
                        out float paperDist, out float tornDist, out float straightDist, out float along)
{
    float w = rect.x;
    float h = rect.y;
    float m = rect.z;

    float aL = p.y + edgePhase.x, aR = p.y + edgePhase.y, aB = p.x + edgePhase.z, aT = p.x + edgePhase.w;
    float dL = p.x - (edgeTorn.x > 0.5 ? TearJag(aL, edgeSeed.x, jag, rect.w) + TearCourse(aL, _TearCourseL, _TearCourseLen.x) : -m);
    float dR = (w + (edgeTorn.y > 0.5 ? TearJag(aR, edgeSeed.y, jag, rect.w) + TearCourse(aR, _TearCourseR, _TearCourseLen.y) : m)) - p.x;
    float dB = p.y - (edgeTorn.z > 0.5 ? TearJag(aB, edgeSeed.z, jag, rect.w) + TearCourse(aB, _TearCourseB, _TearCourseLen.z) : -m);
    float dT = (h + (edgeTorn.w > 0.5 ? TearJag(aT, edgeSeed.w, jag, rect.w) + TearCourse(aT, _TearCourseT, _TearCourseLen.w) : m)) - p.y;

    tornDist = TEARABLEUI_BIG;
    straightDist = TEARABLEUI_BIG;
    along = 0.0;

    if (edgeTorn.x > 0.5) { if (dL < tornDist) { tornDist = dL; along = p.y + edgePhase.x; } } else straightDist = min(straightDist, dL);
    if (edgeTorn.y > 0.5) { if (dR < tornDist) { tornDist = dR; along = p.y + edgePhase.y; } } else straightDist = min(straightDist, dR);
    if (edgeTorn.z > 0.5) { if (dB < tornDist) { tornDist = dB; along = p.x + edgePhase.z; } } else straightDist = min(straightDist, dB);
    if (edgeTorn.w > 0.5) { if (dT < tornDist) { tornDist = dT; along = p.x + edgePhase.w; } } else straightDist = min(straightDist, dT);

    // The crack that opens while a tear is in progress. It follows exactly the line the finished tear
    // will use, so the moment the panel splits the two pieces already have matching edges.
    if (crack2.w > 0.5 && crack.z > 0.0)
    {
        bool vertical = crack.x < 0.5;
        float across = vertical ? p.x : p.y;
        float v = vertical ? p.y : p.x;
        float len = vertical ? h : w;
        float crackLine = crack.y + TearJag(v + crack2.z, crack2.y, jag, rect.w)
                        + TearCourse(v, _TearCrackCourse, crack.w > 0.5 ? -len : len);
        float fromStart = crack.w > 0.5 ? (len - v) : v;
        float reach = crack.z * (len + 2.0 * (jag.x + rect.w));
        if (fromStart < reach)
        {
            float k = saturate((reach - fromStart) / max(reach, 0.001));
            float open = crack2.x * crack.z * k;
            float dC = abs(across - crackLine) - open;
            if (dC < tornDist) { tornDist = dC; along = v + crack2.z; }
        }
    }

    paperDist = min(tornDist, straightDist);
}

// ---------------------------------------------------------------- Shader Graph entry points
// Custom Function node (File mode), function name "TearPaper".
void TearPaper_float(float2 Paper, float4 Rect, float4 EdgeTorn, float4 EdgeSeed, float4 EdgePhase,
                     float4 Jag, float4 Crack, float4 Crack2,
                     out float PaperDistance, out float TornDistance, out float Along)
{
    float straight;
    TearPaperDistances(Paper, Rect, EdgeTorn, EdgeSeed, EdgePhase, Jag, Crack, Crack2,
                       PaperDistance, TornDistance, straight, Along);
}

void TearPaper_half(half2 Paper, half4 Rect, half4 EdgeTorn, half4 EdgeSeed, half4 EdgePhase,
                    half4 Jag, half4 Crack, half4 Crack2,
                    out half PaperDistance, out half TornDistance, out half Along)
{
    float pd, td, st, al;
    TearPaperDistances(Paper, Rect, EdgeTorn, EdgeSeed, EdgePhase, Jag, Crack, Crack2, pd, td, st, al);
    PaperDistance = pd;
    TornDistance = td;
    Along = al;
}

// Fibre look for the back of the paper: returns a 0..1 fibre pattern from paper coordinates.
void TearPaperFibres_float(float2 Paper, float Scale, out float Fibres)
{
    float2 q = Paper * Scale;
    float a = TearNoise(q.x * 0.9 + TearNoise(q.y * 0.35) * 2.0);
    float b = TearNoise(q.y * 1.3 + TearNoise(q.x * 0.27 + 11.0) * 2.0);
    Fibres = saturate(0.5 + 0.25 * a + 0.25 * b);
}

void TearPaperFibres_half(half2 Paper, half Scale, out half Fibres)
{
    float f;
    TearPaperFibres_float(Paper, Scale, f);
    Fibres = f;
}

#endif
