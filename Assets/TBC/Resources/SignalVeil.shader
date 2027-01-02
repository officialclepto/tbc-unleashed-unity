Shader "TBC/SignalVeil"
{
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 pos:SV_POSITION; float3 world:TEXCOORD0; };
            Varyings Vert(float4 vertex:POSITION){
                Varyings o;o.world=TransformObjectToWorld(vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);return o;
            }
            half4 Frag(Varyings i):SV_Target {
                float h=i.world.y;
                float t=_Time.y;
                float sweep=pow(saturate(.5+.5*cos(h*2.25-t*3)),8);
                float haze=.6+.4*sin(dot(i.world.xz,float2(.9,.5))+t);
                float strength=(1-smoothstep(3,17,h))*(.11+.14*haze+.2*sweep);
                float shore=1-smoothstep(.08,.55,h);
                return half4(.035+.4*shore,.54+.32*sweep,1.35,saturate(strength+.5*shore));
            }
            ENDHLSL
        }
    }
}
