Shader "TBC/SurveySky"
{
    Properties
    {
        _SkyColor ("Zenith", Color) = (.22,.48,.75,1)
        _HorizonColor ("Horizon", Color) = (.72,.78,.83,1)
        _SunColor ("Sun color", Color) = (1,.85,.62,1)
        _SunDir ("Sun direction", Vector) = (1,.2,0,0)
        _Cloud ("Cloud cover", Range(0,1)) = .1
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
            float _Cloud,_Day;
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
                sky+=_SunColor.rgb*(glow*.65+disc*2.2)*(1-_Cloud*.83)*_Day;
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

