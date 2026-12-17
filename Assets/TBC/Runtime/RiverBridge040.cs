using UnityEngine;

namespace TBC.Preview {
    // Gameplay-scaled, double-leaf bascule bridge on a surveyed road/water intersection.
    public sealed class RiverBridge040 {
        readonly Transform root, leafA,leafB, gateA,gateB, vessel;
        readonly BoxCollider barrierA,barrierB;
        readonly SurveyRoadNetwork net;
        readonly Collider[] overlap=new Collider[32];
        readonly float span,width;
        float age,wait=12,open;
        int phase; // 0 closed, 1 opening, 2 open, 3 closing
        public static bool TrySpan(SurveyRoadNetwork net,SurveyRoadNetwork.Edge edge,out float lo,out float hi){
            lo=1;hi=0;
            if(edge.name!="Military St"&&edge.name!="Erie St"&&edge.name!="10th St"&&edge.name!="Huron Ave")return false;
            var a=net.Nodes[edge.a].Position;var b=net.Nodes[edge.b].Position;
            for(int k=0;k<=100;k++)if(net.InWater(Vector3.Lerp(a,b,k*.01f))){lo=Mathf.Min(lo,k*.01f);hi=Mathf.Max(hi,k*.01f);}
            if((hi-lo)*Vector3.Distance(a,b)<5)return false;
            lo=Mathf.Max(0,lo-.012f);hi=Mathf.Min(1,hi+.012f);return true;
        }
        public RiverBridge040(PreviewStage s,DowntownArt art,SurveyRoadNetwork net,string name,Vector3 a,Vector3 b,float w,Transform parent){
            this.net=net;span=Vector3.Distance(a,b);width=w;
            root=s.Group(name+" | animated river crossing",(a+b)*.5f,parent);root.rotation=Quaternion.LookRotation(b-a);
            var steel=new Color(.24f,.34f,.39f);var gray=new Color(.45f,.47f,.46f);var asphalt=new Color(.24f,.26f,.27f);
            leafA=s.Group("South hinge",new Vector3(0,.055f,-span*.5f),root);
            leafB=s.Group("North hinge",new Vector3(0,.055f,span*.5f),root);leafB.localRotation=Quaternion.Euler(0,180,0);
            foreach(var leaf in new[]{leafA,leafB}){
                float l=span*.5f;
                art.Surface("Moving asphalt deck",new Vector3(0,-.11f,l*.5f),new Vector3(w,.22f,l+.02f),asphalt,"asphalt",true,leaf,new Vector2(w/3,l/3));
                foreach(float x in new[]{-w*.5f-.18f,w*.5f+.18f}){
                    s.Box("Steel edge girder",new Vector3(x,-.30f,l*.5f),new Vector3(.32f,.7f,l),steel,true,leaf);
                    s.Box("Pedestrian rail",new Vector3(x,1.09f,l*.5f),new Vector3(.10f,.12f,l),gray,false,leaf);
                    for(float z=.45f;z<l;z+=2)s.Box("Rail upright",new Vector3(x,.55f,z),new Vector3(.10f,1.1f,.10f),gray,false,leaf);
                }
                for(float z=1;z<l;z+=3)s.Box("Center stripe",new Vector3(0,.015f,z),new Vector3(.105f,.012f,1.4f),new Color(.92f,.70f,.23f),false,leaf);
            }
            gateA=Gate(s,-span*.5f-1.2f,out var leftBarrier);barrierA=leftBarrier;
            gateB=Gate(s,span*.5f+1.2f,out var rightBarrier);barrierB=rightBarrier;
            foreach(float sign in new[]{-1f,1f}){
                s.Box("Stone pier",new Vector3(0,-1.13f,sign*span*.5f),new Vector3(w+1.5f,1.8f,1.1f),gray,false,root);
                var cabin=s.Group("Bridge operator cottage",new Vector3(sign*(w*.5f+2.0f),0,sign*(span*.5f+1.6f)),root);
                art.Surface("Operator cabin masonry",new Vector3(0,1.3f,0),new Vector3(2.7f,2.6f,2.5f),new Color(.57f,.45f,.37f),"brick",false,cabin);
                art.Surface("Cabin glass",new Vector3(0,1.7f,-1.27f),new Vector3(2.05f,1.1f,.06f),new Color(.20f,.34f,.41f),"glass",false,cabin,Vector2.one,.85f);
                s.Box("Cabin roof",new Vector3(0,2.72f,0),new Vector3(3.0f,.25f,2.9f),steel,false,cabin);
            }
            vessel=s.Group("Fictional passing river boat",Vector3.zero,root);vessel.localRotation=Quaternion.Euler(0,90,0);
            s.Part("Boat hull",PrimitiveType.Sphere,new Vector3(0,.08f,0),new Vector3(2.2f,.52f,5.1f),new Color(.86f,.88f,.85f),false,vessel);
            s.Box("Cabin",new Vector3(0,.51f,-.25f),new Vector3(1.4f,.75f,2.1f),steel,false,vessel);vessel.gameObject.SetActive(false);
            Set(0);
        }
        Transform Gate(PreviewStage s,float z,out BoxCollider barrier){
            var g=s.Group("Crossing barrier",new Vector3(0,0,z),root);
            var invisible=s.Group("Closed gate collider",new Vector3(0,.65f,0),g);barrier=invisible.gameObject.AddComponent<BoxCollider>();barrier.size=new Vector3(width,1.3f,.18f);
            var arm=s.Group("Barrier arm",new Vector3(-width*.5f,1.05f,0),g);
            for(int i=0;i<8;i++)s.Box("Warning band",new Vector3(width*(i+.5f)/8,0,0),new Vector3(width/8,.14f,.16f),i%2==0?new Color(.84f,.14f,.12f):Color.white,false,arm);
            s.Box("Gate pillar",new Vector3(-width*.5f,.63f,0),new Vector3(.27f,1.26f,.27f),new Color(.28f,.32f,.33f),false,g);
            return arm;
        }
        void Set(float f){
            open=Mathf.Clamp01(f);float angle=Mathf.SmoothStep(0,68,open);
            leafA.localRotation=Quaternion.Euler(-angle,0,0);
            leafB.localRotation=Quaternion.Euler(0,180,0)*Quaternion.Euler(-angle,0,0);
            bool closed=phase==0;
            barrierA.enabled=barrierB.enabled=!closed;
            gateA.localRotation=gateB.localRotation=Quaternion.Euler(0,0,closed?83:0);
        }
        bool Occupied(){
            int count=Physics.OverlapBoxNonAlloc(root.position+Vector3.up*.75f,new Vector3(width*.5f+1.6f,1.5f,span*.5f+3.3f),overlap,root.rotation,~0,QueryTriggerInteraction.Ignore);
            if(count==overlap.Length)return true;
            for(int i=0;i<count;i++){var c=overlap[i];if(c&&!c.transform.IsChildOf(root)&&(c.attachedRigidbody||c is CharacterController))return true;}return false;
        }
        public bool Unsafe(Vector3 p){var local=root.InverseTransformPoint(p);return open>.25f&&Mathf.Abs(local.z)<span*.32f&&Mathf.Abs(local.x)<width*.55f&&local.y<.35f;}
        public void Tick(Vector3 focus,float dt){
            if(phase==0){
                if((focus-root.position).sqrMagnitude>160*160)return;
                wait-=dt;if(wait<=0&&!Occupied()){phase=1;age=0;Set(0);}return;
            }
            age+=dt;
            if(phase==1){Set(age/5);if(age>=5){phase=2;age=0;Set(1);}}
            else if(phase==2){
                float x=Mathf.Lerp(-span*1.6f,span*1.6f,Mathf.Clamp01(age/8));
                vessel.localPosition=new Vector3(x,-.26f,0);vessel.gameObject.SetActive(net.InWater(vessel.position));
                if(age>=8){vessel.gameObject.SetActive(false);phase=3;age=0;}
            }else if(phase==3){Set(1-age/5);if(age>=5){phase=0;wait=45;Set(0);}}
        }
    }
}
