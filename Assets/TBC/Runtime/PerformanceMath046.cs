using System;

namespace TBC.Preview
{
    // Build 046 motion math. Engine independent on purpose (no UnityEngine types),
    // so Tools/Checks can test it deterministically. Everything is bounded and
    // rejects non-finite input: a bad frame can never produce a wild pose.
    public static class PerformanceMath046
    {
        public const float Gravity=9.81f;
        public const float MinLeanSpeed=.6f;
        public static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static float Clamp(float v,float lo,float hi)=>v<lo?lo:v>hi?hi:v;
        public static float Clamp01(float v)=>Clamp(v,0,1);

        // Frame-rate independent exponential approach toward target.
        public static float Damp(float current,float target,float rate,float dt){
            if(!Finite(current))current=0;
            if(!Finite(target)||!Finite(dt)||dt<=0)return current;
            dt=Clamp(dt,0,.1f);
            return target+(current-target)*(float)Math.Exp(-Clamp(rate,0,60)*dt);
        }

        // Signed shortest difference between two headings in degrees, in [-180, 180].
        public static float DeltaAngle(float from,float to){
            if(!Finite(from)||!Finite(to))return 0;
            float d=(to-from)%360f;
            if(d>180f)d-=360f;
            if(d<-180f)d+=360f;
            return d;
        }

        // Runner's bank into a turn: atan(v * omega / g), softened to 35% of the physical
        // angle (a full physical bank reads as falling over on a phone screen), faded in
        // from walking to running pace and hard-clamped. Positive = leaning into a right turn.
        public static float TurnLean(float yawRateDeg,float speed,float maxLean){
            if(!Finite(yawRateDeg)||!Finite(speed)||!Finite(maxLean)||speed<MinLeanSpeed||maxLean<=0)return 0;
            float omega=Clamp(yawRateDeg,-540f,540f)*(float)(Math.PI/180.0);
            float lean=(float)(Math.Atan(speed*omega/Gravity)*180.0/Math.PI)*.35f;
            float fade=Clamp01((speed-MinLeanSpeed)/3f);
            return Clamp(lean*fade,-maxLean,maxLean);
        }

        // Forward pitch while accelerating, backward while braking, and a small
        // constant forward posture at running pace. Positive = chest forward.
        public static float PitchTarget(float accel,float maxPitch,float runBlend){
            if(!Finite(maxPitch)||maxPitch<=0)return 0;
            if(!Finite(accel))accel=0;
            if(!Finite(runBlend))runBlend=0;
            float drive=Clamp(accel*.55f,-maxPitch,maxPitch);
            float posture=Clamp01(runBlend)*maxPitch*.45f;
            return Clamp(drive+posture,-maxPitch,maxPitch);
        }

        // Semi-implicit damped spring, sub-stepped so a slow frame stays stable.
        // damping below 1 overshoots slightly: the "settle" after a hard stop.
        public static void Spring(ref float x,ref float v,float target,float frequency,float damping,float dt){
            if(!Finite(x)||!Finite(v)){x=0;v=0;}
            if(!Finite(target)||!Finite(dt)||dt<=0)return;
            dt=Clamp(dt,0,.1f);
            float w=2f*(float)Math.PI*Clamp(frequency,.1f,12f);
            float z=Clamp(damping,.2f,2f);
            int steps=(int)Math.Ceiling(dt/.016f);if(steps<1)steps=1;
            float h=dt/steps;
            for(int i=0;i<steps;i++){
                v+=(w*w*(target-x)-2f*z*w*v)*h;
                x+=v*h;
            }
        }

        // Weight of the frozen previous pose during a transition: 1 at the switch,
        // smoothstep-eased to exactly 0 at the end of the blend.
        public static float CarryWeight(float age,float duration){
            if(!Finite(age)||!Finite(duration)||duration<=1e-4f)return 0;
            float t=Clamp01(age/duration);
            return 1f-t*t*(3f-2f*t);
        }

        // Strike entries get a much shorter blend so the punch still snaps out on time.
        public static float BlendSeconds(float configured,bool strikeEntry,bool knocked){
            if(!Finite(configured))return 0;
            configured=Clamp(configured,0,.3f);
            return strikeEntry&&!knocked?Math.Min(.05f,configured):configured;
        }

        // A "pop": one frame where some bone turned faster than plausible human motion.
        public static bool IsPop(float maxDegreesThisFrame,float dt,float limitDegPerSec=1500f){
            if(!Finite(maxDegreesThisFrame)||!Finite(dt)||dt<=1e-4f)return false;
            return maxDegreesThisFrame/dt>limitDegPerSec&&maxDegreesThisFrame>8f;
        }
    }
}
