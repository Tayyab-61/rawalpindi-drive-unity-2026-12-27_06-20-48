Shader "Rawalpindi/WetReflection"
{
    Properties { _ReflectionTex ("Reflection",2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off ZTest LEqual
        Offset -1,-1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _ReflectionTex;
            float4x4 _ReflectionVP;
            float _Wet;
            struct v2f { float4 pos:SV_POSITION; float4 refl:TEXCOORD0; float3 world:TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
                float4 w=mul(unity_ObjectToWorld,v.vertex);
                o.pos=mul(UNITY_MATRIX_VP,w); o.refl=mul(_ReflectionVP,w); o.world=w.xyz;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 uv=i.refl.xy/i.refl.w*.5+.5;
                float3 view=normalize(_WorldSpaceCameraPos-i.world);
                float fresnel=pow(1-saturate(view.y),3);
                float fade=1-saturate(distance(_WorldSpaceCameraPos,i.world)/90);
                float valid=step(0,i.refl.w)*step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
                // World-space breakup approximates wet patches.
                float patchiness=.65+.35*sin(i.world.x*1.7+sin(i.world.z*.9));
                return float4(tex2D(_ReflectionTex,uv).rgb,
                    _Wet*valid*fade*patchiness*(.08+.5*fresnel));
            }
            ENDCG
        }
    }
    Fallback Off
}
