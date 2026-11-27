Shader "AirBridge/Landing Zone"
{
    Properties
    {
        _Tint ("Marker tint", Color) = (0.44, 1, 0.62, 1)
        _Radius ("Landing radius in metres", Float) = 3.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Radius;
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
                float2 metres : TEXCOORD0;
                half top : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                // The mission measures horizontal distance even on a tilted landing site.
                output.metres = world.xz - TransformObjectToWorld(float3(0, 0.5, 0)).xz;
                output.top = input.normalOS.y;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.top - 0.5);
                float r = length(input.metres);
                float aa = max(fwidth(r), 0.005);
                float edge = abs(r - _Radius);
                float ring = 1 - smoothstep(0.045, 0.045 + aa, edge);
                float halo = 1 - smoothstep(0.04, 0.21 + aa, edge);
                float disc = 1 - smoothstep(_Radius - aa, _Radius + aa, r);
                float axis = min(abs(input.metres.x), abs(input.metres.y));
                float ticks = (1 - smoothstep(0.045, 0.045 + aa, axis))
                           * smoothstep(_Radius - 0.52, _Radius - 0.49 + aa, r) * disc;
                float mark = max(ticks, ring);
                return half4(lerp(_Tint.rgb, half3(0.72, 1, 0.78), mark * 0.45),
                             _Tint.a * saturate(0.12 * disc + 0.2 * halo + 0.66 * mark));
            }
            ENDHLSL
        }
    }
}
