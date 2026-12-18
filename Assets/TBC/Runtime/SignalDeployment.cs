using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    public sealed partial class SurveyCityPreview
    {
        enum DropPhase{Ground,Aircraft,Freefall,Glide}
        DropPhase dropPhase;
        Transform transport; float dropClock,glideClock,signalArmor;
        Vector3 boardingPoint,dropVelocity; float deployedAt;float landedAt042;float dropClearance042; Vector3[] dropTargets,dropOrigins; float[] botDropTimes;
        Transform[] botCanopies;
        readonly List<SignalSupply> supplies=new List<SignalSupply>();
        int lootMask;
        readonly List<Transform> supplyHuts=new List<Transform>();
        sealed class SignalSupply{public Transform root;public int kit;public bool taken;}
        bool Dropping=>signalActive&&dropPhase!=DropPhase.Ground;
        void BuildTransport(){
            if(transport)return;
            transport=stage.Group("Last Signal transport aircraft",Vector3.zero,signalRoot);
            Color body=new Color(.42f,.49f,.46f),dark=new Color(.12f,.17f,.19f),mark=new Color(.90f,.65f,.25f);
            stage.Part("Transport fuselage",PrimitiveType.Sphere,Vector3.zero,new Vector3(3.4f,3.4f,18),body,false,transport);
            stage.Part("Nose glazing",PrimitiveType.Sphere,new Vector3(0,.65f,6.8f),new Vector3(2.5f,1.35f,3.2f),dark,false,transport);
            stage.Box("Main wing",new Vector3(0,.35f,.8f),new Vector3(24,.40f,3.9f),body,false,transport);
            stage.Box("Tailplane",new Vector3(0,1.3f,-7.2f),new Vector3(8,.25f,2.2f),body,false,transport);
            stage.Box("Vertical fin",new Vector3(0,2.4f,-7),new Vector3(.3f,2.8f,2.6f),body,false,transport);
            foreach(float x in new[]{-6.1f,6.1f,-3.1f,3.1f}){
                stage.Part("Engine pod",PrimitiveType.Sphere,new Vector3(x,-.2f,1.4f),new Vector3(1.3f,1.25f,3.2f),dark,false,transport);
                stage.Box("Wing marking",new Vector3(x,.58f,.7f),new Vector3(.5f,.035f,3.8f),mark,false,transport);
            }
            botCanopies=new Transform[rivals.Length];
            for(int i=0;i<rivals.Length;i++){
                var t=RamAirCanopy042.Build(stage,rivals[i].root,i%2==0?mark:new Color(.28f,.51f,.59f),dark);
                botCanopies[i]=t;t.gameObject.SetActive(false);
            }
        }
        Vector3 TransportAt(float t)=>signalCore+new Vector3(Mathf.Lerp(-signal.Radius*.78f,signal.Radius*.78f,Mathf.Clamp01(t/15f)),105,signal.Radius*.19f);
        void StartDeployment(List<Vector3> starts){
            input.Locked=false;input.SprintLock=false;BuildTransport();dropPhase=DropPhase.Aircraft;dropClock=glideClock=signalArmor=0;dropVelocity=Vector3.zero;lootMask=0;landedAt042=float.PositiveInfinity;dropClearance042=105;
            boardingPoint=starts[0];dropTargets=new Vector3[rivals.Length];dropOrigins=new Vector3[rivals.Length];botDropTimes=new float[rivals.Length];
            for(int i=0;i<rivals.Length;i++){
                dropTargets[i]=starts[i+1];botDropTimes[i]=1+Dice()*12;
                dropOrigins[i]=TransportAt(botDropTimes[i]);
                rivals[i].motor.enabled=false;rivals[i].root.gameObject.SetActive(false);
                rivals[i].armed=false;rivals[i].lootPath=null;rivals[i].loot=null;rivals[i].weapon.gameObject.SetActive(false);botCanopies[i].gameObject.SetActive(false);
            }
            foreach(var supply in supplies)if(supply.root)Destroy(supply.root.gameObject);supplies.Clear();
            foreach(var hut in supplyHuts)if(hut)Destroy(hut.gameObject);supplyHuts.Clear();
            Physics.SyncTransforms();
            for(int i=0;i<starts.Count;i++){
                var at=starts[i]+Vector3.up*.14f;
                int near=roads.NearestNode(starts[i]);
                foreach(int link in roads.Links[near]){var other=roads.Nodes[roads.Other(link,near)].Position;at=Vector3.MoveTowards(at,other,Mathf.Min(18,Vector3.Distance(at,other)*.55f))+Vector3.up*.14f;break;}
                // Displace from the sampled junction, but keep the pickup on dry walkable ground.
                SpawnSupply(at,1+i%(PortArsenal.Catalog.Length-1));
                if(i%2==0)SpawnSupply(at+Vector3.right*1.1f,-1);
                TrySupplyHut(starts[i],i);
            }
            transport.gameObject.SetActive(true);transport.SetPositionAndRotation(TransportAt(0),Quaternion.Euler(0,90,0));
            motor.enabled=false;mode=Mode.Parachute;first=false;yaw=90;pitch=12;
            player.position=transport.position+Vector3.up*1.8f;player.gameObject.SetActive(false);
            gear.Select(0);input.Armed=false;input.Locked=false;focus=Focus;canopy.gameObject.SetActive(false);
            signalNotice="AIRBORNE   /   JUMP WHEN READY";signalNoticeUntil=Time.time+15;
        }
        void TrySupplyHut(Vector3 anchor,int index){
            if(index%2!=0)return;
            for(int i=0;i<12;i++){
                float angle=i*Mathf.PI/6;var p=anchor+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*17;
                if(roads.Clearance(p)<4||roads.Unsafe(p)||Vector3.Distance(p,signalCore)>signal.Radius-5)continue;
                if(Physics.CheckBox(p+Vector3.up*1.5f,new Vector3(3,1.35f,3),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))continue;
                bool clear=true;foreach(var hut in supplyHuts)if(Vector3.Distance(hut.position,p)<8){clear=false;break;}if(!clear)continue;
                var r=stage.Group("Open supply shelter",p,signalRoot);supplyHuts.Add(r);
                var wall=new Color(.32f,.35f,.30f);
                foreach(float side in new[]{-1f,1f})stage.Box("Side wall",new Vector3(side*2.1f,1.35f,0),new Vector3(.18f,2.7f,4.3f),wall,true,r);
                stage.Box("Rear wall",new Vector3(0,1.35f,2.1f),new Vector3(4.3f,2.7f,.18f),wall,true,r);
                stage.Box("Roof",new Vector3(0,2.85f,0),new Vector3(4.5f,.18f,4.5f),new Color(.16f,.21f,.23f),true,r);
                stage.Sign("SUPPLIES",new Vector3(0,2.55f,-2.17f),Vector3.zero,.5f,Color.white,r);
                SpawnSupply(p+Vector3.up*.13f,1+(index+3)%(PortArsenal.Catalog.Length-1));SpawnSupply(p+Vector3.right*1.2f+Vector3.up*.13f,-1);return;
            }
        }
        void SpawnSupply(Vector3 pos,int kit){
            if(roads.InWater(pos)||roads.Unsafe(pos))return;
            var r=stage.Group("Signal supply cache",pos,signalRoot);
            var tint=kit==-1?new Color(.16f,.65f,.77f):new Color(.75f,.56f,.20f);
            stage.Box(kit==-1?"Armor case":"Equipment case",new Vector3(0,.16f,0),new Vector3(.62f,.30f,.42f),tint,false,r);
            stage.Box("Case band",new Vector3(0,.32f,0),new Vector3(.12f,.025f,.43f),new Color(.09f,.13f,.16f),false,r);
            stage.Part("Pickup beacon",PrimitiveType.Cylinder,new Vector3(0,.7f,0),new Vector3(.065f,.6f,.065f),tint,false,r);
            supplies.Add(new SignalSupply{root=r,kit=kit});
        }
        void BeginFreefall(){
            dropPhase=DropPhase.Freefall;glideClock=0;player.gameObject.SetActive(true);motor.enabled=false;
            player.position=transport.position+Vector3.down*2;motor.enabled=true;
            dropVelocity=transport.forward*14+Vector3.down*12;pitch=20;signalNotice="FREEFALL  /  STEER • JUMP TO OPEN CHUTE";signalNoticeUntil=Time.time+6;
        }
        void OpenGlide(){
            dropPhase=DropPhase.Glide;deployedAt=dropClock;canopy.gameObject.SetActive(true);
            signalNotice="CHUTE OPEN  /  STEER TO DRY LAND";signalNoticeUntil=Time.time+4;
        }
        // Rivals keep descending even after the player touches down. No weapons are issued in the air.
        void TickBotDrops(){
            for(int i=0;i<rivals.Length;i++){
                var r=rivals[i];float t=(dropClock-botDropTimes[i])/(13.0f+i%4);
                if(t<0||r.motor.enabled||r.hp<=0)continue;
                if(!r.root.gameObject.activeSelf)r.root.gameObject.SetActive(true);
                botCanopies[i].gameObject.SetActive(t>=.38f&&t<1);
                float descent=t<.38f?Mathf.Lerp(0,.63f,Mathf.Clamp01(t/.38f)):Mathf.Lerp(.63f,1,Mathf.Clamp01((t-.38f)/.62f));
                var p=Vector3.Lerp(dropOrigins[i],dropTargets[i]+Vector3.up*.17f,Mathf.Clamp01(t));
                p.y=Mathf.Lerp(dropOrigins[i].y,dropTargets[i].y+.17f,descent);r.root.position=p;
                var steer=Flat(dropTargets[i]-dropOrigins[i]);if(steer.sqrMagnitude>.1f)r.root.rotation=Quaternion.LookRotation(steer);
                r.skin.AirPose0411(t<.38f,Vector2.zero,Time.deltaTime);
                if(t>=1){r.skin.EndAir0411(true);r.motor.enabled=true;r.cooldown=2.2f+Dice()*2;r.weapon.gameObject.SetActive(false);}
            }
        }
        bool TickSignalDeployment(float dt){
            dropClock+=dt;TickBotDrops();
            if(dropClock<18)transport.position=TransportAt(dropClock)+Vector3.right*Mathf.Max(0,dropClock-15)*26;
            else transport.gameObject.SetActive(false);
            if(dropPhase==DropPhase.Ground)return false;
            if(dropPhase==DropPhase.Aircraft){
                player.position=transport.position+Vector3.up*1.8f;focus=Focus;
                if(input.Pressed(1)||input.Pressed(7)||input.Pressed(0)||dropClock>=14.8f)BeginFreefall();
            }else{
                glideClock+=dt;var look=input.Look;yaw+=look.x*.17f;pitch=Mathf.Clamp(pitch-look.y*.15f,-8,55);
                var heading=Quaternion.Euler(0,yaw,0);
                Vector3 steer=heading*new Vector3(input.Move.x,0,input.Move.y);
                Vector3 home=Flat(boardingPoint-player.position);
                bool neutral=input.Move.sqrMagnitude<.04f;
                if(neutral)steer=home.sqrMagnitude>45*45?home.normalized*.7f:heading*Vector3.forward*.6f;
                dropClearance042=Physics.Raycast(player.position-Vector3.up*.10f,Vector3.down,out var ground,150,~(1<<2),QueryTriggerInteraction.Ignore)?ground.distance+.10f:Mathf.Max(0,player.position.y);
                bool free=dropPhase==DropPhase.Freefall;
                if(free&&(dropClearance042<42||glideClock>.55f&&input.Pressed(1))){OpenGlide();free=false;}
                bool flare=!free&&dropClearance042<12&&input.Move.y<-.35f;
                float sink=free?Mathf.Lerp(23,38,Mathf.Max(0,input.Move.y)):flare?2.8f:Mathf.Lerp(4.0f,6.5f,Mathf.Max(0,input.Move.y));
                if(flare)steer=heading*Vector3.forward*.28f+heading*Vector3.right*input.Move.x*.4f;
                Vector3 desired=Vector3.ClampMagnitude(steer,1)*(free?24:16)+Vector3.down*sink;
                dropVelocity=Vector3.Lerp(dropVelocity,desired,1-Mathf.Exp(-dt*(free?2.8f:4.6f)));
                if(Flat(dropVelocity).sqrMagnitude>.5f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(Flat(dropVelocity)),dt*5);
                canopy.localRotation=Quaternion.Euler(Mathf.Clamp(input.Move.y*12,-12,12),0,-input.Move.x*24);
                var collision=motor.Move(dropVelocity*dt);avatar.AirPose0411(free,input.Move,dt);
                if((collision&CollisionFlags.Below)!=0||motor.isGrounded||player.position.y<.20f||glideClock>40){
                    var p=player.position;
                    if(roads.Unsafe(p)||roads.InWater(p)||p.y>10){p=roads.Nodes[roads.NearestNode(p)].Position+Vector3.up*.15f;if(roads.Unsafe(p)||roads.InWater(p))p=boardingPoint+Vector3.up*.15f;}
                    ExitAt(p+Vector3.up*.05f,yaw);canopy.gameObject.SetActive(false);canopy.localRotation=Quaternion.identity;dropPhase=DropPhase.Ground;landedAt042=dropClock;avatar.EndAir0411(true);
                    signalNotice="SCAVENGE GOLD CASES   /   BLUE CASES = ARMOR";signalNoticeUntil=Time.time+5;
                }
            }
            focus=Focus;world.Tick(focus,night,visuals.AllowAuxiliaryLights);Physics.SyncTransforms();
            return true;
        }
        // Seek a real shared case along the street graph; losing a case to another entrant triggers a reroute.
        bool LootRival(Rival r,float dt){
            if(r.armed)return false;
            if(r.loot==null||r.loot.taken||!r.loot.root){
                float distance=float.MaxValue;r.loot=null;
                foreach(var item in supplies){if(item.kit<=0||item.taken||!item.root)continue;float d=Flat(item.root.position-r.root.position).sqrMagnitude;if(d<distance){r.loot=item;distance=d;}}
                if(r.loot!=null){r.lootPath=roads.Route(roads.NearestNode(r.root.position),roads.NearestNode(r.loot.root.position));r.lootStep=0;}
            }
            if(r.loot==null)return false;
            if(Vector3.Distance(r.root.position,r.loot.root.position)<2.1f){
                r.loot.taken=true;r.loot.root.gameObject.SetActive(false);r.armed=true;r.weapon.gameObject.SetActive(true);r.cooldown=1.8f+Dice()*1.8f;r.loot=null;return false;
            }
            Vector3 target=r.loot.root.position;
            if(r.lootPath!=null&&r.lootStep<r.lootPath.Length){target=roads.Nodes[r.lootPath[r.lootStep]].Position;if(Flat(target-r.root.position).sqrMagnitude<4)r.lootStep++;}
            var dir=Flat(target-r.root.position);if(dir.sqrMagnitude>.03f){r.root.rotation=Quaternion.Slerp(r.root.rotation,Quaternion.LookRotation(dir),dt*9);r.motor.Move((dir.normalized*4.6f+Vector3.down*2.5f)*dt);}
            r.skin.Pose(.9f,dt,metersPerSecond:4.6f);return true;
        }
        void CollectSignalSupplies(){
            foreach(var supply in supplies){
                if(supply.taken||!supply.root||Vector3.Distance(player.position,supply.root.position)>2.0f)continue;
                supply.taken=true;supply.root.gameObject.SetActive(false);
                if(supply.kit==-1){signalArmor=Mathf.Min(100,signalArmor+50);signalNotice="ARMOR   /   "+signalArmor.ToString("0");}
                else{
                    lootMask|=1<<supply.kit;
                    if(!gear.Armed)Equip(supply.kit);else gear.Scavenge();
                    signalNotice="EQUIPMENT RECOVERED   /   "+PortArsenal.Catalog[supply.kit].Name.ToUpperInvariant();
                }
                signalNoticeUntil=Time.time+2;
            }
        }
        void StopDeployment(){
            dropPhase=DropPhase.Ground;avatar?.EndAir0411();if(rivals!=null)foreach(var r in rivals)if(r!=null)r.skin?.EndAir0411();if(transport)transport.gameObject.SetActive(false);
            if(canopy)canopy.gameObject.SetActive(false);if(player)player.gameObject.SetActive(true);
            if(motor&&!motor.enabled)motor.enabled=true;
            if(botCanopies!=null)foreach(var c in botCanopies)if(c)c.gameObject.SetActive(false);
        }
        bool SignalHasKit(int slot)=>slot==0||(lootMask&(1<<slot))!=0;
        void SignalDamage(float amount){float absorbed=Mathf.Min(signalArmor,amount*.60f);signalArmor-=absorbed;health=Mathf.Max(0,health-(amount-absorbed));}
    }
}
