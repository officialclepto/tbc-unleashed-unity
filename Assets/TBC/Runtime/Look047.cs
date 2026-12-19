using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

namespace TBC.Preview
{
    // Build 047 city look settings. A local, opt-in Resources slot.
    // No asset (or enabledForCity off) means the city renders exactly like 045.1/046.
    public sealed class Look047 : ScriptableObject
    {
        public const string Slot=LandmarkDetail044.Prefix+"Look047";
        public const int MaxStreetPools=8,MaxShopPools=4;
        public bool enabledForCity;
        public bool duskLamps=true,softLightPools=true,grading=true;
        public float lampOnHour=17.35f,lampFullHour=18.35f,lampOffStartHour=5.6f,lampOffHour=6.5f;
        public float poolFadeSeconds=.45f;
        public int qualityStreetPools=8,qualityShopPools=4;
        public float gradeStrength=1f;
        public float nightExposure=.30f;
        public void Sanitize(){
            lampOnHour=F(lampOnHour,17.35f,15f,19.5f);lampFullHour=F(lampFullHour,18.35f,lampOnHour+.1f,21f);
            lampOffStartHour=F(lampOffStartHour,5.6f,3f,7.5f);lampOffHour=F(lampOffHour,6.5f,lampOffStartHour+.1f,9f);
            poolFadeSeconds=F(poolFadeSeconds,.45f,.1f,1.5f);
            qualityStreetPools=Mathf.Clamp(qualityStreetPools,4,MaxStreetPools);qualityShopPools=Mathf.Clamp(qualityShopPools,3,MaxShopPools);
            gradeStrength=F(gradeStrength,1f,0,1.5f);nightExposure=F(nightExposure,.30f,0,.6f);
        }
        static float F(float v,float fallback,float lo,float hi)=>LookMath047.Clamp(LookMath047.Finite(v)?v:fallback,lo,hi);
    }

