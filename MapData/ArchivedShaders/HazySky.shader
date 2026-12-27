Shader "Rawalpindi/HazySky"
{
    Properties { _SunDir ("Sun direction", Vector) = (0,1,0,0) _Day ("Daylight", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _SunDir;
            float _Day;
            struct v2f { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.dir=v.vertex.xyz; return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float3 d=normalize(i.dir);
                float h=saturate(d.y);
                float3 horizon=lerp(float3(.13,.16,.24),float3(.82,.74,.62),_Day);
                float3 zenith=lerp(float3(.025,.04,.10),float3(.32,.55,.78),_Day);
                float3 col=lerp(horizon,zenith,pow(h,.55));
                float s=saturate(dot(d,normalize(_SunDir.xyz)));
                col+=float3(1,.75,.4)*pow(s,128)*.35*_Day;
                col+=float3(1,.85,.6)*smoothstep(.9993,.9998,s)*_Day;
                return fixed4(col,1);
            }
            ENDCG
        }
    }
}
