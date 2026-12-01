// Head-locked colour overlay (flashes, light waves, fade to black). Drawn on the INSIDE of a small sphere
// around the eyes, on top of everything. URP, single-pass instanced stereo safe.
// _Lids: eyelids (0 = open, 1 = shut). Dark lids close in from the top and bottom with a soft, curved
// edge, like a blink (the player "wakes up" as the adult at the end of the transformation).
Shader "GrowingUp/ScreenFade"
{
    Properties
    {
        _Color ("Color", Color) = (0, 0, 0, 0)
        _Lids ("Eyelids closed (0..1)", Range(0, 1)) = 0
        _LidColor ("Eyelid colour", Color) = (0.02, 0.01, 0.01, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Overlay"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Lids;
                half4 _LidColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dirOS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dirOS = v.positionOS.xyz; // direction from the eyes (the sphere is centred on them)
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 c = _Color;
                if (_Lids > 0.001)
                {
                    // eyelids: the opening is an almond shape around the view centre that shrinks as they close
                    float3 d = normalize(i.dirOS);
                    float open = (1.0 - _Lids) * 0.95;
                    float edge = abs(d.y) + 0.3 * d.x * d.x;           // curved lid edge
                    float lid = smoothstep(open - 0.07, open + 0.07, edge);
                    if (_Lids >= 0.999) lid = 1.0;
                    c.rgb = lerp(c.rgb, _LidColor.rgb, lid);
                    c.a = max(c.a, lid);
                }
                return c;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
