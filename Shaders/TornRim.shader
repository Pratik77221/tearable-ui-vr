// Tearable UI VR - the visible torn edge: an exposed fibrous strip just inside every torn edge, stray paper
// fibres sticking out of it, a soft contact shadow, and a faint glow at the tip of a crack that is opening.
// Drawn by TornRimGraphic on top of the canvas content. Straight (untorn) edges are left untouched.
Shader "TearableUI/TornRim"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _RimColor ("Torn Edge Colour", Color) = (0.97, 0.95, 0.9, 0.95)
        _ShadowColor ("Shadow Colour", Color) = (0, 0, 0, 0.22)
        _TearRim ("Rim (width, hairLength, shadowWidth, hairFreq)", Vector) = (2.4, 1.6, 6, 1.6)

        _TearRect ("Rect (w, h, margin, -)", Vector) = (100, 100, 20, 0)
        _TearEdgeTorn ("Edge Torn (L, R, B, T)", Vector) = (0, 0, 0, 0)
        _TearEdgeSeed ("Edge Seed (L, R, B, T)", Vector) = (0, 0, 0, 0)
        _TearEdgePhase ("Edge Phase (L, R, B, T)", Vector) = (0, 0, 0, 0)
        _TearJag ("Jag (amp, freq, fibreAmp, fibreFreq)", Vector) = (6, 0.03, 0.6, 0.8)
        _TearCrack ("Crack (axis, pos, progress, side)", Vector) = (0, 0, 0, 0)
        _TearCrack2 ("Crack2 (open, seed, phase, active)", Vector) = (0, 0, 0, 0)
        _TearCourseL ("Course L", Vector) = (0, 0, 0, 0)
        _TearCourseR ("Course R", Vector) = (0, 0, 0, 0)
        _TearCourseB ("Course B", Vector) = (0, 0, 0, 0)
        _TearCourseT ("Course T", Vector) = (0, 0, 0, 0)
        _TearCourseLen ("Course lengths (L, R, B, T)", Vector) = (0, 0, 0, 0)
        _TearCrackCourse ("Crack course", Vector) = (0, 0, 0, 0)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "TornRim"
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #include "TearEdge.hlsl"

            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color  : COLOR;
                float2 paper  : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color, _RimColor, _ShadowColor;
            float4 _TearRim;
            float4 _TearRect, _TearEdgeTorn, _TearEdgeSeed, _TearEdgePhase, _TearJag, _TearCrack, _TearCrack2;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.paper = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            // Faint glow where the crack is about to run next, so the hand can feel where the tear is going.
            float TipGlow(float2 p)
            {
                if (_TearCrack2.w < 0.5 || _TearCrack.z <= 0.0 || _TearCrack.z >= 1.0) return 0.0;
                bool vertical = _TearCrack.x < 0.5;
                float len = vertical ? _TearRect.y : _TearRect.x;
                float reach = _TearCrack.z * (len + 2.0 * (_TearJag.x + _TearRect.w));
                float v = _TearCrack.w > 0.5 ? (len - reach) : reach;
                float crackLine = _TearCrack.y + TearJag(v + _TearCrack2.z, _TearCrack2.y, _TearJag, _TearRect.w)
                                + TearCourse(v, _TearCrackCourse, _TearCrack.w > 0.5 ? -len : len);
                float2 tip = vertical ? float2(crackLine, v) : float2(v, crackLine);
                float r = _TearJag.x * 2.5 + 1.0;
                float d = length(p - tip) / r;
                return saturate(1.0 - d) * saturate(1.0 - d) * 0.55;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float paperDist, tornDist, straightDist, along;
                TearPaperDistances(i.paper, _TearRect, _TearEdgeTorn, _TearEdgeSeed, _TearEdgePhase,
                                   _TearJag, _TearCrack, _TearCrack2, paperDist, tornDist, straightDist, along);

                float4 col = float4(_RimColor.rgb, 0.0);

                // Only decorate where a torn edge (not a straight one) is the boundary.
                if (tornDist <= straightDist && tornDist < TEARABLEUI_BIG * 0.5)
                {
                    // the white torn core is wide where the paper split in layers and thin where it snapped clean
                    float rimW = _TearRim.x * (0.3 + 0.95 * (0.5 + 0.5 * TearNoise(along * _TearJag.y * 1.7 + 7.0)) + 0.25 * TearNoise(along * _TearJag.w * 0.6 + 3.0));
                    if (tornDist >= 0.0)
                    {
                        // exposed paper core just inside the edge
                        float inner = 1.0 - smoothstep(rimW * 0.45, rimW, tornDist);
                        float fib = 0.72 + 0.28 * TearNoise(along * _TearJag.w * 2.3 + tornDist * 0.6);
                        col = float4(_RimColor.rgb, inner * fib * _RimColor.a);
                    }
                    else
                    {
                        // stray fibres and a soft contact shadow outside the edge
                        float o = -tornDist;
                        float hairN = TearNoise(along * _TearRim.w + 3.0);
                        float hairLen = _TearRim.y * (0.35 + 0.65 * (TearNoise(along * _TearRim.w * 0.37 + 9.0) * 0.5 + 0.5));
                        float hair = step(0.45, hairN) * saturate(1.0 - o / max(hairLen, 0.001));
                        float sh = pow(saturate(1.0 - o / max(_TearRim.z, 0.001)), 2.0) * _ShadowColor.a;
                        float ha = hair * _RimColor.a * 0.85;
                        float a = ha + sh * (1.0 - ha);
                        float3 rgb = (ha * _RimColor.rgb + sh * (1.0 - ha) * _ShadowColor.rgb) / max(a, 0.0001);
                        col = float4(rgb, a);
                    }
                }

                float glow = paperDist > 0.0 ? TipGlow(i.paper) : 0.0;
                col.rgb = lerp(col.rgb, _RimColor.rgb, saturate(glow / max(col.a + glow, 0.0001)));
                col.a = saturate(col.a + glow * (1.0 - col.a));

                // Untorn edges sit out at the margin kept for the drop shadow (_TearRect.z), so the torn
                // line runs on past the card. Only draw it where the card actually is.
                col.a *= saturate((straightDist - _TearRect.z) * 0.7 + 0.5);

                col.a *= i.color.a;
                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif
                return col;
            }
        ENDCG
        }
    }
}
