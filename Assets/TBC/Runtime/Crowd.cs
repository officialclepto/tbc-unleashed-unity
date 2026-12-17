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
            public bool active,officer,hostile,guarding;public Vector3 target,recoil;public float until,knock,attackTime,flee,blocked;public bool attackHit;
            public Vector3 detour;public float viaUntil;public Collider ignored;public int hits,style,attackMove;public float health=100,readyAt,guardUntil,nextShot,tracerUntil;public Transform sidearm;public LineRenderer tracer;
        }
        readonly Resident[] residents=new Resident[Application.isMobilePlatform?15:22];readonly SurveyRoadNetwork net;readonly CityProgress progress;
        readonly System.Random random=new System.Random(128);
        float nextSpawn,reportAt,searchUntil,lastSeen,contact,escape,escapeGrace;bool armedIncident;float shotSoundAt;
        public bool Restrained=>contact>.22f;
        public float EscapeProgress=>Mathf.Clamp01(escape);
        public bool ConsumeOfficerShot(){if(shotSoundAt<=0)return false;shotSoundAt=0;return true;}
        public bool Resist(bool press,float dt){if(!Restrained)return false;escape=Mathf.Max(0,escape-dt*.05f);if(press)escape+=.27f;
            if(escape<1)return false;escape=contact=0;escapeGrace=Time.time+3.5f;return true;}
        Vector3 report;int officerIndex=13;Resident locked;Resident sparring;bool sparringWon,arrested;float sparringCleanup;public bool SparringActive=>sparring!=null;
        public int Wanted{get;private set;}
        public Transform Target=>locked!=null&&locked.active?locked.root:null;
        public float CounterWindow{get;private set;}
        public float Threat=>locked!=null&&locked.attackTime>0&&!locked.attackHit?Mathf.Clamp01((Time.time-locked.attackTime)/.26f):0;
        public float TargetHealth=>locked!=null?locked.health:0;
        public string TargetState=>locked==null?"":locked==sparring?"SPARRING":locked.officer?"OFFICER":locked.hostile?locked.guarding?"GUARDING":Time.time<locked.until?"STAGGERED":"FIGHTING BACK":"CIVILIAN";
        public void Unlock(){locked=null;CounterWindow=0;}
        public float ArrestProgress=>Mathf.Clamp01(contact/3.4f);
        public string Status=>contact>0?(contact<.65f?"TACKLED":contact<1.9f?"HELD":"CUFFING")+" / JUMP "+Mathf.RoundToInt(escape*100)+"%":Wanted==1?"INCIDENT REPORTED":Wanted==2?"POLICE RESPONDING":"CONTACT / SEARCH";
        public Crowd(PreviewStage s,SurveyRoadNetwork net,CityProgress progress){
            this.net=net;this.progress=progress;
            for(int i=0;i<residents.Length;i++){
                bool officer=i==officerIndex||i==officerIndex-1;var t=s.Group(officer?"Survey patrol officer":"Survey resident "+i,Vector3.zero);
                var motor=t.gameObject.AddComponent<CharacterController>();motor.height=1.8f;motor.radius=.32f;motor.center=Vector3.up*.9f;motor.skinWidth=.035f;
                var avatar=new PreviewAvatar(s,t,officer?new Color(.10f,.14f,.23f):Color.HSVToRGB(i*.115f,.42f,.65f),officer?"Characters/Officer":"Characters/Civilian"+(i%3+1));
                var actor=new Resident{root=t,motor=motor,avatar=avatar,officer=officer,style=i%3};
                if(officer){
                    actor.sidearm=s.Group("Officer game sidearm",Vector3.zero,t);
                    s.Box("Slide",new Vector3(0,.035f,.12f),new Vector3(.06f,.07f,.24f),new Color(.12f,.15f,.18f),false,actor.sidearm);
                    s.Box("Grip",new Vector3(0,-.045f,.01f),new Vector3(.05f,.12f,.07f),new Color(.075f,.08f,.09f),false,actor.sidearm);
                    actor.sidearm.gameObject.SetActive(false);
                    actor.tracer=s.Group("Officer return-fire feedback",Vector3.zero,t).gameObject.AddComponent<LineRenderer>();
                    actor.tracer.useWorldSpace=true;actor.tracer.positionCount=2;actor.tracer.startWidth=.022f;actor.tracer.endWidth=.008f;
                    actor.tracer.sharedMaterial=s.Paint(new Color(1,.71f,.24f));actor.tracer.enabled=false;
                }
                residents[i]=actor;t.gameObject.SetActive(false);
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
                if(range<(r.officer?31:16)||range>96||!Safe(p))continue;
                r.root.position=p+Vector3.up*.12f;r.target=(Vector3.Distance(p,a)>Vector3.Distance(p,b)?a:b)+side;
                r.motor.enabled=true;r.viaUntil=0;r.active=true;r.hostile=false;r.until=r.knock=r.flee=r.attackTime=r.blocked=0;r.hits=0;r.health=100;r.guarding=false;r.readyAt=r.guardUntil=r.nextShot=0;r.avatar.Restraint(0);r.root.gameObject.SetActive(true);return true;
            }
            return false;
        }
        // A body endpoint is a valid linecast hit; a wall, parked car or other resident is not.
        static bool Visible(Transform from,Transform to){
            return !Physics.Linecast(from.position+Vector3.up*1.1f,to.position+Vector3.up*1.1f,out var hit,~(1<<2),QueryTriggerInteraction.Ignore)
                ||hit.transform==to||hit.transform.IsChildOf(to);
        }
        public bool MaintainLock(Transform player){
            if(locked!=null&&(!locked.active||locked.health<=0||Time.time<locked.knock||Vector3.Distance(Flat(player.position),Flat(locked.root.position))>7||!Visible(player,locked.root)))Unlock();
            return locked!=null;
        }
        public bool Acquire(Transform player,Vector3 facing,float radius=4.5f){
            if(MaintainLock(player))return true;
            float score=float.MaxValue;Resident best=null;
            foreach(var r in residents){
                if(!r.active||r.health<=0||Time.time<r.knock)continue;
                var v=Flat(r.root.position-player.position);float d=v.magnitude;
                if(d<.1f||d>radius||Vector3.Dot(facing,v.normalized)<-.16f||!Visible(player,r.root))continue;
                float rank=d+(1-Vector3.Dot(facing,v.normalized))*1.35f-(r.hostile?1.2f:0);
                if(rank<score){best=r;score=rank;}
            }
            locked=best;return locked!=null;
        }
        public bool StartSparring(Transform player){
            if(sparring!=null||Wanted>0)return false;
            var r=residents[residents.Length-1];
            if(r.active)return false;
            for(int i=0;i<12;i++){
                var angle=Quaternion.Euler(0,i*30,0);
                var p=Flat(player.position)+angle*player.forward*2.1f;
                if(!Safe(p))continue;
                r.root.position=p+Vector3.up*.12f;r.root.rotation=Quaternion.LookRotation(Flat(player.position-p));
                r.active=true;r.hostile=true;r.health=100;r.hits=0;r.knock=r.flee=r.until=r.attackTime=r.guardUntil=0;r.readyAt=Time.time+.7f;r.guarding=false;r.root.gameObject.SetActive(true);
                sparring=r;locked=r;sparringWon=false;sparringCleanup=0;return true;
            }
            return false;
        }
        public bool ConsumeArrested(){bool result=arrested;arrested=false;return result;}
        public bool ConsumeSparringWin(){bool won=sparringWon;sparringWon=false;return won;}
        void EndSparring(bool won){
            if(sparring==null)return;
            var r=sparring;if(locked==r)Unlock();
            r.hostile=false;sparring=null;sparringWon=won;
            if(won){r.knock=Time.time+2.2f;r.until=Time.time+.45f;sparringCleanup=Time.time+2.2f;}
            else{r.active=false;r.root.gameObject.SetActive(false);}
        }
        public string Strike(Transform player,int combo,bool kick=false){
            MaintainLock(player);var victim=locked;
            if(victim==null||Time.time<victim.knock||Vector3.Distance(Flat(victim.root.position),Flat(player.position))>1.85f||!Visible(player,victim.root))return null;
            if(Vector3.Dot(player.forward,Flat(victim.root.position-player.position).normalized)<.42f)return null;
            float now=Time.time;bool blocked=victim.guarding&&now<victim.guardUntil;
            bool counter=now<CounterWindow;CounterWindow=0;
            if(counter)blocked=false;
            float damage=blocked?4:counter?36:combo==3?30:combo==2?22:17;
            victim.health=Mathf.Max(0,victim.health-damage);victim.hits++;
            victim.avatar.React(blocked?.3f:1);victim.recoil=Flat(victim.root.position-player.position).normalized*(kick?1.85f:1);
            victim.until=now+(blocked?.12f:combo==3?.62f:.35f);victim.attackTime=0;victim.attackHit=true;
            victim.hostile=true;victim.flee=0;victim.guarding=false;victim.readyAt=now+(blocked?.25f:.65f);
            if(victim==sparring){
                if(victim.health<=0){EndSparring(true);return "Sparring round won!";}
                return counter?"Counter landed":blocked?"Sparring block":"Sparring strike landed";
            }
            // One provoked opponent, not an instant hostile crowd. Nearby uninvolved pedestrians flee.
            foreach(var bystander in residents)if(bystander!=victim&&bystander.active&&!bystander.officer&&!bystander.hostile&&Vector3.Distance(Flat(bystander.root.position),Flat(victim.root.position))<5)bystander.flee=now+4;
            if(victim.health<=0){victim.knock=now+6.5f;victim.hostile=false;Unlock();}
            Report(player.position);
            return victim.health<=0?"Opponent down":counter?"Counter landed":blocked?"Blocked":combo==3?(kick?"Kick landed":"Uppercut landed"):"Strike landed";
        }
        public bool ArcadeShot(RaycastHit hit,Transform player,int damage,out bool down){
            down=false;
            if(sparring!=null)return false;
            bool connected=false,heard=false;
            foreach(var r in residents){
                if(!r.active||r.health<=0||Time.time<r.knock)continue;
                bool struck=hit.collider&&(hit.collider.transform==r.root||hit.collider.transform.IsChildOf(r.root));
                if(struck){
                    r.health=Mathf.Max(0,r.health-damage);r.until=Time.time+.28f;
                    r.avatar.React();r.recoil=Flat(r.root.position-player.position).normalized;r.hostile=r.officer;r.attackTime=0;
                    r.guarding=false;connected=true;down=r.health<=0;
                    if(down){r.knock=Time.time+4.5f;if(locked==r)Unlock();}
                }
                if(struck||Vector3.Distance(Flat(player.position),Flat(r.root.position))<21){
                    if(!r.officer)r.flee=Time.time+5;
                    if(struck||Visible(r.root,player))heard=true;
                }
            }
            if(heard){armedIncident=true;Report(player.position);}return connected;
        }
        public bool Pulse(Vector3 center,Transform actor,out bool dropped){
            bool hit=false;dropped=false;
            foreach(var r in residents){
                if(!r.active||r.health<=0||r==sparring)continue;
                var to=r.root.position+Vector3.up*.94f-center;
                float distance=to.magnitude;
                if(distance>5.6f)continue;
                if(Physics.Raycast(center,to.normalized,out var wall,distance,~0,QueryTriggerInteraction.Ignore)
                    &&wall.transform!=r.root&&!wall.transform.IsChildOf(r.root))continue;
                hit=true;r.health=Mathf.Max(0,r.health-Mathf.Lerp(110,12,Mathf.InverseLerp(.85f,5.6f,distance)));
                r.recoil=Flat(to).normalized*2.2f;r.until=Time.time+.50f;r.attackTime=0;r.hostile=false;
                if(r.health<=0){r.knock=Time.time+5;dropped=true;if(locked==r)Unlock();}
                else r.flee=Time.time+5;
            }
            if(hit){armedIncident=true;Report(actor.position);}return hit;
        }
        public Transform AimCandidate(Camera cam,SurveyGear gear){
            Transform best=null;float bestDot=.9915f;
            foreach(var r in residents){
                if(!r.active||r.health<=0||r==sparring)continue;
                var toward=r.root.position+Vector3.up*1.28f-cam.transform.position;
                float dot=Vector3.Dot(toward.normalized,cam.transform.forward);
                if(dot>bestDot&&gear.TargetInView(r.root)){bestDot=dot;best=r.root;}
            }
            return best;
        }
        public float TouchDrag(Camera cam){
            // Slow the drag near a visible subject. Never pull the view onto a hidden target.
            var t=cam.transform;
            foreach(var r in residents){
                if(!r.active||r.health<=0||r==sparring)continue;
                var v=r.root.position+Vector3.up*1.3f-t.position;
                if(v.sqrMagnitude>38*38||Vector3.Dot(v.normalized,t.forward)<.9915f)continue;
                if(Physics.Raycast(t.position,v.normalized,out var h,v.magnitude+.3f,~0,QueryTriggerInteraction.Ignore)
                    &&(h.transform==r.root||h.transform.IsChildOf(r.root)))return .42f;
            }
            return 1;
        }
        public void StoreIncident(Vector3 p)=>Report(p);
        public void PatrolSighting(Vector3 p){if(Wanted>=2){Wanted=3;lastSeen=Time.time;searchUntil=lastSeen+24;report=p;}}
        void Report(Vector3 p){
            // The contact victim is a direct witness; dispatch is delayed rather than instantaneous.
            if(Wanted!=0){report=p;lastSeen=Time.time;return;}Wanted=1;report=p;reportAt=Time.time+7;lastSeen=Time.time;searchUntil=Time.time+35;contact=0;
        }
        void Move(Resident r,Vector3 target,float speed,float dt){
            var direction=Flat(target-r.root.position);if(direction.sqrMagnitude<.2f){r.avatar.Pose(0,dt);return;}
            direction.Normalize();r.root.rotation=Quaternion.Slerp(r.root.rotation,Quaternion.LookRotation(direction),dt*7);
            var old=r.root.position;r.motor.Move((direction*speed+Vector3.down*2)*dt);
            float m=Flat(r.root.position-old).magnitude/Mathf.Max(.001f,dt);r.avatar.Pose(Mathf.Clamp01(m/3.6f),dt,metersPerSecond:m);
            r.blocked=m<.08f?r.blocked+dt:0;
        }
        public void Tick(Vector3 focus,Transform player,bool onFoot,SurveyNativeCar car,bool driving,float dt,ref float health,bool guard,float guardStart=-10){
            var practice=residents[residents.Length-1];
            if(sparring==null&&practice.active&&Time.time>=sparringCleanup){practice.active=false;practice.root.gameObject.SetActive(false);}
            if(sparring!=null&&(!onFoot||Vector3.Distance(Flat(player.position),Flat(sparring.root.position))>12||health<=0))EndSparring(false);
            if(Time.time>nextSpawn+.35f){
                nextSpawn=Time.time;
                for(int k=officerIndex;k>=officerIndex-1;k--){
                    var unit=residents[k];
                    if(!unit.active&&(k==officerIndex||Wanted>=2))Spawn(unit,Wanted>=2?report:focus);
                }
                foreach(var r in residents){
                    if(r==residents[residents.Length-1])continue;
                    if(r.active&&(!r.officer||Wanted==0||r.health<=0)&&Vector3.Distance(Flat(focus),Flat(r.root.position))>145){
                        if(r.ignored)Physics.IgnoreCollision(r.motor,r.ignored,false);r.ignored=null;r.active=false;r.root.gameObject.SetActive(false);
                    }
                    if(!r.active){if(r.officer)continue;Spawn(r,focus);break;}
                }
            }
            if(Wanted==1&&Time.time>=reportAt){Wanted=2;searchUntil=Time.time+36;}
            var suspect=driving?car.Root:player;
            if(Wanted>=2){
                foreach(var unit in residents){
                    if(!unit.officer||!unit.active||unit.health<=0||!(onFoot||driving))continue;
                    if(Vector3.Distance(unit.root.position,focus)<35&&Visible(unit.root,suspect)){
                        lastSeen=Time.time;searchUntil=lastSeen+24;report=focus;Wanted=3;break;
                    }
                }
                if(Time.time-lastSeen>22||Time.time>searchUntil)Clear();
            }
            bool apprehending=false;
            foreach(var r in residents){
                if(!r.active)continue;
                r.avatar.Restraint(0);if(r.sidearm)r.sidearm.gameObject.SetActive(false);
                if(r.tracer&&Time.time>r.tracerUntil)r.tracer.enabled=false;
                // A defeated identity never recovers. Only a distant, culled slot can be assigned a new pedestrian.
                if(r.health<=0&&r!=practice){
                    if(r.motor.enabled){
                        if(Time.time<r.until)r.motor.Move((r.recoil*(r.until-Time.time)*2+Vector3.down*2)*dt);
                        else{
                            if(r.ignored)Physics.IgnoreCollision(r.motor,r.ignored,false);
                            r.ignored=null;r.motor.enabled=false;
                        }
                    }
                    r.avatar.Pose(0,dt,knocked:true);continue;
                }
                if(driving&&car.Speed>4.4f&&Time.time>=r.knock&&!r.ignored){
                    Vector3 p=car.Root.InverseTransformPoint(r.root.position);float direction=Mathf.Sign(car.ForwardSpeed);
                    if(Mathf.Abs(p.x)<1.4f&&Mathf.Abs(p.y)<1.3f&&p.z*direction>.4f&&p.z*direction<2.35f+car.Speed*dt){
                        r.knock=Time.time+3.5f;r.health=0;r.hostile=false;if(locked==r)Unlock();r.until=Time.time+.8f;r.recoil=Flat(car.Body.linearVelocity).normalized;r.ignored=car.Chassis;
                        Physics.IgnoreCollision(r.motor,r.ignored,true);car.Condition.ApplyImpact(car.Speed,.32f);Report(car.Root.position);
                    }
                }
                if(r.ignored&&Time.time>=r.knock&&Vector3.Distance(Flat(r.root.position),Flat(car.Root.position))>3.4f){Physics.IgnoreCollision(r.motor,r.ignored,false);r.ignored=null;}
                if(Time.time<r.knock||r.ignored){
                    r.motor.Move((r.recoil*Mathf.Max(0,r.until-Time.time)*2+Vector3.down*2)*dt);r.avatar.Pose(0,dt,knocked:true);continue;
                }
                if(Time.time<r.until){r.motor.Move((r.recoil*1.4f+Vector3.down*2)*dt);r.avatar.Pose(0,dt,true);continue;}
                if(r.officer&&Wanted>=2){
                    r.hostile=false;r.attackTime=0;
                    float range=Vector3.Distance(r.root.position,focus);
                    if(armedIncident&&Wanted==3&&onFoot&&range>=3.5f&&range<25&&Visible(r.root,player)){
                        var v=Flat(player.position-r.root.position);
                        if(v.sqrMagnitude>.01f)r.root.rotation=Quaternion.Slerp(r.root.rotation,Quaternion.LookRotation(v),dt*12);
                        r.avatar.Pose(0,dt,true);
                        r.sidearm.gameObject.SetActive(true);
                        var eye=r.root.position+Vector3.up*1.27f;
                        var target=player.position+Vector3.up*1.15f;
                        if(Time.time>=r.nextShot){
                            r.nextShot=Time.time+1.05f+(float)random.NextDouble()*.65f;
                            if(Visible(r.root,player)){
                                bool lands=random.NextDouble()<.63;
                                var end=lands?target:target+r.root.right*(random.Next(2)==0?-1.1f:1.1f);
                                r.tracer.SetPosition(0,eye);r.tracer.SetPosition(1,end);r.tracer.enabled=true;r.tracerUntil=Time.time+.075f;shotSoundAt=Time.time;
                                if(lands)health=Mathf.Max(0,health-(guard?4:9));
                            }
                        }
                        continue;
                    }
                    float reach=driving?2.95f:1.85f;
                    bool inReach=(onFoot||driving&&car.Speed<1.4f)&&Wanted==3&&Time.time>=escapeGrace&&
                        Vector3.Distance(r.root.position,focus)<reach&&Visible(r.root,suspect);
                    if(inReach){
                        var look=Flat(focus-r.root.position);
                        if(look.sqrMagnitude>.01f)r.root.rotation=Quaternion.LookRotation(look);
                        r.avatar.Restraint(Mathf.Clamp01((contact+.15f)/.62f),true);r.avatar.Pose(0,dt,true);apprehending=true;
                    }else{
                        if(r.blocked>.65f){
                            var path=net.Route(net.NearestNode(r.root.position),net.NearestNode(report));
                            if(path.Length>1){
                                r.detour=net.Nodes[path[1]].Position;r.viaUntil=Time.time+3.5f;
                            }else{
                                r.detour=r.root.position+r.root.right*(r.style==0?3:-3);r.viaUntil=Time.time+.8f;
                            }
                            r.blocked=0;
                        }
                        if(Flat(r.root.position-r.detour).sqrMagnitude<2)r.viaUntil=0;
                        Move(r,Time.time<r.viaUntil?r.detour:report,Wanted==3?4.85f:3.85f,dt);
                    }
                    continue;
                }
                if(r.hostile&&onFoot&&Vector3.Distance(Flat(r.root.position),Flat(player.position))<12){
                    var facing=Flat(player.position-r.root.position);float d=facing.magnitude;float now=Time.time;
                    if(d>.02f)r.root.rotation=Quaternion.Slerp(r.root.rotation,Quaternion.LookRotation(facing),1-Mathf.Exp(-dt*16));
                    if(d>1.65f){r.guarding=false;r.attackTime=0;Move(r,player.position,r.style==0?2.9f:2.3f,dt);continue;}
                    // Readable telegraph, active hit frame and recovery. Counter only in actual reach.
                    if(r.attackTime>0){
                        float age=now-r.attackTime,duration=r.attackMove==3?.68f:.56f;
                        if(!r.attackHit&&age>=.26f){r.attackHit=true;if(d<1.78f&&Visible(r.root,player)&&Vector3.Dot(r.root.forward,facing.normalized)>.5f){
                            if(r==locked&&guard&&now-guardStart<=.21f){
                                CounterWindow=now+.74f;r.until=now+.48f;r.attackTime=0;r.readyAt=now+.7f;
                                r.recoil=-facing.normalized*.48f;
                            }else health=Mathf.Max(0,health-(guard?2:r.attackMove==3?12:8));
                        }}
                        if(age<duration){r.avatar.Pose(0,dt,true,r.attackMove,age/duration);continue;}
                        r.attackTime=0;r.readyAt=now+(r.style==0?.38f:r.style==1?.71f:.92f);r.guardUntil=now+(r.style==1?.50f:.23f);
                    }
                    if(now>=r.readyAt&&d<1.65f){r.attackTime=now;r.attackHit=false;r.attackMove=(r.hits+r.style+(int)(now*10))%4;r.guarding=false;r.avatar.Pose(0,dt,true,r.attackMove,0);continue;}
                    r.guarding=now<r.guardUntil;
                    if(r.style==2&&d<1.15f)r.motor.Move((-facing.normalized*.75f+Vector3.down*2)*dt);
                    r.avatar.Pose(0,dt,true);continue;
                }
                if(r.hostile&&(!onFoot||Vector3.Distance(Flat(r.root.position),Flat(player.position))>12)){r.hostile=false;r.guarding=false;r.attackTime=0;r.flee=Time.time+4;}
                if(Time.time<r.flee){var away=Flat(r.root.position-focus).normalized;Move(r,r.root.position+away*12,3.55f,dt);continue;}
                if(Vector3.Distance(Flat(r.root.position),Flat(r.target))<1.2f||r.blocked>2){
                    var e=net.Edges[net.NearestEdge(r.root.position)];var a=net.Nodes[e.a].Position;var b=net.Nodes[e.b].Position;var side=Vector3.Cross(Vector3.up,(b-a).normalized)*(e.width*.5f+1.2f);
                    if(Vector3.Distance(r.root.position,a)<Vector3.Distance(r.root.position,b))r.target=b+side;else r.target=a+side;
                    r.blocked=0;
                }
                if(!net.Unsafe(r.target))Move(r,r.target,r.officer?1.4f:1.3f,dt);else r.avatar.Pose(0,dt);
            }
            // Count once even with several officers in reach. Breaking contact cancels the arrest.
            contact=apprehending?contact+dt:0;if(!apprehending)escape=0;
            if(contact>=3.4f&&health>0){progress.Spend(Mathf.Min(50,progress.Credits));Clear();arrested=true;}
        }
        public void Suspend(){
            Clear();
            foreach(var r in residents){
                if(r.ignored&&r.motor.enabled)Physics.IgnoreCollision(r.motor,r.ignored,false);
                r.ignored=null;r.active=false;r.root.gameObject.SetActive(false);
            }
        }
        public void LatePose(){foreach(var r in residents)if(r.active){
            r.avatar.LatePose();if(r.sidearm&&r.sidearm.gameObject.activeSelf){
                var direction=report-r.root.position+Vector3.up*.10f;
                var view=direction.sqrMagnitude>.01f?Quaternion.LookRotation(direction):r.root.rotation;
                r.avatar.FitWeapon(view,1,0,0,0);r.sidearm.SetPositionAndRotation(r.avatar.WeaponHandPosition,view);
            }
        }}
        public void Clear(){EndSparring(false);
            if(sparringCleanup>0){var rival=residents[residents.Length-1];rival.active=false;rival.root.gameObject.SetActive(false);sparringCleanup=0;}
            sparringWon=false;Unlock();Wanted=0;contact=escape=0;armedIncident=false;escapeGrace=0;foreach(var r in residents){r.hostile=false;r.flee=0;r.attackTime=0;r.guarding=false;r.avatar.Restraint(0);if(r.sidearm)r.sidearm.gameObject.SetActive(false);if(r.tracer)r.tracer.enabled=false;}}
    }
}
