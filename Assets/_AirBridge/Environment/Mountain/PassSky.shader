Shader "AirBridge/Pass Sky"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Sky panorama", 2D) = "grey" {}
        _Tint("Clear tint", Color) = (.5,.5,.5,1)
        _Exposure("Clear exposure", Float) = .84
        _Rotation("Sky rotation", Float) = 0
        _Storm("Pass rain", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _MainTex_HDR, _Tint;
            half _Exposure, _Rotation, _Storm;
            struct App { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vary { float4 position:SV_POSITION; float3 direction:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Vary vert(App v)
            {
                Vary o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float angle = radians(_Rotation);
                float s, c; sincos(angle,s,c);
                float3 p = float3(c*v.vertex.x-s*v.vertex.z,v.vertex.y,s*v.vertex.x+c*v.vertex.z);
                o.position = UnityObjectToClipPos(float4(p,1));
                o.direction = v.vertex.xyz;
                return o;
            }
            half4 frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 dir=normalize(i.direction);
                float2 uv=float2(.5-atan2(dir.z,dir.x)/(2*UNITY_PI),1-acos(clamp(dir.y,-1,1))/UNITY_PI);
                // Adjacent pixels across the panorama seam are neighbours in longitude.
                // An unwrapped derivative selects the 1x1 mip and draws a dotted meridian in the sky.
                float2 dx=ddx(uv), dy=ddy(uv);
                dx.x-=round(dx.x); dy.x-=round(dy.x);
                half3 clear=DecodeHDR(tex2Dgrad(_MainTex,uv,dx,dy),_MainTex_HDR)*_Tint.rgb*unity_ColorSpaceDouble.rgb*_Exposure;
                half cloud=saturate(dot(clear,half3(.23,.63,.14)));
                half3 overcast=lerp(half3(.19,.235,.27),half3(.32,.375,.40),saturate(dir.y*1.6));
                overcast*=.72h+.44h*cloud;
                return half4(lerp(clear,overcast,_Storm),1);
            }
            ENDCG
        }
    }
}
