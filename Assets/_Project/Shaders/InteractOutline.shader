// White pulsing border around things the player can interact with (URP, Quest, single-pass instanced stereo safe).
// Inverted hull: the back faces of the mesh, pushed out along the normal in WORLD units (so non-uniformly
// scaled rocks get an even border), drawn behind the object -> only the rim shows.
Shader "GrowingUp/InteractOutline"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Width ("Border Width (m)", Float) = 0.008
        _Period ("Pulse Period (s)", Float) = 1
        _MinAlpha ("Pulse Min Alpha", Range(0, 1)) = 0.15
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Width, _Period, _MinAlpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = normalize(TransformObjectToWorldNormal(v.normalOS));
                ws += n * _Width;
                o.positionCS = TransformWorldToHClip(ws);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // slow pulse: one full fade in/out every _Period seconds
                float k = 0.5 - 0.5 * cos(_Time.y * 6.2831853 / max(0.05, _Period));
                return half4(_Color.rgb, _Color.a * lerp(_MinAlpha, 1.0, k));
            }
            ENDHLSL
        }
    }
}
