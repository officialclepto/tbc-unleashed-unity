Shader "TBC/SurveyRiver"
{
    Properties
    {
        _Current ("Current noise", 2D) = "gray" {}
        _RiverColor ("Water color", Color) = (.08,.27,.36,1)
        _SkyColor ("Sky reflected tint", Color) = (.50,.68,.83,1)
        _HorizonColor ("Horizon tint", Color) = (.75,.75,.70,1)
        _Weather ("Storm strength", Range(0,1)) = 0
        _SunStrength ("Sun strength", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "RiverForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _RiverColor, _SkyColor, _HorizonColor;
                float _Weather, _SunStrength;
            CBUFFER_END
            TEXTURE2D(_Current); SAMPLER(sampler_Current);
            TEXTURECUBE(_TBCCapture); SAMPLER(sampler_TBCCapture);
            float _TBCHasCapture, _TBCNight;
            struct Attributes { float4 positionOS : POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; half fog : TEXCOORD1; float bank:TEXCOORD2; };
            Varyings Vert(Attributes i)
            {
                Varyings o; o.world=TransformObjectToWorld(i.positionOS.xyz);
                o.bank=i.uv.y<-.5 ? i.uv.x : 30;
                float2 p=o.world.xz;
                float swell=.5+.26*sin(dot(p,float2(.11,.17))+_Time.y*1.12)+.24*sin(dot(p,float2(-.18,.12))-_Time.y*.85);
                if(i.uv.y<-.5)o.world.y+=smoothstep(0,9,o.bank)*swell*lerp(.16,.37,_Weather);
                o.positionCS=TransformWorldToHClip(o.world); o.fog=ComputeFogFactor(o.positionCS.z); return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=i.world.xz;
                float t=_Time.y;
                // Directional swells plus three traveling capillary waves: analytic normal, no large textures.
                float2 d1=normalize(float2(.85,.52)),d2=normalize(float2(-.36,.93)),d3=normalize(float2(.20,-.98));
                float a=dot(p,d1)*.55+t*.9, b=dot(p,d2)*1.27-t*1.7, c=dot(p,d3)*3.4+t*2.9;
                float2 slope=.10*cos(a)*d1+.13*cos(b)*d2+.065*cos(c)*d3;
                slope+=.035*cos(dot(p,float2(5.2,3.1))-t*3.8)*float2(.85,.5);
                float fine=SAMPLE_TEXTURE2D(_Current,sampler_Current,p*float2(.11,.21)+t*float2(.018,.095)).r-.5;
                float flow=SAMPLE_TEXTURE2D(_Current,sampler_Current,p*.043+t*float2(-.019,.029)).r-.5;
                slope+=float2(fine,flow)*.24;
                slope*=lerp(.72,2.25,_Weather);
                float3 N=normalize(float3(-slope.x,1,-slope.y));
                float3 V=normalize(GetCameraPositionWS()-i.world);
                Light mainLight=GetMainLight();
                float3 L=normalize(mainLight.direction);
                float3 H=normalize(V+L+float3(0,.0001,0));
                float fresnel=.025+.975*pow(1-saturate(dot(N,V)),5);
                float3 R=reflect(-V,N);
                float3 sky=lerp(_HorizonColor.rgb,_SkyColor.rgb,saturate(R.y));
                if(_TBCHasCapture>.5){
                    float3 captured=SAMPLE_TEXTURECUBE_LOD(_TBCCapture,sampler_TBCCapture,R,1.4+_Weather).rgb;
                    sky=lerp(sky,captured,.63);
                }
                float3 water=_RiverColor.rgb*(.74+.16*sin(a)+.09*sin(b+c));
                water*=lerp(1,.24,_TBCNight);
                float bank=1-smoothstep(0,9,i.bank);
                water=lerp(water,float3(.055,.34,.30)*(.52+flow*.23)*(1-.74*_TBCNight),bank*.75);
                float spread=lerp(90,38,_Weather);
                float spec=pow(saturate(dot(N,H)),spread)*step(0,L.y)*_SunStrength;
                float broad=pow(saturate(dot(N,H)),13)*.18*step(0,L.y)*_SunStrength;
                // Specular highlights use actual scene sun direction/color and the viewer, not a painted streak.
                float3 color=lerp(water,sky,fresnel)+mainLight.color*(spec*1.4+broad);
                color+=saturate((abs(slope.x)+abs(slope.y)-.31)*2.4)*_Weather*.075;
                float runup=.84+.38*sin(t*1.7+p.y*.83+flow*4)+flow+.4*fine;
                float wash=(1-smoothstep(runup,runup+.45,i.bank))*saturate(.55+fine*1.8+flow);
                color=lerp(color,_HorizonColor.rgb, wash*.76);
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
