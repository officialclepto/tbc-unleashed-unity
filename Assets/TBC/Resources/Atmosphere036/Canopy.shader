Shader "TBC/Atmosphere036/Canopy"
{
    Properties { _BaseMap("Leaf cluster RGBA",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) _Cutoff("Alpha cutout",Range(0,1))=.42 }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
        Cull Off ZWrite On
        Pass {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST,_BaseColor; float _Cutoff;
            CBUFFER_END
            float _TBCSnow,_TBCWet;
            struct A {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;UNITY_VERTEX_INPUT_INSTANCE_ID};
            V vert(A i){V o;UNITY_SETUP_INSTANCE_ID(i);UNITY_TRANSFER_INSTANCE_ID(i,o);float3 p=TransformObjectToWorld(i.p.xyz);
                float wind=sin(p.x*.35+p.z*.23+_Time.y*1.5)+.35*sin(p.z*.8-_Time.y*2.3);
                p.xz+=float2(.045,.028)*wind*saturate(i.p.y*.33);
                o.world=p;o.pos=TransformWorldToHClip(p);o.normal=TransformObjectToWorldNormal(i.n);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.fog=ComputeFogFactor(o.pos.z);return o;}
            half4 frag(V i):SV_Target{UNITY_SETUP_INSTANCE_ID(i);
                half4 leaf=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor;clip(leaf.a-_Cutoff);
                half3 n=normalize(i.normal);Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half wrap=.28+.72*abs(dot(n,sun.direction));
                half3 col=leaf.rgb*(SampleSH(half3(0,1,0))*.64+sun.color*wrap*lerp(.45,1,sun.shadowAttenuation));
                col=lerp(col,col*.79,saturate(_TBCWet));col=lerp(col,half3(.59,.67,.73),_TBCSnow*.58*saturate(n.y));
                return half4(MixFog(col,i.fog),1);}
            ENDHLSL
        }
        Pass {
            Name "ShadowCaster"
            Tags {"LightMode"="ShadowCaster"}
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST,_BaseColor;float _Cutoff;
            CBUFFER_END
            float3 _LightDirection,_LightPosition;
            struct A {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            V shadowVert(A i){V o;UNITY_SETUP_INSTANCE_ID(i);UNITY_TRANSFER_INSTANCE_ID(i,o);
                float3 p=TransformObjectToWorld(i.p.xyz);
                float wind=sin(p.x*.35+p.z*.23+_Time.y*1.5)+.35*sin(p.z*.8-_Time.y*2.3);
                p.xz+=float2(.045,.028)*wind*saturate(i.p.y*.33);
                float3 n=TransformObjectToWorldNormal(i.n);
                float3 lightDir=_LightDirection;
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    lightDir=normalize(_LightPosition-p);
                #endif
                o.pos=TransformWorldToHClip(ApplyShadowBias(p,n,lightDir));
                #if UNITY_REVERSED_Z
                    o.pos.z=min(o.pos.z,UNITY_NEAR_CLIP_VALUE*o.pos.w);
                #else
                    o.pos.z=max(o.pos.z,UNITY_NEAR_CLIP_VALUE*o.pos.w);
                #endif
                o.uv=TRANSFORM_TEX(i.uv,_BaseMap);return o;}
            half4 shadowFrag(V i):SV_Target {UNITY_SETUP_INSTANCE_ID(i);clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a*_BaseColor.a-_Cutoff);return 0;}
            ENDHLSL
        }
    }
    FallBack Off
}
