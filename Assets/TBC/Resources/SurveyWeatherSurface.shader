Shader "TBC/WeatherSurface"
{
    Properties
    {
        _BaseMap("Base map",2D)="white"{}
        _BaseColor("Base color",Color)=(1,1,1,1)
        _Smoothness("Dry smoothness",Range(0,1))=.25
        _SnowRole("Snow retention",Range(0,1))=.7
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "WeatherForward"
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half _Smoothness; half _SnowRole;
            CBUFFER_END
            float _TBCWet,_TBCSnow;
            float4 _TBCSky,_TBCHorizon;
            struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
            struct Varyings{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;};
            Varyings Vert(Attributes v){
                Varyings o; VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS=p.positionCS;o.world=p.positionWS;o.normal=TransformObjectToWorldNormal(v.normalOS);
                o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.fog=ComputeFogFactor(p.positionCS.z);return o;
            }
            float Hash(float2 v){return frac(sin(dot(v,float2(127.1,311.7)))*43758.5453);}
            float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
            half4 Frag(Varyings i):SV_Target
            {
                float2 p=i.world.xz;float3 n=normalize(i.normal),v=SafeNormalize(GetCameraPositionWS()-i.world);
                float up=saturate(n.y);float patch=Noise(p*.47)*.66+Noise(p*2.4)*.34;
                // Stable world-space patch coverage persists independently of falling precipitation.
                float cover=smoothstep(.48,.73,_TBCSnow*_SnowRole*1.65-patch*.57)*up;
                float wet=saturate(_TBCWet)*(1-cover);
                float puddle=smoothstep(.47,.64,patch+wet*.23)*wet*up;
                float2 cell=floor(p*2.7);float2 delta=frac(p*2.7)-.5;
                float wave=sin(length(delta)*42-_Time.y*12+Hash(cell)*6.28)*exp(-length(delta)*5.0);
                n=normalize(n+float3(wave*.027,0,-wave*.021)*puddle);
                half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                base*=lerp(1,.51,wet);
                float snowGrain=Noise(p*19)*.09+Noise(p*3.6)*.07;
                base=lerp(base,float3(.78,.84,.90)+snowGrain,cover);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 l=normalize(sun.direction);float ndl=saturate(dot(n,l));
                half3 ambient=max(SampleSH(n),half3(.075,.075,.075));
                float3 color=base*(ambient+sun.color*ndl*sun.shadowAttenuation);
                float3 refl=reflect(-v,n);
                float fresnel=pow(1-saturate(dot(n,v)),4);
                float3 sky=lerp(_TBCHorizon.rgb,_TBCSky.rgb,saturate(refl.y));
                float shine=pow(saturate(dot(n,SafeNormalize(v+l))),lerp(16,120,puddle));
                // Environmental sky reflection + camera-dependent sun highlight, not screen-space mirrors.
                color=lerp(color,sky*(.8+wave*.10),puddle*(.13+fresnel*.72));
                color+=sun.color*shine*(.09+wet*.68)*sun.shadowAttenuation*(1-cover);
                color+=cover*pow(saturate(dot(n,SafeNormalize(v+l))),26)*.07;
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack "Universal Render Pipeline/Lit"
}
