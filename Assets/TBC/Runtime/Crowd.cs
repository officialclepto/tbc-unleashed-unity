using UnityEngine;
using System;

namespace TBC.Preview
{
    // Small mobile population recycled only away from the active camera. Arcade reactions,
    // delayed report and existing officer response; no random police teleports near the player.
    public sealed class Crowd
    {
        sealed class Resident {
            public Transform root;public CharacterController motor;public PreviewAvatar avatar;
            public bool active,officer,hostile;public Vector3 target,recoil;public float until,knock,attackTime,flee,blocked;public bool attackHit;
            public Collider ignored;public int hits;
        }
        readonly Resident[] residents=new Resident[9];readonly SurveyRoadNetwork net;readonly CityProgress progress;
        readonly System.Random random=new System.Random(128);
        float nextSpawn,reportAt,searchUntil,lastSeen,contact;
        Vector3 report;int officerIndex=8;
        public int Wanted{get;private set;}
        public string Status=>Wanted==1?"INCIDENT REPORTED":Wanted==2?"POLICE RESPONDING":"CONTACT / SEARCH";
        public Crowd(PreviewStage s,SurveyRoadNetwork net,CityProgress progress){
            this.net=net;this.progress=progress;
            for(int i=0;i<residents.Length;i++){
                bool officer=i==officerIndex;var t=s.Group(officer?"Survey patrol officer":"Survey resident "+i,Vector3.zero);
                var motor=t.gameObject.AddComponent<CharacterController>();motor.height=1.8f;motor.radius=.32f;motor.center=Vector3.up*.9f;motor.skinWidth=.035f;
                var avatar=new PreviewAvatar(s,t,officer?new Color(.10f,.14f,.23f):Color.HSVToRGB(i*.115f,.42f,.65f),officer?"Characters/Officer":"Characters/Civilian"+(i%3+1));
                residents[i]=new Resident{root=t,motor=motor,avatar=avatar,officer=officer};t.gameObject.SetActive(false);
            }
        }
        static Vector3 Flat(Vector3 p)=>new Vector3(p.x,0,p.z);
        bool Safe(Vector3 p)=>!net.Unsafe(p)&&!net.InWater(p)&&net.Clearance(p)>.55f&&!Physics.CheckCapsule(p+Vector3.up*.42f,p+Vector3.up*1.45f,.32f,~0,QueryTriggerInteraction.Ignore);
        bool Spawn(Resident r,Vector3 focus){
            for(int i=0;i<16;i++){
                float ang=(float)random.NextDouble()*Mathf.PI*2,dist=24+(float)random.NextDouble()*40;var sample=Flat(focus)+new Vector3(Mathf.Sin(ang),0,Mathf.Cos(ang))*dist;
                var edge=net.Edges[net.NearestEdge(sample)];var a=net.Nodes[edge.a].Position;var b=net.Nodes[edge.b].Position;var side=Vector3.Cross(Vector3.up,(b-a).normalized)*(edge.width*.5f+1.15f)*(i%2==0?1:-1);
                var p=net.Closest(edge,sample)+side;
                float range=Vector3.Distance(Flat(focus),p);
                if(range<16||range>96||!Safe(p))continue;
                r.root.position=p+Vector3.up*.12f;r.target=(Vector3.Distance(p,a)>Vector3.Distance(p,b)?a:b)+side;
                r.active=true;r.hostile=false;r.until=r.knock=r.flee=r.attackTime=r.blocked=0;r.hits=0;r.root.gameObject.SetActive(true);return true;
            }
            return false;
        }
        static bool Visible(Vector3 a,Vector3 b)=>!Physics.Linecast(a+Vector3.up*1.25f,b+Vector3.up*1.25f,~(1<<2),QueryTriggerInteraction.Ignore);
        public bool Strike(Transform player,int combo){
            Resident closest=null;float d=1.85f;
            foreach(var r in residents){
                if(!r.active||Time.time<r.knock)continue;var dir=Flat(r.root.position-player.position);float mag=dir.magnitude;
                if(mag<d&&Vector3.Dot(player.forward,dir.normalized)>.35f&&(!Physics.Linecast(player.position+Vector3.up*1.05f,r.root.position+Vector3.up*1.05f,out var hit,~(1<<2),QueryTriggerInteraction.Ignore)||hit.transform==r.root)){d=mag;closest=r;}
            }
            if(closest==null)return false;
            var victim=closest;
            victim.recoil=Flat(victim.root.position-player.position).normalized;victim.until=Time.time+.55f;victim.hits++;
            if(combo==3||victim.hits>=4){victim.knock=Time.time+3.2f;victim.hits=0;}
            else if(!victim.officer){victim.hostile=victim.hits%2==0;victim.flee=victim.hostile?0:Time.time+5;}
            Report(player.position);return true;
        }
        void Report(Vector3 p){
            // The contact victim is a direct witness; dispatch is delayed rather than instantaneous.
            if(Wanted!=0)return;Wanted=1;report=p;reportAt=Time.time+7;lastSeen=Time.time;searchUntil=Time.time+35;contact=0;
        }
        void Move(Resident r,Vector3 target,float speed,float dt){
            var direction=Flat(target-r.root.position);if(direction.sqrMagnitude<.2f){r.avatar.Pose(0,dt);return;}
            direction.Normalize();r.root.rotation=Quaternion.Slerp(r.root.rotation,Quaternion.LookRotation(direction),dt*7);
            var old=r.root.position;r.motor.Move((direction*speed+Vector3.down*2)*dt);
            float m=Flat(r.root.position-old).magnitude/Mathf.Max(.001f,dt);r.avatar.Pose(Mathf.Clamp01(m/3.6f),dt,metersPerSecond:m);
            r.blocked=m<.08f?r.blocked+dt:0;
        }
        public void Tick(Vector3 focus,Transform player,bool onFoot,SurveyNativeCar car,bool driving,float dt,ref float health,bool guard){
            if(Time.time>nextSpawn+.35f){
                nextSpawn=Time.time;
                if(!residents[officerIndex].active&&Wanted==0)Spawn(residents[officerIndex],focus);
                foreach(var r in residents){
                    if(r.active&&(!r.officer||Wanted==0)&&Vector3.Distance(Flat(focus),Flat(r.root.position))>145){
                        if(r.ignored)Physics.IgnoreCollision(r.motor,r.ignored,false);r.ignored=null;r.active=false;r.root.gameObject.SetActive(false);
                    }
                    if(!r.active){if(r.officer&&Wanted>0)continue;Spawn(r,focus);break;}
                }
            }
            var officer=residents[officerIndex];
            if(Wanted==1&&Time.time>=reportAt){Wanted=2;searchUntil=Time.time+36;}
            if(Wanted>=2){
                if(officer.active&&Vector3.Distance(Flat(officer.root.position),Flat(focus))<28&&onFoot){lastSeen=Time.time;report=focus;Wanted=3;}
                if(Time.time-lastSeen>22||Time.time>searchUntil){Clear();}
            }
            foreach(var r in residents){
                if(!r.active)continue;
                if(driving&&car.Speed>4.4f&&Time.time>=r.knock&&!r.ignored){
                    Vector3 p=car.Root.InverseTransformPoint(r.root.position);float direction=Mathf.Sign(car.ForwardSpeed);
                    if(Mathf.Abs(p.x)<1.4f&&Mathf.Abs(p.y)<1.3f&&p.z*direction>.4f&&p.z*direction<2.35f+car.Speed*dt){
                        r.knock=Time.time+3.5f;r.until=Time.time+.8f;r.recoil=Flat(car.Body.linearVelocity).normalized;r.ignored=car.Chassis;
                        Physics.IgnoreCollision(r.motor,r.ignored,true);car.Condition.ApplyImpact(car.Speed,.32f);Report(car.Root.position);
                    }
                }
                if(r.ignored&&Time.time>=r.knock&&Vector3.Distance(Flat(r.root.position),Flat(car.Root.position))>3.4f){Physics.IgnoreCollision(r.motor,r.ignored,false);r.ignored=null;}
                if(Time.time<r.knock||r.ignored){
                    r.motor.Move((r.recoil*Mathf.Max(0,r.until-Time.time)*2+Vector3.down*2)*dt);r.avatar.Pose(0,dt,knocked:true);continue;
                }
                if(Time.time<r.until){r.motor.Move((r.recoil*1.4f+Vector3.down*2)*dt);r.avatar.Pose(0,dt,true);continue;}
                if(r.officer&&Wanted>=2){
                    var goal=onFoot&&Wanted>=3?player.position:report;float d=Vector3.Distance(Flat(goal),Flat(r.root.position));
                    if(d>1.7f){
                        // If a direct path is obstructed, use nearby connected streets instead of teleporting.
                        if(r.blocked>1.5f){int n=net.NearestNode(r.root.position),target=net.NearestNode(goal);var route=net.Route(n,target);if(route.Length>1)goal=net.Nodes[route[1]].Position;r.blocked=0;}
                        Move(r,goal,3.15f,dt);contact=0;
                    }else{
                        r.avatar.Pose(0,dt);
                        if(onFoot&&Wanted>=3){contact+=dt;if(contact>3){progress.Spend(Mathf.Min(50,progress.Credits));Clear();}}
                    }
                    continue;
                }
                if(r.hostile&&onFoot&&Vector3.Distance(Flat(r.root.position),Flat(player.position))<11){
                    float d=Vector3.Distance(Flat(r.root.position),Flat(player.position));
                    if(d>1.4f)Move(r,player.position,2.5f,dt);
                    else{
                        var facing=Flat(player.position-r.root.position);if(facing.sqrMagnitude>.01f)r.root.rotation=Quaternion.LookRotation(facing);
                        if(Time.time>r.attackTime+1.2f){r.attackTime=Time.time;r.attackHit=false;}
                        float age=Time.time-r.attackTime;
                        if(!r.attackHit&&age>=.24f&&age<.68f){r.attackHit=true;health=Mathf.Max(0,health-(guard?2:8));}
                        r.avatar.Pose(0,dt,true,age<.52f?1:-1,Mathf.Clamp01(age/.52f));
                    }
                    continue;
                }
                if(Time.time<r.flee){var away=Flat(r.root.position-focus).normalized;Move(r,r.root.position+away*12,3.55f,dt);continue;}
                if(Vector3.Distance(Flat(r.root.position),Flat(r.target))<1.2f||r.blocked>2){
                    var e=net.Edges[net.NearestEdge(r.root.position)];var a=net.Nodes[e.a].Position;var b=net.Nodes[e.b].Position;var side=Vector3.Cross(Vector3.up,(b-a).normalized)*(e.width*.5f+1.2f);
                    if(Vector3.Distance(r.root.position,a)<Vector3.Distance(r.root.position,b))r.target=b+side;else r.target=a+side;
                    r.blocked=0;
                }
                if(!net.Unsafe(r.target))Move(r,r.target,r.officer?1.4f:1.3f,dt);else r.avatar.Pose(0,dt);
            }
        }
        public void LatePose(){foreach(var r in residents)if(r.active)r.avatar.LatePose();}
        public void Clear(){Wanted=0;contact=0;foreach(var r in residents){r.hostile=false;r.flee=0;}}
    }
}
