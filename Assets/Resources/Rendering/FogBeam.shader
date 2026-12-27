Shader "Rawalpindi/FogBeam"
{
    Properties { _Strength ("Scattering strength",Float) = .1 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Blend SrcAlpha One
        Cull Front
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float _Strength;
            struct v2f
            {
                float4 pos:SV_POSITION;
                float4 screen:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float3 view:TEXCOORD2;
                float2 fade:TEXCOORD3;
            };
            v2f vert(appdata_full v)
            {
                v2f o;
                float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.screen=ComputeScreenPos(o.pos);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.view=_WorldSpaceCameraPos-world;
                o.fade=float2(v.texcoord.x,-UnityObjectToViewPos(v.vertex).z);
                return o;
            }
            half4 frag(v2f i):SV_Target
            {
                float depth=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen)));
                float soft=saturate((depth-i.fade.y)*.6);
                float facing=abs(dot(normalize(i.normal),normalize(i.view)));
                float along=saturate(i.fade.x);
                float alpha=pow(facing,1.5)*smoothstep(0,.08,along)*(1-smoothstep(.2,1,along))*soft;
                return float4(1,.86,.60,alpha*_Strength);
            }
            ENDCG
        }
    }
    Fallback Off
}
