Shader "Rawalpindi/Cinematic"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _BloomTex, _CameraDepthNormalsTexture;
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        float4 _MainTex_TexelSize;
        float4x4 _VP, _InvVP, _PrevVP, _View;
        float4 _SunScreen, _SunWorld, _Balance, _Scatter;
        float _Exposure, _Contrast, _Saturation, _Wetness, _Advanced, _Ultra, _Motion, _Focus, _Density;
        float3 WorldPos(float2 uv, float depth)
        {
            #if !defined(UNITY_REVERSED_Z)
                depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
            #endif
            float4 p=mul(_InvVP,float4(uv*2-1,depth,1));
            return p.xyz/p.w;
        }
        float3 Film(float3 x)
        {
            return saturate((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14));
        }
        half4 Extract(v2f_img i):SV_Target
        {
            float3 c=tex2D(_MainTex,i.uv).rgb;
            float l=max(c.r,max(c.g,c.b));
            return float4(c*max(0,l-1)/max(l,.001),1);
        }
        half4 BlurH(v2f_img i):SV_Target
        {
            float2 d=float2(_MainTex_TexelSize.x,0)*1.5;
            float3 c=tex2D(_MainTex,i.uv).rgb*.4;
            c+=(tex2D(_MainTex,i.uv+d).rgb+tex2D(_MainTex,i.uv-d).rgb)*.24;
            c+=(tex2D(_MainTex,i.uv+2*d).rgb+tex2D(_MainTex,i.uv-2*d).rgb)*.06;
            return float4(c,1);
        }
        half4 BlurV(v2f_img i):SV_Target
        {
            float2 d=float2(0,abs(_MainTex_TexelSize.y))*1.5;
            float3 c=tex2D(_MainTex,i.uv).rgb*.4;
            c+=(tex2D(_MainTex,i.uv+d).rgb+tex2D(_MainTex,i.uv-d).rgb)*.24;
            c+=(tex2D(_MainTex,i.uv+2*d).rgb+tex2D(_MainTex,i.uv-2*d).rgb)*.06;
            return float4(c,1);
        }
        half4 Composite(v2f_img i):SV_Target
        {
            float2 uv=i.uv;
            float raw=SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv);
            float eye=LinearEyeDepth(raw);
            float3 c=tex2D(_MainTex,uv).rgb;
            if(_Ultra>.5 && _Focus>0)
            {
                // Shallow depth of field for the exterior camera only.
                float radius=saturate(abs(eye-_Focus)/max(eye,1))*.0025;
                float2 d=abs(_MainTex_TexelSize.xy)*radius*500;
                c=(c*4+tex2D(_MainTex,uv+float2(d.x,d.y)).rgb+
                    tex2D(_MainTex,uv+float2(-d.x,d.y)).rgb+
                    tex2D(_MainTex,uv+float2(d.x,-d.y)).rgb+
                    tex2D(_MainTex,uv-d).rgb)/8;
            }
            float3 world=WorldPos(uv,raw);
            if(_Advanced>.5 && Linear01Depth(raw)<.99)
            {
                // Local depth/normal ambient occlusion, in screen space.
                float depth; float3 normal;
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture,uv),depth,normal);
                float occ=0;
                float2 texel=abs(_MainTex_TexelSize.xy);
                for(int k=0;k<6;k++)
                {
                    float a=k*1.04719755;
                    float2 off=float2(cos(a),sin(a))*texel*clamp(32/max(eye,1),2,7);
                    float other=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv+off,0,0)));
                    occ+=saturate((eye-other-.03)/max(.3,eye*.025));
                }
                c*=1-.32*occ/6;
                // Integrate a height-dependent scattering volume along the view ray.
                float3 viewRay=world-_WorldSpaceCameraPos;
                float rayLength=min(length(viewRay),180);
                float3 rayDir=normalize(viewRay);
                float phase=pow(saturate(dot(rayDir,_SunWorld.xyz)),8);
                float transmittance=1;
                float3 scatter=0;
                for(int v=0;v<6;v++)
                {
                    float3 samplePos=_WorldSpaceCameraPos+rayDir*rayLength*((v+.5)/6);
                    float density=_Density*exp(-max(samplePos.y,0)*.035);
                    float transmission=exp(-density*rayLength/6);
                    float3 illumination=_Scatter.rgb+phase*_Scatter.w*float3(.20,.13,.06);
                    scatter+=transmittance*(1-transmission)*illumination;
                    transmittance*=transmission;
                }
                c=c*transmittance+scatter;
                if(_Ultra>.5 && _Wetness>.15)
                {
                    float3 n=normalize(mul((float3x3)unity_CameraToWorld,normal));
                    if(n.y>.72)
                    {
                        float3 ray=reflect(normalize(world-_WorldSpaceCameraPos),n);
                        float3 start=world+n*.12;
                        for(int s=1;s<=10;s++)
                        {
                            float3 q=start+ray*(s*s*.10);
                            float4 clip=mul(_VP,float4(q,1));
                            if(clip.w<=0) break;
                            float2 u=clip.xy/clip.w*.5+.5;
                            if(any(u<0)||any(u>1)) break;
                            float scene=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(u,0,0)));
                            float rayDepth=-mul(_View,float4(q,1)).z;
                            if(rayDepth>scene && rayDepth-scene<1.2)
                            {
                                float edge=saturate(min(min(u.x,u.y),min(1-u.x,1-u.y))*12);
                                c=lerp(c,tex2Dlod(_MainTex,float4(u,0,0)).rgb,_Wetness*.22*edge); break;
                            }
                        }
                    }
                }
            }
            if(_Advanced>.5 && _SunScreen.z>0 && all(_SunScreen.xy>0) && all(_SunScreen.xy<1))
            {
                // Depth-masked radial sunlight shafts.
                float2 stepUV=(_SunScreen.xy-uv)/12;
                float shaft=0;
                for(int j=1;j<=12;j++)
                    shaft+=step(.995,Linear01Depth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv+stepUV*j,0,0))));
                float falloff=saturate(1-distance(uv,_SunScreen.xy)*1.4);
                c+=float3(1,.82,.58)*shaft/12*falloff*.055;
            }
            if(_Ultra>.5 && _Motion>0 && eye<120)
            {
                // Short camera-motion reprojection blur.
                float4 prev=mul(_PrevVP,float4(world,1));
                if(prev.w>0)
                {
                    float2 delta=clamp(uv-(prev.xy/prev.w*.5+.5),-.012,.012)*_Motion;
                    c=(c+tex2D(_MainTex,uv-delta*.5).rgb+tex2D(_MainTex,uv-delta).rgb)/3;
                }
            }
            c+=tex2D(_BloomTex,uv).rgb*.18;
            c*= _Exposure*_Balance.rgb;
            c=Film(c);
            float l=dot(c,float3(.2126,.7152,.0722));
            c=lerp(l.xxx,c,_Saturation);
            c=(c-.5)*_Contrast+.5;
            return float4(saturate(c),1);
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Extract
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment BlurH
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment BlurV
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Composite
            #pragma target 3.0
            ENDCG
        }
    }
    Fallback Off
}
