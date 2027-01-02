Shader "TBC/Meadow035" {
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass {
            Name "MeadowLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float _TBCWet,_TBCSnow;
            struct Attr {float4 pos:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
            struct Vary {float4 pos:SV_POSITION;float3 world:TEXCOORD0;half4 color:COLOR;half fog:TEXCOORD1;};
            Vary Vert(Attr v){
                Vary o;float3 p=TransformObjectToWorld(v.pos.xyz);
                p.xz+=float2(sin(p.x*.71+p.z*.41+_Time.y*2.1),cos(p.z*.53+_Time.y*1.6))*.055*v.uv.y;
                o.world=p;o.pos=TransformWorldToHClip(p);o.color=v.color;o.fog=ComputeFogFactor(o.pos.z);return o;
            }
            half4 Frag(Vary i):SV_Target{
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 ambient=max(SampleSH(float3(0,1,0)),half3(.09,.11,.06));
                half light=sun.shadowAttenuation*(.35+.65*saturate(sun.direction.y));
                half3 grass=i.color.rgb*(1-_TBCWet*.25);
                grass=lerp(grass,half3(.67,.75,.79),saturate(_TBCSnow*.95));
                half3 rgb=grass*(ambient+sun.color*light*.83);
                return half4(MixFog(rgb,i.fog),1);
            }
            ENDHLSL
        }
    }
}
