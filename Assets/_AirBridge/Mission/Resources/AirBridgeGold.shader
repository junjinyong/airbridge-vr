Shader "AirBridge/Minted Gold"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float3 position : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output
            {
                float4 position : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 view : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Output Vert(Input i)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(i.position);
                o.position = TransformWorldToHClip(world);
                o.view = GetWorldSpaceViewDir(world);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.local = i.position;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float2 p = i.local.xy;
                float r = length(p);
                float angle = atan2(p.x, p.y+.00001);
                float arc = abs(frac(angle*.795775+.5)-.5)*1.256637;
                float edge = r*(cos(arc)+2.05*sin(arc));
                float aa = max(.008,min(.18,fwidth(edge)));
                half star = 1-smoothstep(.505-aa,.505+aa,edge);
                half shine = saturate(dot(normalize(i.normal),half3(.45,.82,-.35))*.42+.64);
                half3 color = lerp(half3(.87,.27,.009),half3(1,.73,.04),shine);
                half ring = 1-smoothstep(.012,.028,abs(r-.555));
                color = lerp(color,half3(.51,.16,.01),ring*.8);
                color = lerp(color,half3(1,.93,.34),star);
                if (r>.595) color = lerp(half3(.72,.22,.004),half3(1,.94,.4),shine);
                if (r>.713) color *= .85+.15*cos(48*angle);
                half gleam = saturate(1-abs(p.x+p.y*.56+dot(normalize(i.view),half3(.94,0,.45)))*4);
                return half4(color+gleam*gleam*half3(.6,.48,.29),1);
            }
            ENDHLSL
        }
    }
}
