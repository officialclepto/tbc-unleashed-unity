using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    // A small pooled, graph-following traffic population. No long-distance simulated cars.
    public sealed class SurveyTraffic
    {
        sealed class Agent {public Transform root;public Rigidbody body;public Transform[] wheels;public int from,to,edge;public float progress,speed,spin;public bool spawned,parked,patrol;public Transform lightBar,driver;public Collider driverHead,driverBody;public VehicleGlass040[] windows;public float driverHealth=100;}
        readonly Agent[] cars=new Agent[12];readonly SurveyRoadNetwork net;readonly PreviewStage stage;
        readonly RaycastHit[] hits=new RaycastHit[12];readonly System.Random random=new System.Random(1216);
        float lastSpawn;
        public SurveyTraffic(SurveyRoadNetwork net,PreviewStage stage){
            this.net=net;this.stage=stage;
            for(int i=0;i<cars.Length;i++){
                int variant=1+i%3;
                var root=stage.Group("Pooled native city traffic "+i,Vector3.zero);var col=root.gameObject.AddComponent<BoxCollider>();col.size=new Vector3(1.8f,1.12f,4.1f);col.center=new Vector3(0,.08f,0);
                var rb=root.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;rb.interpolation=RigidbodyInterpolation.Interpolate;
                var m=stage.Group("Traffic visual",Vector3.zero,root);m.localRotation=Quaternion.Euler(0,180,0);
                bool patrol=i==cars.Length-1;var asset=patrol?Resources.Load<GameObject>("Vehicles/Police"):Resources.Load<GameObject>("Vehicles/Traffic"+variant);Transform[] wheels=null;
                if(asset){
                    if(!LegacyVehicleVisual.TryBuild(asset,m,variant,stage,out _,out wheels,out _,out _)){
                        var go=Object.Instantiate(asset,m,false);foreach(var c in go.GetComponentsInChildren<Collider>(true))c.enabled=false;
                    }
                }else{
                    var color=patrol?new Color(.77f,.80f,.82f):Color.HSVToRGB(.13f+i*.15f,.4f,.62f);
                    stage.Box("Compact shell",new Vector3(0,.15f,0),new Vector3(1.8f,.64f,4.05f),color,false,m);
                    stage.Part("Passenger cabin",PrimitiveType.Sphere,new Vector3(0,.66f,-.1f),new Vector3(1.5f,.75f,2),new Color(.12f,.2f,.27f),false,m);
                    foreach(float x in new[]{-.8f,.8f})foreach(float z in new[]{-1.25f,1.25f})
                        stage.Part("Traffic tire",PrimitiveType.Cylinder,new Vector3(x,-.17f,z),new Vector3(.66f,.15f,.66f),new Color(.04f,.045f,.05f),false,m).transform.localRotation=Quaternion.Euler(0,0,90);
                }
                Transform lightBar=null;
                if(patrol){
                    lightBar=stage.Group("Fictional patrol lightbar",new Vector3(0,1.14f,0),root);
                    stage.Box("Lightbar base",Vector3.zero,new Vector3(1.25f,.12f,.24f),new Color(.14f,.18f,.22f),false,lightBar);
                    stage.Box("Blue lamp",new Vector3(-.35f,.09f,0),new Vector3(.50f,.12f,.25f),new Color(.13f,.45f,1),false,lightBar);
                    stage.Box("Red lamp",new Vector3(.35f,.09f,0),new Vector3(.50f,.12f,.25f),new Color(1,.12f,.14f),false,lightBar);
                }
                var windows=VehicleGlass040.Build(stage,root,m);
                Transform driver=null;Collider driverHead=null,driverBody=null;
                if(i<8||patrol){
                    driver=stage.Group("Traffic passenger rig",new Vector3(-.32f,.47f,-.1f),root);
                    driverBody=stage.Part("Driver torso",PrimitiveType.Capsule,new Vector3(0,.14f,0),new Vector3(.35f,.26f,.29f),new Color(.19f,.23f,.27f),true,driver).GetComponent<Collider>();
                    driverHead=stage.Part("Driver head",PrimitiveType.Sphere,new Vector3(0,.49f,0),new Vector3(.24f,.28f,.24f),new Color(.67f,.51f,.38f),true,driver).GetComponent<Collider>();
                }
                root.gameObject.SetActive(false);cars[i]=new Agent{windows=windows,driver=driver,driverHead=driverHead,driverBody=driverBody,root=root,body=rb,wheels=wheels,parked=i>=8&&!patrol,patrol=patrol,lightBar=lightBar};
            }
        }
        public void Suspend(){
            foreach(var c in cars){c.spawned=false;c.root.gameObject.SetActive(false);}
        }
        public void ClearGrid(Vector3 grid){
            foreach(var c in cars)if(c.spawned&&(c.root.position-grid).sqrMagnitude<18*18){
                c.spawned=false;c.root.gameObject.SetActive(false);
            }
        }
        Vector3 Lane(int from,int to,float t){
            var a=net.Nodes[from].Position;var b=net.Nodes[to].Position;var dir=(b-a).normalized;
            return Vector3.Lerp(a,b,t)+Vector3.Cross(Vector3.up,dir)*1.55f+Vector3.up*.58f;
        }
        bool Spawn(Agent car,Vector3 focus,int index){
            for(int attempt=0;attempt<70;attempt++){
                float angle=(float)random.NextDouble()*Mathf.PI*2,range=48+(float)random.NextDouble()*110;
                var sample=new Vector3(focus.x+Mathf.Cos(angle)*range,0,focus.z+Mathf.Sin(angle)*range);
                int ei=net.NearestEdge(sample,true);if(ei<0)continue;var e=net.Edges[ei];if(!net.Main[e.a]||Vector3.Distance(net.Nodes[e.a].Position,net.Nodes[e.b].Position)<9)continue;
                int from=random.Next(2)==0?e.a:e.b,to=net.Other(ei,from);
                var p=Lane(from,to,.5f);var heading=Quaternion.LookRotation(net.Nodes[to].Position-net.Nodes[from].Position);
                if(car.parked){
                    p=Vector3.Lerp(net.Nodes[from].Position,net.Nodes[to].Position,.5f)+heading*Vector3.right*(e.width*.5f+2.6f)+Vector3.up*.58f;
                    bool safe=true;foreach(float x in new[]{-1.05f,1.05f})foreach(float z in new[]{-2.15f,2.15f}){
                        var corner=p+heading*new Vector3(x,0,z);if(net.Clearance(corner)<.8f||net.Unsafe(corner))safe=false;
                    }
                    if(!safe)continue;
                }
                float d=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(focus.x,focus.z));
                if(d<42||d>170||net.Unsafe(p)||Physics.CheckBox(p,new Vector3(.92f,.5f,2.05f),Quaternion.LookRotation(net.Nodes[to].Position-net.Nodes[from].Position),~0,QueryTriggerInteraction.Ignore))continue;
                car.driverHealth=100;if(car.driver){car.driver.localRotation=Quaternion.identity;car.driverHead.enabled=car.driverBody.enabled=true;}
                foreach(var pane in car.windows)pane.Restore();
                car.edge=ei;car.from=from;car.to=to;car.progress=.5f;car.speed=0;car.spawned=true;
                car.root.SetPositionAndRotation(p,Quaternion.LookRotation(net.Nodes[to].Position-net.Nodes[from].Position));car.root.gameObject.SetActive(true);return true;
            }
            return false;
        }
        void Next(Agent c,Vector3 focus){
            int old=c.from;int current=c.to;int choice=c.edge;float score=-100;
            var d=(net.Nodes[current].Position-net.Nodes[old].Position).normalized;
            foreach(int ei in net.Links[current]){
                int dest=net.Other(ei,current);if(dest==old&&net.Links[current].Count>1)continue;
                var dir=(net.Nodes[dest].Position-net.Nodes[current].Position).normalized;
                float s=Vector3.Dot(d,dir)*1.25f+(float)random.NextDouble()*.7f;
                if(s>score){score=s;choice=ei;}
            }
            if(c.patrol){
                int[] path=net.Route(current,net.NearestNode(focus));
                if(path.Length>1)foreach(int e in net.Links[current])if(net.Other(e,current)==path[1]){choice=e;break;}
            }
            c.edge=choice;c.from=current;c.to=net.Other(choice,current);c.progress=0;
        }
        public bool ShotContact(RaycastHit hit,int damage,out bool down){
            down=false;if(!hit.collider)return false;
            foreach(var c in cars){
                if(!c.spawned||c.driverHealth<=0||!c.driver)continue;
                if(hit.collider!=c.driverHead&&hit.collider!=c.driverBody)continue;
                c.driverHealth=Mathf.Max(0,c.driverHealth-(hit.collider==c.driverHead?Mathf.Max(92,damage):damage));
                down=c.driverHealth<=0;
                if(down){c.driverHead.enabled=c.driverBody.enabled=false;}
                else c.driver.localRotation=Quaternion.Euler(-15,0,-12);
                return true;
            }return false;
        }
        public bool PatrolContact(Vector3 focus){
            var c=cars[cars.Length-1];
            if(!c.spawned||Vector3.Distance(c.root.position,focus)>28)return false;
            return !Physics.Linecast(c.root.position+Vector3.up*1.3f,focus+Vector3.up*1.4f,~(1<<2),QueryTriggerInteraction.Ignore);
        }
        public void Tick(Vector3 focus,float dt,bool quality,int wanted=0){
            // Activation happens slowly, only at unoccupied locations.
            if(Time.time>lastSpawn+.45f){
                lastSpawn=Time.time;
                for(int i=0;i<cars.Length;i++){
                    var c=cars[i];
                    if(c.patrol){
                        if(wanted<2){c.spawned=false;c.root.gameObject.SetActive(false);}
                        else{if(!c.spawned)Spawn(c,focus,i);}
                        continue;
                    }
                    if(c.spawned&&((c.root.position-focus).sqrMagnitude>250*250||i>=5&&i<8&&!quality||i>=10&&!quality)){c.spawned=false;c.root.gameObject.SetActive(false);}
                    if(!c.spawned&&(i<5||i==8||i==9||quality)){Spawn(c,focus,i);break;}
                }
            }
            foreach(var c in cars){
                if(!c.spawned||c.parked)continue;
                if(c.driverHealth<=0){c.speed=Mathf.MoveTowards(c.speed,0,dt*10);if(c.driver)c.driver.localRotation=Quaternion.Slerp(c.driver.localRotation,Quaternion.Euler(22,0,58),dt*4);continue;}
                float length=Vector3.Distance(net.Nodes[c.from].Position,net.Nodes[c.to].Position);
                var goal=Lane(c.from,c.to,Mathf.Min(1,c.progress+.12f));
                var d=goal-c.root.position;d.y=0;if(d.sqrMagnitude<.07f){if(c.progress>=.98f){Next(c,focus);continue;}c.progress=Mathf.Min(1,c.progress+.08f);continue;}
                var dir=d.normalized;var rot=Quaternion.RotateTowards(c.body.rotation,Quaternion.LookRotation(dir),dt*160);
                bool blocked=false;
                int count=Physics.BoxCastNonAlloc(c.body.position,new Vector3(.82f,.32f,1.9f),dir,hits,rot,Mathf.Max(.8f,c.speed*.55f),~0,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)if(hits[i].collider&&hits[i].collider.attachedRigidbody!=c.body){blocked=true;break;}
                if(c.lightBar)c.lightBar.gameObject.SetActive(Mathf.FloorToInt(Time.time*7)%2==0);
                c.speed=Mathf.MoveTowards(c.speed,blocked?0:Mathf.Min(c.patrol?18f:9f,3f+length*(c.patrol?.32f:.15f)),dt*(blocked?15:4));
                if(blocked)continue;
                float traveled=Mathf.Min(d.magnitude,c.speed*dt);var pos=c.body.position+dir*traveled;
                c.body.MovePosition(pos);c.body.MoveRotation(rot);
                // Project onto new lane segment to prevent floating progress through turns.
                var a=Lane(c.from,c.to,0);var b=Lane(c.from,c.to,1);var segment=b-a;
                c.progress=Mathf.Clamp01(Vector3.Dot(pos-a,segment)/Mathf.Max(.01f,segment.sqrMagnitude));
                if(c.progress>.99f||Vector3.Distance(pos,b)<.35f)Next(c,focus);
                c.spin-=traveled*Mathf.Rad2Deg/.34f;
                if(c.wheels!=null)foreach(var wheel in c.wheels)if(wheel)wheel.localRotation=Quaternion.Euler(c.spin,0,0);
            }
        }
    }
}
