using UnityEngine;
using UnityEngine.Rendering;
namespace TBC.Preview
{
    // Reused short streak and impact flare. No projectile objects or per-shot material creation.
    sealed class ShotTrail : System.IDisposable
    {
        readonly LineRenderer line;
        readonly Transform spark;
        readonly Light light;
        readonly Material tracer;
        public readonly Material Glow;
        float fade;
        public ShotTrail(PreviewStage s){
            Glow=new Material(s.Paint(new Color(1,.75f,.28f)));
            if(Glow.HasProperty("_EmissionColor")){Glow.EnableKeyword("_EMISSION");Glow.SetColor("_EmissionColor",new Color(3.5f,1.4f,.23f));}
            tracer=new Material(Glow);
            var t=s.Group("Trace pool",Vector3.zero);
            line=t.gameObject.AddComponent<LineRenderer>();line.positionCount=2;line.useWorldSpace=true;
            line.sharedMaterial=tracer;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.enabled=false;
            spark=s.Part("Impact glint",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.08f,Color.white,false,t).transform;
            spark.GetComponent<Renderer>().sharedMaterial=Glow;spark.gameObject.SetActive(false);
            light=t.gameObject.AddComponent<Light>();light.type=LightType.Point;light.range=3f;
            light.shadows=LightShadows.None;light.color=new Color(1,.55f,.20f);light.enabled=false;
        }
        public void Draw(Vector3 from,Vector3 to,bool hit){
            fade=Time.time+.068f;line.enabled=true;line.SetPosition(0,Vector3.Lerp(from,to,.08f));line.SetPosition(1,to);
            line.widthMultiplier=1;line.startWidth=.007f;line.endWidth=.024f;
            spark.gameObject.SetActive(hit);
            light.transform.position=from;light.intensity=1.4f;light.enabled=true;
            spark.position=to;
        }
        public void Hide(){line.enabled=false;light.enabled=false;spark.gameObject.SetActive(false);}
        public void Tick(){
            if(!line.enabled)return;
            float f=Mathf.Clamp01((fade-Time.time)/.068f);line.startWidth=.007f*f;line.endWidth=.024f*f;
            spark.localScale=Vector3.one*Mathf.Lerp(.025f,.115f,f);light.intensity=f*1.4f;
            if(f<=0){spark.gameObject.SetActive(false);line.enabled=false;light.enabled=false;}
        }
        public void Dispose(){Object.Destroy(Glow);Object.Destroy(tracer);}
    }
}
