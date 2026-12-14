Shader "AirBridge/Rescue Pickup Outline"
{
    Properties
    {
        [HideInInspector] _OutlineTint ("Color", Color) = (1, .52, .045, 1)
        [HideInInspector] _OutlineWidth ("Pixels", Float) = 2
        [HideInInspector] _OutlineCenter ("Mesh center", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-5" "RenderType"="Transparent" }
        Pass
        {
            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineCenter;
                half4 _OutlineTint;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float4 pos = TransformObjectToHClip(input.positionOS);
                float4 center = TransformObjectToHClip(_OutlineCenter.xyz);
                // Expand around the projected center so split normals do not leave gaps at hard edges.
                float2 screen = _ScaledScreenParams.xy;
                float2 radial = (pos.xy * center.w - center.xy * pos.w) * screen;
                float2 direction = radial * rsqrt(max(dot(radial, radial), 1e-8));
                pos.xy += direction * (2.0 * _OutlineWidth / screen) * pos.w;
                output.positionCS = pos;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return _OutlineTint;
            }
            ENDHLSL
        }
    }
}
