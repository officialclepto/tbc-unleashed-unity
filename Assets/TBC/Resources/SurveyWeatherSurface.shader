Shader "TBC/WeatherSurface"
{
    Properties
    {
        _BaseMap("Color RGB, roughness A",2D)="white"{}
        _Relief("Normal XY, occlusion, height",2D)="gray"{}
        _BumpMap("Imported normal",2D)="bump"{}
        _MetallicGlossMap("Imported metallic and gloss",2D)="white"{}
        _OcclusionMap("Imported occlusion",2D)="white"{}
        _BaseColor("Tint",Color)=(1,1,1,1)
        _Smoothness("Dry smoothness",Range(0,1))=.25
        _SnowRole("Snow retention",Range(0,1))=.7
        _SurfaceType("Ground, road, masonry, glazing, paint, equipment, grass",Float)=0
        _SourceMode("Fallback, baked, supplied, equipment",Float)=0
        _BumpScale("Normal strength",Float)=1
        _Metallic("Metallic",Float)=0
        _HasMask("Gloss map",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "WeatherForward"
            Tags {"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);
            TEXTURECUBE(_TBCCapture); SAMPLER(sampler_TBCCapture);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Smoothness, _SnowRole, _SurfaceType, _SourceMode, _BumpScale, _Metallic, _HasMask;
            CBUFFER_END
            float _TBCWet,_TBCSnow,_TBCNight,_TBCHasCapture,_TBCHigh;
            float4 _TBCSky,_TBCHorizon;
            struct Attributes{
                float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;
                float2 uv:TEXCOORD0;float2 lane:TEXCOORD1;
            };
            struct Varyings{
                float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2;half fog:TEXCOORD3;half4 tangent:TEXCOORD4;
                float2 lane:TEXCOORD5;half3 vertexLight:TEXCOORD6;
            };
            Varyings Vert(Attributes v){
                Varyings o; VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS=p.positionCS;o.world=p.positionWS;o.normal=TransformObjectToWorldNormal(v.normalOS);
                o.tangent=half4(TransformObjectToWorldDir(v.tangentOS.xyz),v.tangentOS.w*GetOddNegativeScale());
                o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.fog=ComputeFogFactor(p.positionCS.z);o.lane=v.lane;
                o.vertexLight=VertexLighting(p.positionWS,o.normal);return o;
            }
            float CellHash(float2 p){
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);
            }
            float Noise(float2 p){
                float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(CellHash(i),CellHash(i+float2(1,0)),f.x),lerp(CellHash(i+float2(0,1)),CellHash(i+1),f.x),f.y);
            }
            // Dielectric GGX with Schlick Fresnel and Smith visibility. Use float for the low-roughness peak.
            float3 ShadeLamp(Light lamp,float3 n,float3 v,float3 diffuse,float3 f0,float rough){
                float3 l=lamp.direction;float nl=saturate(dot(n,l)),nv=max(.04,saturate(dot(n,v)));
                float3 h=SafeNormalize(l+v);float nh=saturate(dot(n,h)),vh=saturate(dot(v,h));
                float a2=rough*rough*rough*rough,denom=nh*nh*(a2-1)+1;
                float D=a2/max(.000012,3.141593*denom*denom);
                float k=(rough+1)*(rough+1)*.125;
                float vis=.25/max(.001,lerp(nv,1.0,k)*lerp(nl,1.0,k));
                float3 F=f0+(1-f0)*pow(1-vh,5.0);
                float3 brdf=(1-F)*diffuse+min(7.0,D*vis)*F;
                return brdf*lamp.color*nl*lamp.distanceAttenuation*lamp.shadowAttenuation;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 p=i.world.xz;
                float3 n=SafeNormalize(i.normal),v=SafeNormalize(GetCameraPositionWS()-i.world);
                float up=saturate(n.y),face=1-up;
                float2 uv=i.uv;
                bool road=abs(_SurfaceType-1)<.25, glass=abs(_SurfaceType-3)<.25;
                // Continuous aggregate across all road triangles, including the junction fans.
                bool equipment=abs(_SurfaceType-5)<.25,grass=abs(_SurfaceType-6)<.25;
                if(road&&up>.9)uv=p*.217;
                if(grass&&up>.90)uv=p*.164;
                if(road||grass){
                    // Low-frequency warp breaks up tiled cracks without moving painted lines.
                    uv+=float2(Noise(p*.084),Noise(p*.065+31))*.16;
                }
                half4 baseSample=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv);
                float3 albedo=baseSample.rgb*_BaseColor.rgb;
                float3 t=SafeNormalize(i.tangent.xyz),b=cross(n,t)*i.tangent.w;
                if((road||grass)&&up>.9){t=float3(1,0,0);b=float3(0,0,1);}
                float rough=1-_Smoothness,ao=1,height=.5,metal=_Metallic;
                float2 normalXY=0;
                if(_SourceMode>.5&&_SourceMode<1.5){
                    half4 details=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,uv);
                    normalXY=(details.xy*2-1)*_BumpScale;ao=details.b;height=details.a;
                    rough=lerp(rough,baseSample.a,.75);
                }else if(_SourceMode>2.5){
                    half4 gun=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,uv);
                    normalXY=(gun.xy*2-1)*_BumpScale;
                    metal=gun.b;rough=1-gun.a;
                }else if(_SourceMode>1.5){
                    normalXY=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,uv),_BumpScale).xy;
                    half4 mask=SAMPLE_TEXTURE2D(_MetallicGlossMap,sampler_MetallicGlossMap,uv);
                    rough=1-_Smoothness*lerp(1,mask.a,_HasMask);metal=lerp(metal,mask.r,_HasMask);
                    ao=SAMPLE_TEXTURE2D(_OcclusionMap,sampler_OcclusionMap,uv).g;
                }
                float variation=Noise(p*.074+i.world.y*.065);
                // Fine aggregate only near the camera and only where pixel footprint resolves it.
                // No extra texture lookup, no terrain geometry or owner material changes.
                if(road&&_TBCHigh>.5){
                    float2 grainUV=p*36;
                    float pixel=max(length(ddx(grainUV)),length(ddy(grainUV)));
                    float detail=(1-smoothstep(.38,1.2,pixel))*(1-smoothstep(8,25,distance(GetCameraPositionWS(),i.world)));
                    float grit=CellHash(floor(grainUV));
                    albedo*=lerp(1,lerp(.82,1.17,grit),detail);
                    rough=saturate(rough+(.5-grit)*.12*detail);
                }
                if(!equipment)albedo*=.91+variation*.18;
                if(abs(_SurfaceType-2)<.25){
                    // World-space weathering on masonry/wood, independent of repeating texture UVs.
                    float vertical=Noise(float2(p.x+p.y*.37,i.world.y*.14));
                    float grain=Noise(float2((p.x+p.y)*1.8,i.world.y*8.0));
                    float damp=1-smoothstep(.15,.95,i.world.y);
                    albedo*=lerp(.71,1.16,variation)*lerp(.70,1,damp>0?1-damp:1);
                    albedo*=lerp(.85,1.08,vertical*.72+grain*.28);
                    rough=saturate(rough+.13*(1-grain));
                }
                if(grass&&_TBCHigh>.5){
                    // A distant secondary octave helps conceal the repeating dry patches.
                    float2 secondary=uv*.379+float2(.31,.17);
                    half3 macro=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,secondary).rgb*_BaseColor.rgb;
                    albedo=lerp(albedo,macro,.15+.21*variation);
                    albedo*=lerp(float3(.86,1,.81),float3(1.13,1.01,.95),variation);
                }
                // Restore vegetation hue independently of the imported dry olive photograph.
                if(grass){
                    float l=dot(baseSample.rgb,float3(.2126,.7152,.0722));
                    float3 green=lerp(float3(.085,.19,.042),float3(.34,.47,.12),saturate(l*1.55+.15*variation));
                    albedo=lerp(albedo,green,.76);
                }
                // Lane-distance attributes follow the local direction of each GIS strip.
                float wheel=0;
                if(road&&i.lane.y>0){
                    float distanceFromMid=abs(i.lane.x);
                    float tire=min(abs(distanceFromMid-.76),abs(distanceFromMid-2.34));
                    wheel=1-smoothstep(.05,.33,tire);
                    wheel*=smoothstep(2.45,3.15,i.lane.y);
                    float shoulder=smoothstep(.0,.44,i.lane.y-distanceFromMid);
                    albedo*=lerp(.67,1,shoulder)*(1-wheel*.15);
                    rough-=wheel*.12;
                }
                if(abs(_SurfaceType-4)<.25){
                    float chip=Noise(p*10.0)*.7+variation*.3;
                    albedo*=lerp(.25,1,smoothstep(.21,.52,chip));
                }
                float patchValue=Noise(p*.47)*.66+Noise(p*2.4)*.34;
                float cover=equipment?0:smoothstep(.38,.73,_TBCSnow*_SnowRole*1.68-patchValue*.54)*up;
                cover*=1-wheel*.62;
                float wet=equipment?0:saturate(_TBCWet)*(1-cover);
                float puddle=smoothstep(.47,.69,patchValue+wet*.24-height*.10)*wet*up*(1-wheel*.2);
                // Grass absorbs rain rather than turning into a continuous gray mirror.
                if(grass)puddle*=.12;
                float wave=0;
                if(puddle>.025&&_TBCHigh>.5){
                    float2 cell=floor(p*2.7);
                    float2 delta=frac(p*2.7)-.5;
                    float radius=length(delta);
                    float pulse=frac(_Time.y*1.6+CellHash(cell));
                    wave=sin((radius-pulse*.39)*64)*saturate(1-abs(radius-pulse*.39)*12)*(1-pulse);
                    normalXY+=delta*wave*.28;
                }
                n=SafeNormalize(n+(t*normalXY.x+b*normalXY.y)*(1-.80*puddle)*(1-.82*cover));
                albedo*=1-wet*.46;
                float snowGrain=0;
                if(cover>.01)snowGrain=Noise(p*18)*.085+Noise(p*3.4)*.061;
                albedo=lerp(albedo,float3(.70,.77,.86)+snowGrain,cover);
                rough=clamp(lerp(lerp(rough,rough*.63,wet),.16,puddle)+cover*.47,.14,.97);
                if(grass)rough=max(rough,.68);
                // Camera-distance limited microtexture, independent of repeating base maps.
                float nearDetail=1-smoothstep(9,35,length(GetCameraPositionWS()-i.world));
                if(_TBCHigh>.5&&!equipment&&nearDetail>.02){
                    float grit=Noise(i.world.xz*22+i.world.y*17);
                    float micro=Noise(i.world.xz*53+i.world.y*41);
                    albedo*=1+nearDetail*(grit-.5)*.18;
                    rough=saturate(rough+nearDetail*(micro-.5)*.11);
                }
                float3 refl=reflect(-v,n);
                float3 sky=lerp(_TBCHorizon.rgb,_TBCSky.rgb,saturate(refl.y));
                if(road&&puddle>.05){
                    // Narrow reflected pools around wet lane shoulders under city lights.
                    float streak=pow(saturate(1-abs(abs(i.lane.x)-i.lane.y*.80)*.82),4);
                    float breakup=Noise(p*float2(.8,1.6)+wave*.2);
                    sky+=float3(.69,.34,.12)*streak*breakup*_TBCNight*step(1,i.lane.y);
                }
                float3 emission=0;
                if(glass){
                    float2 front=float2(i.world.x*abs(n.z)+i.world.z*abs(n.x),i.world.y);
                    float2 cell=floor(front/float2(2.24,2.7));
                    float selector=CellHash(cell);
                    float blinds=smoothstep(.33,.40,frac((front.y+v.y*.22)*9.6));
                    float room=step(.43,selector)*smoothstep(.18,.84,_TBCNight);
                    // Faux interior depth: dark curtain edge, horizontal blinds and warm room ceiling.
                    float2 pane=frac(front/float2(2.24,2.7)+v.xy*.065);
                    float curtains=smoothstep(.03,.15,pane.x)*smoothstep(.03,.14,1-pane.x);
                    float ceiling=smoothstep(.20,.98,pane.y);
                    float glow=(.34+.51*curtains+.20*blinds+.28*ceiling);
                    emission=lerp(float3(1.0,.37,.09),float3(1,.84,.59),selector)*room*glow*face*2.75;
                    albedo*=.35;rough=.17;metal=.12;
                }
                float3 f0=lerp(float3(.04,.04,.04),albedo,metal);
                float3 diffuse=albedo*(1-metal);
                float3 ambient=max(SampleSH(n),half3(.045,.05,.068));
                float3 color=diffuse*(ambient*ao+i.vertexLight)+emission;
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                color+=ShadeLamp(sun,n,v,diffuse,f0,rough);
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData=(InputData)0;
                    inputData.positionWS=i.world;inputData.normalWS=n;inputData.viewDirectionWS=v;
                    inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp=GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1));
                        color+=ShadeLamp(lamp,n,v,diffuse,f0,rough);
                    LIGHT_LOOP_END
                #endif
                float fresnel=pow(1-saturate(dot(n,v)),4);
                float shine=equipment?(.08+.42*metal)*(1-rough):glass?.53:puddle*.77+wet*.115;
                if(equipment)color+=albedo*(.11+.18*metal)+f0*.18;
                if(_TBCHasCapture>.5&&shine>.04){
                    float3 scene=SAMPLE_TEXTURECUBE_LOD(_TBCCapture,sampler_TBCCapture,refl,rough*4.0).rgb;
                    sky=lerp(sky,scene,.83);
                }
                color=lerp(color,sky,shine*(.14+fresnel*.77));
                // The land is one city-sized cube: vertex fog was clamped at distant corners,
                // causing the entire visible lawn to inherit gray horizon fog. Compute per pixel.
                half fog=ComputeFogFactor(TransformWorldToHClip(i.world).z);
                return half4(MixFog(color,fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack "Universal Render Pipeline/Lit"
}
