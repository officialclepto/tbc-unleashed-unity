Shader "TBC/SurveySky"
{
    Properties
    {
        _SkyColor ("Zenith", Color) = (.22,.48,.75,1)
        _HorizonColor ("Horizon", Color) = (.72,.78,.83,1)
        _SunColor ("Sun color", Color) = (1,.85,.62,1)
        _SunDir ("Sun direction", Vector) = (1,.2,0,0)
        _Cloud ("Cloud cover", Range(0,1)) = .1
        _ClearSky ("Owner clear HDRI", 2D) = "black" {}
        _OvercastSky ("Owner overcast HDRI", 2D) = "black" {}
        _CloudDensity ("3D cloud field", 3D) = "" {}
        _PhotoReady ("Imported HDRI", Float) = 0
        _CloudSteps ("March steps", Float) = 0
        _Day ("Daylight", Range(0,1)) = 1
    }
    SubShader
    {
        Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _SkyColor,_HorizonColor,_SunColor,_SunDir;
            float _Cloud,_Day,_PhotoReady,_CloudSteps;
            sampler2D _ClearSky,_OvercastSky;
            sampler3D _CloudDensity;
            float3 Photo(float3 d,float3 s){
                // Latitude-longitude EXRs, upper hemisphere only. Rotate around the vertical
                // to approximately track game time; the dynamic sun remains the light source.
                float yaw=atan2(s.z,s.x);
                float2 uv=float2(frac(.5+atan2(d.z,d.x)/6.2831853-yaw/6.2831853),.5+asin(clamp(d.y,-1,1))/3.14159265);
                float3 clear=tex2D(_ClearSky,uv).rgb,overcast=tex2D(_OvercastSky,uv).rgb;
                float3 photo=lerp(clear,overcast,smoothstep(.15,.85,_Cloud));
                // Compress extreme HDR sun pixels; avoid blowing out the scene and keep night dynamic.
                photo=photo/(1+max(0,max(photo.r,max(photo.g,photo.b)))*.36);
                return photo*.82;
            }
            float Density(float3 p,float height){
                float3 drift=float3(_Time.y*3.8,0,_Time.y*1.4);
                float2 field=tex3Dlod(_CloudDensity,float4((p+drift)*float3(.00078,.00125,.00078),0)).rg;
                float shape=smoothstep(0,.19,height)*smoothstep(0,.24,1-height);
                return saturate((field.r-lerp(.63,.35,_Cloud))*6.7)*shape;
            }
            float4 VolumeCloud(float3 d,float3 s){
                // Atmospheric slab, front-to-back extinction with a second sunward density
                // sample for self-shadowing. Capped distance and samples for mobile.
                float baseHeight=850,topHeight=1750;
                float start=max(0,(baseHeight-_WorldSpaceCameraPos.y)/max(.06,d.y));
                float finish=min(start+6600,(topHeight-_WorldSpaceCameraPos.y)/max(.06,d.y));
                float stride=max(1,(finish-start)/max(1,_CloudSteps));
                float trans=1;float3 color=0;
                [loop] for(int j=0;j<20;j++){
                    if(j>=_CloudSteps||trans<.035)break;
                    float3 p=_WorldSpaceCameraPos+d*(start+(j+.5)*stride);
                    float h=(p.y-baseHeight)/(topHeight-baseHeight);
                    float density=Density(p,h);
                    if(density>.012){
                        float3 toward=p+s*240;
                        float shade=Density(toward,(toward.y-baseHeight)/(topHeight-baseHeight));
                        float lit=saturate(1-shade*.83-density*.31);
                        float forward=pow(saturate(dot(d,s)),9);
                        float3 ambient=lerp(float3(.075,.10,.17),float3(.38,.47,.61),_Day);
                        float3 sunlit=lerp(ambient,float3(1.15,1.12,1.02)*_SunColor.rgb,_Day);
                        float3 scatter=lerp(ambient,sunlit,lit)+_SunColor.rgb*forward*.19*_Day;
                        float op=1-exp(-density*stride*.0033);
                        color+=trans*op*scatter;trans*=1-op;
                    }
                }
                float horizon=smoothstep(.025,.18,d.y);
                return float4(color*horizon,(1-trans)*horizon);
            }
            struct appdata {float4 vertex:POSITION;};
            struct v2f {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
            v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 q=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(q),hash(q+float2(1,0)),f.x),lerp(hash(q+float2(0,1)),hash(q+1),f.x),f.y);}
            half4 frag(v2f i):SV_Target
            {
                float3 d=normalize(i.dir),s=normalize(_SunDir.xyz);
                float h=saturate(d.y);
                float3 sky=lerp(_HorizonColor.rgb,_SkyColor.rgb,pow(h,.58));
                float nearSun=saturate(dot(d,s));
                float glow=pow(nearSun,22)*.28+pow(nearSun,400)*.75;
                float disc=smoothstep(.99970,.99993,nearSun)*step(0,s.y);
                if(_PhotoReady>.5)sky=lerp(sky,Photo(d,s),smoothstep(.015,.18,d.y)*smoothstep(.40,.95,_Day)*.76);
                sky+=_SunColor.rgb*(glow*.65+disc*2.2)*(1-_Cloud*.83)*_Day*(1-_PhotoReady*.64);
                if(_CloudSteps>.5&&d.y>.025){
                    float4 volume=VolumeCloud(d,s);
                    return float4(sky*(1-volume.a)+volume.rgb,1);
                }
                float2 uv=d.xz/max(.15,d.y+.22)*2.3+float2(_Time.y*.012,_Time.y*.004);
                float clouds=noise(uv)*.54+noise(uv*2.02)*.26+noise(uv*4.05)*.13+noise(uv*8.1)*.07;
                float threshold=lerp(.66,.29,_Cloud);
                float opacity=smoothstep(threshold,threshold+.16,clouds)*smoothstep(0,.20,d.y)*saturate(.35+_Cloud*1.5);
                float3 cloudColor=lerp(float3(.12,.15,.21),lerp(float3(.38,.43,.50),_SunColor.rgb*.83,nearSun*.53),_Day);
                float lightEdge=smoothstep(threshold+.03,threshold+.23,clouds);
                float2 sunward=normalize(s.xz+float2(.001,.001))*.12;
                float shadowNoise=noise(uv+sunward)*.54+noise((uv+sunward)*2.02)*.26+noise((uv+sunward)*4.05)*.13;
                float silver=saturate((clouds-shadowNoise)*4);
                cloudColor*=lerp(.70,1.15,saturate(shadowNoise*1.7));
                float3 lit=lerp(float3(.68,.74,.81),_SunColor.rgb,nearSun*.75);
                cloudColor=lerp(cloudColor,lit*_Day,lightEdge*.66);
                sky=lerp(sky,cloudColor+lit*silver*.32*_Day,opacity*.94);
                return float4(sky,1);
            }
            ENDCG
        }
    }
    FallBack Off
}

