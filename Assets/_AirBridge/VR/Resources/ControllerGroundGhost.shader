Shader "AirBridge/Controller Ground Ghost"
{
    Properties
    {
        _Map ("Touch texture", 2D) = "white" {}
        _Cue ("Requested control", Vector) = (0,0,0,0)
        _DepthTest ("Depth comparison", Float) = 3
        _DepthWrite ("Depth write", Float) = 0
        _Channels ("Color channels", Float) = 0
        _ClearDepth ("Move masked depth to far plane", Float) = 0
        _Compare ("Stencil comparison", Float) = 3
        _Pass ("Stencil operation", Float) = 0
        _Read ("Read bits", Float) = 1
        _Write ("Write bits", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            ZTest [_DepthTest] ZWrite [_DepthWrite] ColorMask [_Channels]
            Stencil
            {
                Ref 1 ReadMask [_Read] WriteMask [_Write]
                Comp [_Compare] Pass [_Pass]
            }
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Map);
            SAMPLER(sampler_Map);
            CBUFFER_START(UnityPerMaterial)
                float4 _Cue;
                float _ClearDepth;
                float _Channels;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                if (_ClearDepth > .5)
                    output.positionCS.z = UNITY_RAW_FAR_CLIP_VALUE * output.positionCS.w;
                output.uv = input.uv;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                if (_Channels == 0) return 0;
                half3 shell = SAMPLE_TEXTURE2D(_Map,sampler_Map,input.uv).rgb;
                float radius = distance(input.positionWS, _Cue.xyz);
                half mark = _Cue.w * (1 - smoothstep(.011, .015, radius));
                return half4(lerp(half3(.08,.14,.17) + shell * (.62 + .30 * input.normalWS.y), half3(1,.35,.025), mark),.40);
            }
            ENDHLSL
        }
    }
}