    // Shared 047 state for CityVisuals (writes the lamp level) and SurveyCityWorld (reads it).
    public static class CityLook047
    {
        public static bool Bypass;
        public static float LampLevel{get;internal set;}
        public static bool HighQuality{get;internal set;} // Quality preset (not Balanced) gets the extra pools
        public static float FrameMs{get;private set;}
        static Look047 settings;static float nextLoad=-1;static int polledFrame=-1;
        public static Look047 Settings{get{
            if(Time.unscaledTime>=nextLoad||nextLoad<0){nextLoad=Time.unscaledTime+2f;settings=Resources.Load<Look047>(Look047.Slot);if(settings)settings.Sanitize();}
            return settings;}}
        public static void Reload(){nextLoad=-1;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession(){Bypass=false;LampLevel=FrameMs=0;HighQuality=false;settings=null;nextLoad=-1;polledFrame=-1;}
        public static bool On{get{var s=Settings;return s&&s.enabledForCity&&!Bypass;}}
        public static string Status=>!Settings?"047 settings missing (city looks like 045.1)":!Settings.enabledForCity?"047 layers off":Bypass?"047 bypassed (F8)":"047 city look on";
        // Once per frame: frame time average and the editor/development A/B key.
        public static void Poll(){
            if(polledFrame==Time.frameCount)return;polledFrame=Time.frameCount;
            float ms=Time.unscaledDeltaTime*1000f;if(LookMath047.Finite(ms)&&ms>0&&ms<1000)FrameMs=FrameMs<=0?ms:Mathf.Lerp(FrameMs,ms,.05f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var k=Keyboard.current;if(k!=null&&k.f8Key.wasPressedThisFrame){Bypass=!Bypass;Debug.Log("Build 047: "+Status);}
#endif
        }
    }

    // Pooled night lights that fade in and out and keep their slot while it stays among the
    // nearest, so pools don't pop as the player moves. Shadows stay off for mobile.
    internal sealed class CityLights047
    {
        public const int MaxStreet=Look047.MaxStreetPools,MaxShop=Look047.MaxShopPools;
        sealed class Pool{public Light light;public Vector3 want;public bool wantOn,pending;public float full;}
        readonly List<Pool> street=new List<Pool>(),shop=new List<Pool>();readonly Pool festoon;
        readonly List<Vector3> picks=new List<Vector3>(MaxStreet);readonly List<float> pickDistance=new List<float>(MaxStreet);
        readonly bool[] taken=new bool[MaxStreet],served=new bool[MaxStreet];
        public CityLights047(Transform root,bool hasFestoon){
            for(int i=0;i<MaxStreet;i++)street.Add(Make(root,"047 nearby street light",12,2.6f,new Color(1,.73f,.41f)));
            for(int i=0;i<MaxShop;i++)shop.Add(Make(root,"047 porch and shop warm light",7,2.1f,new Color(1,.70f,.38f)));
            if(hasFestoon)festoon=Make(root,"047 downtown overhead glow",12,2.3f,new Color(1,.76f,.48f));
        }
        static Pool Make(Transform root,string name,float range,float intensity,Color color){
            var l=new GameObject(name).AddComponent<Light>();l.transform.SetParent(root,false);l.type=LightType.Point;l.range=range;
            l.intensity=0;l.color=color;l.shadows=LightShadows.None;l.enabled=false;return new Pool{light=l,full=intensity};
        }
        public void Plan(Vector3 flat,bool quality,Look047 s,IReadOnlyList<Vector3> poles,IReadOnlyList<Vector3> facades,IReadOnlyList<Vector3> festoonCenters){
            bool high=s&&CityLook047.HighQuality;int streetCount=quality?(high?s.qualityStreetPools:4):0,shopCount=quality?(high?s.qualityShopPools:3):0;
            Nearest(flat,poles,80,streetCount);Assign(street,Vector3.up*4.5f);
            Nearest(flat,facades,42,shopCount);Assign(shop,Vector3.zero);
            if(festoon!=null){Nearest(flat,festoonCenters,26,quality?1:0);AssignOne(festoon);}
        }
        void Nearest(Vector3 flat,IReadOnlyList<Vector3> points,float radius,int count){
            picks.Clear();pickDistance.Clear();if(count<=0||points==null)return;float r2=radius*radius;
            for(int n=0;n<points.Count;n++){
                var p=points[n];float d=(new Vector3(p.x,0,p.z)-flat).sqrMagnitude;if(d>=r2)continue;
                bool dup=false;for(int j=0;j<picks.Count;j++)if((picks[j]-p).sqrMagnitude<1)dup=true;if(dup)continue;
                int at=pickDistance.Count;while(at>0&&pickDistance[at-1]>d)at--;
                if(at>=count)continue;picks.Insert(at,p);pickDistance.Insert(at,d);if(picks.Count>count){picks.RemoveAt(count);pickDistance.RemoveAt(count);}
            }
        }
        // Pools already serving a wanted spot keep it; only the slots that changed fade out and move.
        void Assign(List<Pool> pools,Vector3 lift){
            System.Array.Clear(taken,0,taken.Length);System.Array.Clear(served,0,served.Length);
            for(int w=0;w<picks.Count;w++)for(int i=0;i<pools.Count;i++){
                if(taken[i]||!pools[i].wantOn)continue;if((pools[i].want-(picks[w]+lift)).sqrMagnitude<1){taken[i]=served[w]=true;break;}
            }
            for(int w=0;w<picks.Count;w++){
                if(served[w])continue;
                // Pick count caps assignments; free slots can be reused regardless of their array index.
                for(int i=0;i<pools.Count;i++){if(taken[i])continue;taken[i]=true;Retarget(pools[i],picks[w]+lift);break;}
            }
            for(int i=0;i<pools.Count;i++)if(!taken[i])pools[i].wantOn=false;
        }
        void AssignOne(Pool p){if(picks.Count==0){p.wantOn=false;return;}if(!p.wantOn||(p.want-picks[0]).sqrMagnitude>=1)Retarget(p,picks[0]);}
        static void Retarget(Pool p,Vector3 to){
            p.want=to;p.wantOn=true;
            p.pending=p.light.intensity>.01f&&(p.light.transform.position-to).sqrMagnitude>=1;
            if(!p.pending)p.light.transform.position=to;
        }
        public void Tick(float level,float fadeSeconds,float dt){
            foreach(var p in street)Fade(p,level,fadeSeconds,dt);
            foreach(var p in shop)Fade(p,level,fadeSeconds,dt);
            if(festoon!=null)Fade(festoon,level,fadeSeconds,dt);
        }
        static void Fade(Pool p,float level,float fadeSeconds,float dt){
            var l=p.light;if(!l)return;
            if(p.pending&&l.intensity<=.01f){l.transform.position=p.want;p.pending=false;}
            float target=p.wantOn&&!p.pending?p.full*LookMath047.Clamp01(level):0;
            l.intensity=LookMath047.FadeStep(l.intensity,target,p.full,fadeSeconds,dt);
            l.enabled=l.intensity>.004f;
        }
        public void Hide(){
            foreach(var p in street)Off(p);foreach(var p in shop)Off(p);if(festoon!=null)Off(festoon);
        }
        static void Off(Pool p){p.wantOn=p.pending=false;if(p.light){p.light.intensity=0;p.light.enabled=false;}}
        public int Lit{get{int n=0;foreach(var p in street)if(p.light&&p.light.enabled)n++;foreach(var p in shop)if(p.light&&p.light.enabled)n++;if(festoon!=null&&festoon.light&&festoon.light.enabled)n++;return n;}}
    }
}
