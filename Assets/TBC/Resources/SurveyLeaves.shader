Shader "TBC/SurveyLeaves"
{
    Properties { _Leaves ("Leaf clusters", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Leaves); SAMPLER(sampler_Leaves);
        float _TBCWet, _TBCSnow, _TBCNight;
        struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; };
        struct Output { float4 clipPos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; half fog:TEXCOORD2; };
        Output Vert(Input v)
        {
            Output o;
            o.world=TransformObjectToWorld(v.pos.xyz);
            float phase=dot(o.world.xz,float2(.11,.14))+_Time.y*(1.45+_TBCWet);
            o.world.xz+=float2(sin(phase),.52*cos(phase*1.37))*v.uv.y*(.085+.12*_TBCWet);
            o.clipPos=TransformWorldToHClip(o.world);
            o.uv=v.uv;o.fog=ComputeFogFactor(o.clipPos.z);return o;
        }
        half4 Mask(Output i)
        {
            half4 leaf=SAMPLE_TEXTURE2D(_Leaves,sampler_Leaves,i.uv);
            clip(leaf.a-.41);
            return leaf;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            half4 Frag(Output i):SV_Target
            {
                half4 sampleLeaf=Mask(i);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 viewDir=GetWorldSpaceNormalizeViewDir(i.world);
                float back=pow(saturate(dot(-viewDir,sun.direction)),3);
                float tint=.5+.5*sin(dot(i.world.xz,float2(.31,.16)));
                float3 albedo=lerp(float3(.037,.115,.038),float3(.145,.232,.033),tint);
                float luma=sampleLeaf.r;
                albedo*=.44+1.08*luma;
                albedo=lerp(albedo,float3(.74,.82,.85),smoothstep(.43,.79,_TBCSnow*(luma*.68+i.uv.y*.58)));
                float3 color=albedo*((.35-.25*_TBCNight)+sun.color*sun.shadowAttenuation*(.37+.47*i.uv.y+.53*back));
                return half4(MixFog(color,i.fog),saturate((sampleLeaf.a-.4)*3));
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Offset 1, 1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Shadow
            half4 Shadow(Output i):SV_Target { Mask(i);return 0; }
            ENDHLSL
        }
    }
}
