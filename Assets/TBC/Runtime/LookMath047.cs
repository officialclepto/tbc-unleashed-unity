using System;

namespace TBC.Preview
{
    // Build 047 city look math. Pure System code so Tools/Checks can test it without Unity.
    public struct Grade047
    {
        public float exposure,contrast,saturation,temperature,tint,bloom;
        public float shadowR,shadowG,shadowB,highlightR,highlightG,highlightB;
    }

    public static class LookMath047
    {
        public static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static float Clamp(float v,float lo,float hi)=>v<lo?lo:v>hi?hi:v;
        public static float Clamp01(float v)=>Clamp(v,0,1);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
        public static float SmoothStep(float edge0,float edge1,float x){
            if(edge1<=edge0)return x>=edge1?1:0;
            float t=Clamp01((x-edge0)/(edge1-edge0));return t*t*(3-2*t);
        }
        public static float Wrap24(float hour){
            if(!Finite(hour))return 12;
            float h=hour%24f;return h<0?h+24f:h;
        }

        // 0 = lamps off, 1 = full night lamps. Lamps warm up before sunset (18:00 on the
        // compressed clock) and switch off after sunrise, instead of snapping at 19:00/06:05.
        public static float LampLevel(float hour,float onStart,float onFull,float offStart,float offEnd){
            float h=Wrap24(hour);
            if(h>=12f)return SmoothStep(onStart,onFull,h);
            return 1f-SmoothStep(offStart,offEnd,h);
        }

        // Linear fade of a light's intensity, frame-rate independent.
        public static float FadeStep(float current,float target,float fullIntensity,float fadeSeconds,float dt){
            if(!Finite(current))current=0;if(!Finite(target))target=0;
            if(!Finite(dt)||dt<=0)return current;
            float rate=fullIntensity/Math.Max(.05f,fadeSeconds);
            float step=rate*Math.Min(dt,.25f);
            if(current<target)return Math.Min(target,current+step);
            return Math.Max(target,current-step);
        }

        // Time-of-day colour grade. day: 0 night..1 day, twilight: 0..1 around the horizon,
        // cloud/wet/snow 0..1, strength scales every deviation from neutral (0 = neutral).
        public static Grade047 Grade(float day,float twilight,float cloud,float wet,float snow,float strength,float nightExposure){
            day=Clamp01(Finite(day)?day:1);twilight=Clamp01(Finite(twilight)?twilight:0);cloud=Clamp01(Finite(cloud)?cloud:0);
            wet=Clamp01(Finite(wet)?wet:0);snow=Clamp01(Finite(snow)?snow:0);
            strength=Clamp(Finite(strength)?strength:1,0,1.5f);nightExposure=Clamp(Finite(nightExposure)?nightExposure:.3f,0,.6f);
            float clear=1f-cloud*.7f;
            var g=new Grade047();
            // Exposure keeps night dark but readable; fresh snow at noon is pulled down so it isn't a white sheet.
            g.exposure=Lerp(nightExposure,.10f,day)+twilight*.06f-snow*day*.14f;
            g.contrast=Lerp(10f,14f,day)-cloud*4f+wet*2f;
            g.saturation=Lerp(-8f,6f-cloud*12f,day)+twilight*6f*clear;
            g.temperature=(Lerp(-12f,3f,day)+13f*twilight*clear)*strength;
            g.tint=2f*twilight*clear*strength;
            g.bloom=Lerp(.46f,.16f,day)+twilight*.06f;
            // Cool shadows at night, warm highlights at golden hour. 1 = neutral channel.
            float cool=(1f-day)*.06f*strength,warm=twilight*clear*.06f*strength;
            g.shadowR=1f-cool*.6f;g.shadowG=1f-cool*.2f;g.shadowB=1f+cool;
            g.highlightR=1f+warm;g.highlightG=1f+warm*.15f;g.highlightB=1f-warm*.8f;
            g.contrast=Lerp(12f,g.contrast,strength);g.saturation=Lerp(0f,g.saturation,strength);
            return g;
        }
    }
}
