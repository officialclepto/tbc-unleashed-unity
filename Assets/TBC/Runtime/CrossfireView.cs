using UnityEngine;
using UnityEngine.Rendering;

namespace TBC.Preview
{
    public sealed partial class SurveyGear
    {
        readonly Material[] finishes=new Material[PortArsenal.Catalog.Length];
        readonly Texture2D[] badges=new Texture2D[PortArsenal.Catalog.Length];
        public Texture2D Badge(int slot)=>badges[slot];
        public int PackWeapons{get;private set;}
        Transform hands,support,rocket,burstFX;
        Light pulse;
        Vector3 flightDirection;
        float lift,sideKick,sprintOut,flightLeft,burstEnd;
        bool sprinting,launched;
        bool InstallModel(PreviewStage stage,Transform root,int id){
            if(id==2||id>4)return false;
            string path="Crossfire030/"+(id==1?"Handgun":id==3?"Rifle":"Launcher");
            var mesh=Resources.Load<Mesh>(path);
            var color=Resources.Load<Texture2D>(path+"Base");
            var detail=Resources.Load<Texture2D>(path+"Detail");
            if(!mesh||!color||!detail)return false;
            var shader=Resources.Load<Shader>("SurveyWeatherSurface");
            var finish=shader&&shader.isSupported?new Material(shader):new Material(stage.Paint(Color.white));
            PackWeapons++;badges[id]=Resources.Load<Texture2D>(path+"Badge");
            finishes[id]=finish;finish.SetTexture("_BaseMap",color);
            if(finish.HasProperty("_Relief")){
                finish.SetTexture("_Relief",detail);finish.SetFloat("_SurfaceType",5);finish.SetFloat("_SourceMode",3);
                finish.SetFloat("_SnowRole",0);finish.SetFloat("_BumpScale",.82f);
            }
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=root.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=finish;
            renderer.shadowCastingMode=ShadowCastingMode.Off;root.gameObject.layer=2;root.gameObject.SetActive(false);
            return true;
        }
        void BuildViewHands(PreviewStage stage){
            hands=stage.Group("First-person gloves",Vector3.zero,model);
            for(int side=-1;side<=1;side+=2){
                Transform hand=stage.Group("Grip",new Vector3(.02f,-.037f,-.012f),hands);
                if(side<0)support=hand;
                void Piece(string name,Vector3 center,Vector3 size,Vector3 angle,Material material){
                    var part=stage.Part(name,PrimitiveType.Sphere,center,size,Color.white,false,hand);
                    part.transform.localRotation=Quaternion.Euler(angle);
                    var renderer=part.GetComponent<Renderer>();renderer.sharedMaterial=material;
                    renderer.shadowCastingMode=ShadowCastingMode.Off;part.layer=2;
                }
                Piece("Cuff",new Vector3(side*.055f,-.070f,-.14f),new Vector3(.109f,.108f,.397f),new Vector3(-22,-side*20,0),shell);
                Piece("Glove",Vector3.zero,new Vector3(.078f,.097f,.104f),new Vector3(14,0,0),grip);
                for(int i=0;i<4;i++){
                    Piece("Fingers",new Vector3(-side*.018f,.03f-i*.018f,.033f),new Vector3(.072f,.019f,.028f),new Vector3(0,side*14,0),grip);
                }
                Piece("Thumb",new Vector3(-side*.023f,.033f,-.021f),new Vector3(.027f,.032f,.082f),new Vector3(-18,side*31,0),grip);
            }
        }
        // A small fixed pool avoids Rigidbody, contact and allocation costs per shot.
        struct Case {public Transform body;public Vector3 velocity;public float age,spin;}
        readonly Case[] cases=new Case[10];
        int nextCase;
        Material brass;
        void BuildCases(PreviewStage stage){
            brass=Finish(stage,new Color(.89f,.60f,.25f),.76f,.61f);
            for(int i=0;i<cases.Length;i++){
                var part=stage.Part("Ejected case",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.012f,.012f,.012f),Color.white,false);
                var renderer=part.GetComponent<Renderer>();renderer.sharedMaterial=brass;renderer.shadowCastingMode=ShadowCastingMode.Off;
                part.layer=2;part.SetActive(false);cases[i].body=part.transform;
            }
        }
        void ClearCases(){foreach(var item in cases)if(item.body)item.body.gameObject.SetActive(false);}
        void Eject(){
            int i=nextCase++%cases.Length;
            ref Case item=ref cases[i];
            item.age=0;item.spin=670+41*i;
            var socket=model.TransformPoint(.034f,.064f,Selected==1?.023f:.085f);
            item.body.SetPositionAndRotation(socket,model.rotation*Quaternion.Euler(92,0,0));
            item.velocity=model.right*(1.48f+.13f*(i%4))+Vector3.up*(.84f+.13f*(i%5))-model.forward*.16f;
            item.body.gameObject.SetActive(true);
        }
        void StepCases(float dt){
            for(int i=0;i<cases.Length;i++){
                ref Case item=ref cases[i];
                if(!item.body.gameObject.activeSelf)continue;
                item.age+=dt;item.velocity+=Physics.gravity*dt;
                Vector3 delta=item.velocity*dt;
                if(item.age>.76f||Physics.Raycast(item.body.position,delta.normalized,delta.magnitude,~(1<<2),QueryTriggerInteraction.Ignore)){
                    item.body.gameObject.SetActive(false);continue;
                }
                item.body.position+=delta;item.body.Rotate(item.spin*dt,item.spin*.38f*dt,0,Space.Self);
            }
        }
        void BuildRocket(PreviewStage stage){
            rocket=stage.Group("Atlas tracer",Vector3.zero);
            burstFX=stage.Group("Atlas impact",Vector3.zero);
            void Glow(Transform parent,Vector3 offset,Vector3 size){
                var part=stage.Part("Flare",PrimitiveType.Sphere,offset,size,Color.white,false,parent);
                var renderer=part.GetComponent<Renderer>();renderer.sharedMaterial=effects.Glow;renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            Glow(rocket,Vector3.zero,new Vector3(.095f,.095f,.47f));
            for(int i=0;i<7;i++)Glow(rocket,Vector3.back*(.29f+i*.14f),Vector3.one*(.077f-.008f*i));
            Glow(burstFX,Vector3.zero,Vector3.one*.48f);
            for(int i=0;i<10;i++){
                float angle=i*2.4f;
                Glow(burstFX,new Vector3(Mathf.Cos(angle),i*.14f-.45f,Mathf.Sin(angle))*.54f,Vector3.one*(.16f-.009f*i));
            }
            pulse=burstFX.gameObject.AddComponent<Light>();pulse.range=6;pulse.color=new Color(1,.34f,.08f);pulse.shadows=LightShadows.None;
            ClearRocket();
        }
        void ClearRocket(){
            launched=false;burstEnd=0;
            if(rocket)rocket.gameObject.SetActive(false);
            if(burstFX)burstFX.gameObject.SetActive(false);
        }
        void Launch(Vector3 from,Vector3 end){
            var delta=end-from;
            flightDirection=delta.sqrMagnitude<.0001f?camera.transform.forward:delta.normalized;
            flightLeft=72;launched=true;
            rocket.SetPositionAndRotation(from,Quaternion.LookRotation(flightDirection));rocket.gameObject.SetActive(true);
        }
        public bool AdvanceRocket(float dt,out RaycastHit hit,out Vector3 point){
            hit=default;point=default;
            if(burstFX.gameObject.activeSelf){
                float t=Mathf.Clamp01((burstEnd-Time.time)/.32f);pulse.intensity=t*5;
                burstFX.localScale=Vector3.one*Mathf.Lerp(2.6f,.25f,t);
                if(t<=0)burstFX.gameObject.SetActive(false);
            }
            if(!launched)return false;
            float distance=Mathf.Min(47*dt,flightLeft);
            if(distance<=0)return false;
            var from=rocket.position;var to=from+flightDirection*distance;flightLeft-=distance;
            if(!Trace(from,to,out hit)&&flightLeft>.001f){rocket.position=to;return false;}
            point=hit.collider?hit.point+hit.normal*.042f:to;
            launched=false;rocket.gameObject.SetActive(false);
            burstEnd=Time.time+.32f;burstFX.localScale=Vector3.one*.14f;burstFX.position=point;burstFX.gameObject.SetActive(true);
            pulse.intensity=5;return true;
        }
    }
}
