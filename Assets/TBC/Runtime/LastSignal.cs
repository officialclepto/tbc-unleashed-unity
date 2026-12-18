using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TBC.Preview
{
    public sealed partial class SurveyCityPreview
    {
        sealed class Rival
        {
            public Transform root,weapon,pack;
            public CharacterController motor;
            public PreviewAvatar skin;
            public float shotAt,hp,cooldown,sight,aim,stuck,strafe,stagger;
            public int node,target,lootStep;public bool armed;public SignalSupply loot;public int[] lootPath;
        }
        readonly Rival[] rivals=new Rival[LastSignalRules.Entrants-1];
        readonly System.Random matchRandom=new System.Random();
        bool signalActive;
        bool signalDone=>signalActive&&signal.Finished;
        bool Competitive=>rangeActive||signalActive;
        LastSignalRules signal;
        int[] towardCore;
        Vector3 signalCore;
        Transform signalRoot;
        LineRenderer[] boundary;
        Transform veil;
        Material veilMaterial;
        Mesh veilMesh;
        ShotTrail rivalTrail;
        float signalNoticeUntil,warningUntil;
        string signalNotice;
        Vector3 incoming;
        float ZoneDistance=>Flat(Focus-signalCore).magnitude;
        float Dice()=>(float)matchRandom.NextDouble();

        void CreateSignal(){
            signalRoot=stage.Group("Last Signal / downtown",Vector3.zero);
            rivalTrail=new ShotTrail(stage);
            var shader=Resources.Load<Shader>("SignalVeil");
            if(shader&&shader.isSupported){
                veil=stage.Group("Blue boundary",Vector3.zero,signalRoot);
                const int count=112;
                var points=new Vector3[count*2];var indices=new int[count*6];
                for(int j=0;j<count;j++){
                    float a=j*Mathf.PI*2/count;int k=j*2,n=(k+2)%points.Length;
                    points[k]=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));points[k+1]=points[k]+Vector3.up*17;
                    indices[j*6]=k;indices[j*6+1]=n;indices[j*6+2]=n+1;
                    indices[j*6+3]=k;indices[j*6+4]=n+1;indices[j*6+5]=k+1;
                }
                veilMesh=new Mesh{name="Safe zone wall",vertices=points,triangles=indices};
                veil.gameObject.AddComponent<MeshFilter>().sharedMesh=veilMesh;
                var draw=veil.gameObject.AddComponent<MeshRenderer>();draw.shadowCastingMode=ShadowCastingMode.Off;
                veilMaterial=new Material(shader);draw.sharedMaterial=veilMaterial;
            }
            boundary=new LineRenderer[veil?1:3];
            for(int i=0;i<boundary.Length;i++){
                var loop=stage.Group("Exclusion ring",Vector3.up*(.14f+i*1.35f),signalRoot).gameObject.AddComponent<LineRenderer>();
                loop.useWorldSpace=false;loop.loop=true;loop.positionCount=112;loop.sharedMaterial=rivalTrail.Glow;
                loop.shadowCastingMode=ShadowCastingMode.Off;loop.receiveShadows=false;
                for(int j=0;j<112;j++){
                    float a=j*Mathf.PI*2/112;
                    loop.SetPosition(j,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));
                }
                boundary[i]=loop;
            }
            for(int i=0;i<rivals.Length;i++){
                var t=stage.Group("Challenger "+(i+1),Vector3.zero,signalRoot);
                var m=t.gameObject.AddComponent<CharacterController>();
                m.radius=.33f;m.height=1.8f;m.center=Vector3.up*.9f;m.skinWidth=.035f;
                var skin=new PreviewAvatar(stage,t,Color.HSVToRGB(.03f+i*.04f,.78f,.65f),"Characters/Civilian"+(i%3+1));
                var rig=stage.Group("Signal kit",new Vector3(.2f,1.26f,.23f),t);
                if(!gear.CopyEventRifle(rig)){
                stage.Box("Receiver",new Vector3(0,0,.17f),new Vector3(.093f,.134f,.52f),new Color(.09f,.09f,.12f),false,rig);
                stage.Box("Sight",new Vector3(0,.11f,.09f),new Vector3(.07f,.08f,.16f),new Color(.16f,.18f,.2f),false,rig);
                stage.Box("Barrel",new Vector3(0,.01f,.53f),new Vector3(.05f,.05f,.25f),new Color(.15f,.18f,.18f),false,rig);
                }
                var pack=stage.Group("Kit",Vector3.zero,t);
                stage.Box("Signal pack",new Vector3(0,1.25f,-.19f),new Vector3(.34f,.44f,.17f),new Color(.21f,.16f,.12f),false,pack);
                stage.Box("Rescue stripe",new Vector3(0,1.29f,-.284f),new Vector3(.33f,.058f,.015f),new Color(1,.42f,.1f),false,pack);
                rivals[i]=new Rival{root=t,motor=m,skin=skin,weapon=rig,pack=pack};
            }
        }
        void BeginSignal(){
            if(!signalRoot)CreateSignal();
            signal=new LastSignalRules();signalActive=true;signalRoot.gameObject.SetActive(true);
            people.Suspend();traffic.Suspend();car.Root.gameObject.SetActive(false);heli.Root.gameObject.SetActive(false);
            foreach(var r in rivals)r.root.gameObject.SetActive(false);
            int center=roads.NearestNode(new Vector3(2,0,-43));
            signalCore=roads.Nodes[center].Position;world.Tick(signalCore,night,visuals.AllowAuxiliaryLights);
            Physics.SyncTransforms();
            // One breadth-first flood for all rivals. Paths stay inside the initial circle.
            towardCore=new int[roads.Nodes.Length];for(int i=0;i<towardCore.Length;i++)towardCore[i]=-1;
            var pool=new List<int>{center};towardCore[center]=center;
            for(int i=0;i<pool.Count;i++){
                foreach(int e in roads.Links[pool[i]]){
                    int n=roads.Other(e,pool[i]);
                    if(towardCore[n]>=0||(roads.Nodes[n].Position-signalCore).magnitude>LastSignalRules.InitialRadius-3)continue;
                    towardCore[n]=pool[i];pool.Add(n);
                }
            }
            // Farthest point sampling avoids identical starts on duplicate survey junctions.
            var starts=new List<Vector3>();
            for(int i=-1;i<rivals.Length;i++){
                int best=-1;float bestScore=-1;
                foreach(int node in pool){
                    Vector3 point=roads.Nodes[node].Position;
                    float clearance=Vector3.Distance(point,signalCore)*.68f;
                    foreach(var used in starts)clearance=Mathf.Min(clearance,Vector3.Distance(point,used));
                    if(clearance<8||roads.InWater(point))continue;
                    if(Physics.CheckCapsule(point+Vector3.up*.47f,point+Vector3.up*1.48f,.34f,~(1<<2),QueryTriggerInteraction.Ignore))continue;
                    float score=clearance*(.78f+.22f*Dice());
                    if(score>bestScore){bestScore=score;best=node;}
                }
                if(best<0){
                    LeaveSignal();ResetToHome();message="Match unavailable. Clear the downtown spawn lanes.";return;
                }
                var p=roads.Nodes[best].Position;starts.Add(p);
                var rot=Quaternion.LookRotation(signalCore-p);
                if(i<0){ExitAt(p+Vector3.up*.16f,rot.eulerAngles.y);continue;}
                var bot=rivals[i];bot.root.SetPositionAndRotation(p+Vector3.up*.16f,rot);
                bot.motor.enabled=true;bot.root.gameObject.SetActive(true);bot.weapon.gameObject.SetActive(true);bot.pack.gameObject.SetActive(true);bot.shotAt=-10;
                bot.hp=100;bot.node=best;bot.cooldown=3+Dice()*2;bot.target=-2;
                bot.aim=bot.stagger=bot.stuck=0;bot.sight=Dice()*.3f;bot.strafe=Dice()>.5f?1:-1;
                bot.skin.Pose(0,1);
            }
            gear.Practice(true);StartDeployment(starts);
            warningUntil=0;signalNoticeUntil=Time.time+4;signalNotice="AIRBORNE   /   PRESS JUMP";
            focus=Focus;Physics.SyncTransforms();UpdateBoundary();
            message="TBC ROYAL   /   Free-for-all";
        }
        void DisposeSignal(){
            rivalTrail?.Dispose();if(veilMaterial)Destroy(veilMaterial);if(veilMesh)Destroy(veilMesh);
        }
        void LateSignal(){
            foreach(var bot in rivals){
                if(!bot.root.gameObject.activeSelf)continue;bot.skin.LatePose();if(bot.hp<=0||!bot.motor.enabled||!bot.armed)continue;
                float kick=Mathf.Clamp01(1-(Time.time-bot.shotAt)*8);
                bot.weapon.localRotation=Quaternion.Euler(-kick*6+(bot.target==-2?16:0),0,0);
                bot.skin.FitWeapon(bot.weapon.rotation,3,0,0,kick);
                bot.weapon.position=bot.skin.WeaponHandPosition;
            }
        }
        void UpdateBoundary(){
            if(veil){veil.position=signalCore;veil.localScale=new Vector3(signal.Radius,1,signal.Radius);}
            for(int i=0;i<boundary.Length;i++){
                var line=boundary[i];line.transform.position=signalCore+Vector3.up*(.14f+i*1.35f);
                line.transform.localScale=Vector3.one*Mathf.Max(.01f,signal.Radius);
                line.widthMultiplier=(i==0?.24f:.055f)*(1+.2f*Mathf.Sin(Time.time*5));
            }
        }
        void LeaveSignal(){
            StopDeployment();signalRoot.gameObject.SetActive(false);signalActive=false;
            car.Root.gameObject.SetActive(true);audio.ResumeEngine();heli.Root.gameObject.SetActive(true);
            gear.Practice(false);lastSafe=spawn;warningUntil=0;
            rivalTrail.Hide();
        }
        static bool ClearSight(Vector3 eye,Transform other){
            return !Physics.Linecast(eye,other.position+Vector3.up*1.14f,out var h,~0,QueryTriggerInteraction.Ignore)
                ||h.transform==other||h.transform.IsChildOf(other);
        }
        void HurtRival(Rival r,float amount,bool credit){
            if(signalDone||r.hp<=0||amount<=0)return;
            r.hp=Mathf.Max(0,r.hp-amount);
            if(credit){
                hitUntil=Time.time+.2f;downHit=r.hp<=0;headHit=gear.HeadHit;audio.Contact();
                r.stagger=.16f;
            }
            if(r.hp>0)return;
            r.motor.enabled=false;r.weapon.gameObject.SetActive(false);r.pack.gameObject.SetActive(false);signal.Eliminate(false,credit);
            if(credit){
                health=Mathf.Min(100,health+18);gear.Scavenge();
                signalNotice="ELIMINATION   /   +18 HEALTH   /   AMMO RECOVERED";signalNoticeUntil=Time.time+2;
            }
        }
        void SignalContact(RaycastHit hit,bool area,Vector3 point){
            foreach(var r in rivals){
                if(r.hp<=0||!r.motor.enabled)continue;
                bool direct=hit.collider&&(hit.transform==r.root||hit.transform.IsChildOf(r.root));
                if(!area){if(direct)HurtRival(r,gear.DamageFor(hit),true);continue;}
                float d=Vector3.Distance(r.root.position+Vector3.up,point);
                if(d<5.6f&&(direct||ClearSight(point+Vector3.up*.12f,r.root)))
                    HurtRival(r,Mathf.Lerp(115,12,Mathf.InverseLerp(1,5.6f,d)),true);
            }
        }
        int FindRival(Rival r,Vector3 eye){
            int result=-2;float best=52*52;
            for(int j=-1;j<rivals.Length;j++){
                if(j>=0&&(rivals[j]==r||rivals[j].hp<=0||!rivals[j].motor.enabled))continue;
                var t=j<0?player:rivals[j].root;
                float d=(r.root.position-t.position).sqrMagnitude;
                if(d>=best||!ClearSight(eye,t))continue;
                best=d;result=j;
            }
            return result;
        }
        void TickRival(Rival r,float dt){
            if(!r.root.gameObject.activeSelf||!r.motor.enabled&&r.hp>0)return;
            if(r.hp<=0){r.skin.Pose(0,dt,knocked:true);return;}
            var pos=r.root.position;float distance=Flat(pos-signalCore).magnitude;
            HurtRival(r,signal.Exposure(distance,dt),false);if(r.hp<=0||signalDone)return;
            if(dropClock<landedAt042+1.5f){r.skin.Pose(0,dt);return;}
            if(!r.armed&&LootRival(r,dt))return;
            var eye=pos+Vector3.up*1.32f;
            r.cooldown-=dt;r.sight-=dt;r.stagger-=dt;
            if(r.sight<=0){
                int candidate=FindRival(r,eye);
                if(candidate!=r.target){r.target=candidate;r.aim=0;}
                r.sight=.19f+.13f*Dice();
            }
            Transform foe=r.target==-1?player:r.target>=0&&rivals[r.target].hp>0&&rivals[r.target].motor.enabled?rivals[r.target].root:null;
            if(!r.armed)foe=null;
            if(Flat(roads.Nodes[r.node].Position-pos).magnitude<2)r.node=towardCore[r.node];
            var dir=Flat(roads.Nodes[r.node].Position-pos);
            bool retreat=distance>signal.Next-3;
            Vector3 move=dir.normalized;
            if(foe){
                var delta=Flat(foe.position-pos);float range=delta.magnitude;
                if(range>.05f)r.root.rotation=Quaternion.Slerp(r.root.rotation,Quaternion.LookRotation(delta),dt*10);
                r.aim+=dt;
                if(!retreat&&range<29)move=Vector3.Cross(Vector3.up,delta.normalized)*r.strafe*.47f;
                if(r.armed&&r.cooldown<=0&&r.aim>.56f&&r.stagger<=0&&ClearSight(eye,foe)){
                    bool hit=Dice()<Mathf.Lerp(.82f,.24f,range/52);
                    var aimPoint=foe.position+Vector3.up*1.14f;
                    r.shotAt=Time.time;
                    float audible=Vector3.Distance(player.position,pos);
                    if(audible<52)audio.DistantShot(audible);
                    rivalTrail.Draw(eye+r.root.forward*.68f,hit?aimPoint:aimPoint+Vector3.up*1.35f,hit);
                    if(hit&&r.target==-1){SignalDamage(10);incoming=pos;warningUntil=Time.time+.9f;}
                    else if(hit)HurtRival(rivals[r.target],20,false);
                    r.cooldown=.47f+Dice()*.5f;r.strafe=-r.strafe;
                }
            }else if(dir.sqrMagnitude>.04f)r.root.rotation=Quaternion.Slerp(r.root.rotation,Quaternion.LookRotation(dir),dt*8);
            if(dir.sqrMagnitude<.36f&&!foe)move=Vector3.zero;
            if(r.stuck>.42f)move=Vector3.Cross(Vector3.up,dir.normalized)*r.strafe;
            if(r.stuck>1.1f){r.stuck=0;r.strafe=-r.strafe;}
            float speed=r.stagger>0?.45f:retreat?4.25f:2.65f;
            r.motor.Move((move*speed+Vector3.down*2.5f)*dt);
            float actual=Flat(r.root.position-pos).magnitude/Mathf.Max(.001f,dt);
            if(actual<.2f&&move.sqrMagnitude>.01f||r.stuck>.42f)r.stuck+=dt;else r.stuck=0;
            r.skin.Pose(Mathf.Clamp01(actual/4),dt,foe!=null,metersPerSecond:actual);

        }
        void TickSignal(float dt){
            CollectSignalSupplies();signal.Tick(dt);rivalTrail.Tick();UpdateBoundary();
            health=Mathf.Max(0,health-signal.Exposure(ZoneDistance,dt));
            if(focus.y<-3||roads.Unsafe(focus))health=0;
            foreach(var r in rivals){
                if(health<=0||signalDone)break;
                TickRival(r,dt);
            }
            if(health<=0)signal.Eliminate(true,false);
            if(signalDone){SyncPause(true);Stow();}
        }
        void SignalResults(Rect safe){
            front.Paint(safe,new Color(.01f,.03f,.05f,.82f));float x=safe.center.x-220,y=safe.center.y-132;
            front.Paint(new Rect(x,y,440,264),front.Ink,12);
            Center(new Rect(x,y+20,440,27),"TBC ROYAL    /    PORT HURON",15,front.Mint);
            Center(new Rect(x,y+56,440,55),signal.Place==1?"LAST SURVIVOR":"PLACED   #"+signal.Place,34,Color.white);
            Center(new Rect(x,y+119,440,25),$"{signal.Kills} ELIMINATIONS     /     {signal.Elapsed:0} SECONDS",14,front.Gold);
            if(front.Button(new Rect(x+20,y+187,192,49),"PLAY AGAIN",true)){StartSession(8);SyncPause(false);}
            if(front.Button(new Rect(x+228,y+187,192,49),"DOWNTOWN")){StartSession(0);SyncPause(false);}
        }
    }
}
