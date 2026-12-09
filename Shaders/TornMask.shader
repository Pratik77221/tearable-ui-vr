// Tearable UI VR - stencil mask in the shape of a (possibly torn) paper piece.
// Drawn by TornSurfaceGraphic under a uGUI Mask: everything else on the canvas is clipped to the torn shape.
// Fragments outside the shape are discarded, so they never write the stencil.
Shader "TearableUI/TornMask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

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
            Name "TornMask"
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

            fixed4 _Color;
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

            fixed4 frag(v2f i) : SV_Target
            {
                float paperDist, tornDist, straightDist, along;
                TearPaperDistances(i.paper, _TearRect, _TearEdgeTorn, _TearEdgeSeed, _TearEdgePhase,
                                   _TearJag, _TearCrack, _TearCrack2, paperDist, tornDist, straightDist, along);
                clip(paperDist);
                return i.color;
            }
        ENDCG
        }
    }
}
