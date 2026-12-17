using UnityEngine;
namespace TBC.Preview {
    public sealed partial class SurveyCityPreview {
        const int raceLaps041=3;
        const float raceRX041=53,raceRZ041=32;
        Transform raceRoot041;readonly Transform[] raceCars041=new Transform[3];readonly Rigidbody[] raceBodies041=new Rigidbody[3];
        readonly float[] raceRivalProgress041=new float[3];readonly float[] raceRivalSpeed041={17.3f,18.7f,19.6f};
        bool race041,raceDone041;float raceStart041,raceProgress041,racePrevious041,raceTime041,raceFinishWait041;int racePlace041,raceFinishers041;
        Vector3 RacePoint041(float angle,float lane=0)=>raceRoot041.position+new Vector3(Mathf.Sin(angle)*(raceRX041+lane),0,Mathf.Cos(angle)*(raceRZ041+lane));
        Quaternion RaceHeading041(float angle,float lane=0)=>Quaternion.LookRotation(new Vector3(Mathf.Cos(angle)*(raceRX041+lane),0,-Mathf.Sin(angle)*(raceRZ041+lane)));
        void BuildRace041(){
            raceRoot041=stage.Group("BABY DRIVER / private stock-car circuit",locations.Places[8].Lot+Vector3.up*90);
            var asphalt=new Color(.14f,.15f,.17f);var grass=new Color(.13f,.27f,.14f);var rail=new Color(.69f,.70f,.71f);var white=new Color(.92f,.92f,.89f);
            art.Surface("Circuit tarmac",new Vector3(0,-.11f,0),new Vector3(132,.22f,92),asphalt,"asphalt",true,raceRoot041,new Vector2(44,30),.23f);
            // Closed infield/outside rails keep the physical car on the course.
            const int count=64;
            for(int i=0;i<count;i++){
                float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count;
                foreach(float lane in new[]{-7.3f,7.3f}){
                    var p=RacePoint041(a,lane)-raceRoot041.position;var q=RacePoint041(b,lane)-raceRoot041.position;
                    var wall=stage.Box("Circuit barrier",(p+q)*.5f+Vector3.up*.62f,new Vector3(.38f,1.24f,Vector3.Distance(p,q)+.08f),i%4<2?rail:new Color(.7f,.12f,.12f),true,raceRoot041);
                    wall.transform.localRotation=Quaternion.LookRotation(q-p);
                }
                if(i%2==0){
                    var p=RacePoint041(a)-raceRoot041.position;var q=RacePoint041(b)-raceRoot041.position;
                    var stripe=stage.Box("Lane dash",(p+q)*.5f+Vector3.up*.022f,new Vector3(.14f,.025f,Vector3.Distance(p,q)*.75f),white,false,raceRoot041);stripe.transform.localRotation=Quaternion.LookRotation(q-p);
                }
            }
            stage.Part("Infield grass",PrimitiveType.Cylinder,new Vector3(0,.025f,0),new Vector3((raceRX041-8)*2,.025f,(raceRZ041-8)*2),grass,false,raceRoot041);
            for(int i=0;i<14;i++)for(int j=0;j<2;j++)stage.Box("Start grid checker",new Vector3((j-.5f)*.6f,.024f,raceRZ041-6.5f+i),new Vector3(.6f,.026f,1),(i+j)%2==0?white:Color.black,false,raceRoot041);
            for(int i=0;i<3;i++){
                stage.Box("Grandstand lower terrace",new Vector3(0,1+i*1.25f,-43-i*1.8f),new Vector3(48,2+i*2.5f,2.0f),rail,true,raceRoot041);
                stage.Box("Grandstand seats",new Vector3(0,2+i*2.50f,-43-i*1.8f),new Vector3(48,.18f,1.2f),new Color(.15f,.31f,.44f),false,raceRoot041);
            }
            stage.Sign("BABY DRIVER",new Vector3(0,6,-42),Vector3.zero,2.3f,new Color(.94f,.69f,.18f),raceRoot041);
            for(int i=0;i<3;i++){
                var r=stage.Group("Stock racer "+(i+2),Vector3.zero,raceRoot041);raceCars041[i]=r;
                var visual=stage.Group("Race car body",Vector3.zero,r);
                var source=Resources.Load<GameObject>("Vehicles/Coupe");bool built=source&&LegacyVehicleVisual.TryBuild(source,visual,0,stage,out _,out _,out _,out _);
                Color color=i==0?new Color(.08f,.29f,.74f):i==1?new Color(.93f,.71f,.05f):new Color(.15f,.62f,.29f);
                if(!built){
                    stage.Box("Stock chassis",new Vector3(0,.04f,0),new Vector3(1.9f,.58f,4.0f),color,false,visual);
                    stage.Part("Cabin",PrimitiveType.Sphere,new Vector3(0,.67f,-.30f),new Vector3(1.52f,.7f,2.1f),new Color(.065f,.13f,.18f),false,visual);
                    for(int k=0;k<4;k++)stage.Part("Racing tire",PrimitiveType.Cylinder,new Vector3(k<2?-.89f:.89f,-.24f,k%2==0?1.25f:-1.25f),new Vector3(.72f,.19f,.72f),Color.black,false,visual).transform.localRotation=Quaternion.Euler(0,0,90);
                }
                foreach(var c in r.GetComponentsInChildren<Collider>(true))c.enabled=false;
                stage.Box("Racer livery stripe",new Vector3(0,.57f,1.2f),new Vector3(.38f,.02f,1.25f),color,false,r);
                stage.Box("Rear aero wing",new Vector3(0,.68f,-1.92f),new Vector3(1.8f,.075f,.32f),color,false,r);
                var body=r.gameObject.AddComponent<BoxCollider>();body.size=new Vector3(1.85f,.86f,4.0f);body.center=Vector3.up*.18f;
                raceBodies041[i]=r.gameObject.AddComponent<Rigidbody>();raceBodies041[i].isKinematic=true;raceBodies041[i].interpolation=RigidbodyInterpolation.Interpolate;
            }
            raceRoot041.gameObject.SetActive(false);
        }
        void BeginRace041(){
            if(!raceRoot041)BuildRace041();raceRoot041.gameObject.SetActive(true);race041=true;raceDone041=false;
            people.Suspend();traffic.Suspend();heli.Root.gameObject.SetActive(false);car.Root.gameObject.SetActive(true);
            Stow();motor.enabled=false;player.gameObject.SetActive(false);mode=Mode.Car;ResetCarView0411();raceProgress041=racePrevious041=0;raceTime041=raceFinishWait041=0;raceFinishers041=0;
            car.Reset(RacePoint041(0,-2.2f),RaceHeading041(0,-2.2f));
            for(int i=0;i<3;i++){float a=i==0?-.02f:-.19f-(i-1)*.03f;float lane=i==1?-2.2f:i==2?3.7f:2.4f;raceRivalProgress041[i]=a;raceBodies041[i].gameObject.SetActive(true);raceBodies041[i].GetComponent<BoxCollider>().enabled=true;
                raceBodies041[i].position=RacePoint041(a,lane)+Vector3.up*.67f;raceBodies041[i].rotation=RaceHeading041(a,lane);}
            Physics.SyncTransforms();yaw=RaceHeading041(0).eulerAngles.y;raceStart041=Time.time+3;racePlace041=1;message="BABY DRIVER  /  3 LAP RACE";
        }
        void LeaveRace041(){if(!race041)return;race041=raceDone041=false;if(raceRoot041)raceRoot041.gameObject.SetActive(false);heli.Root.gameObject.SetActive(true);}
        void TickRaceRivals041(float dt){
            if(Time.time<raceStart041||raceDone041)return;
            float end=2*Mathf.PI*raceLaps041;
            for(int i=0;i<3;i++){
                bool finished=raceRivalProgress041[i]>=end;
                if(finished)continue;
                float a=raceRivalProgress041[i];float lane=i==1?-2.2f:i==2?3.7f:2.4f;
                float metersPerRadian=new Vector2(Mathf.Cos(a)*(raceRX041+lane),Mathf.Sin(a)*(raceRZ041+lane)).magnitude;
                float speed=raceRivalSpeed041[i]*(.9f+.10f*Mathf.Abs(Mathf.Cos(a)));
                float next=Mathf.Min(end,a+speed*dt/metersPerRadian);
                raceRivalProgress041[i]=next;
                raceBodies041[i].MovePosition(RacePoint041(next,lane)+Vector3.up*.67f);raceBodies041[i].MoveRotation(RaceHeading041(next,lane));
                if(next>=end){raceFinishers041++;raceBodies041[i].GetComponent<BoxCollider>().enabled=false;raceBodies041[i].gameObject.SetActive(false);}
            }
        }
        void TickRace041(float dt){
            focus=Focus;car.VisualTick(night,visuals.AllowAuxiliaryLights);audio.Tick(true,car.Speed,0,car.Throttle,dt);
            var look=input.Look;orbit=Mathf.Clamp(orbit+look.x*.15f,-50,50);if(Mathf.Abs(look.x)<.01f)orbit=Mathf.MoveTowards(orbit,0,dt*40);
            if(input.Pressed(3))CycleCarView0411();
            if(Time.time<raceStart041)return;
            raceTime041=Time.time-raceStart041;
            Vector3 p=car.Root.position-raceRoot041.position;
            float angle=Mathf.Atan2(p.x/raceRX041,p.z/raceRZ041);float step=Mathf.DeltaAngle(racePrevious041*Mathf.Rad2Deg,angle*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            // An ordered, signed angular progress counter cannot gain laps from spinning around a checkpoint.
            bool valid=Mathf.Abs(Mathf.Sqrt(p.x*p.x/(raceRX041*raceRX041)+p.z*p.z/(raceRZ041*raceRZ041))-1)<.27f&&Mathf.Abs(p.y)<4;
            if(valid&&Mathf.Abs(step)<.16f){raceProgress041=Mathf.Max(-.35f,raceProgress041+step);racePrevious041=angle;}
            if(!valid||Vector3.Dot(car.Root.up,Vector3.up)<.05f){
                raceFinishWait041+=dt;if(raceFinishWait041>1.3f){raceProgress041=Mathf.Max(0,raceProgress041-.2f);car.Reset(RacePoint041(raceProgress041,-2.2f),RaceHeading041(raceProgress041,-2.2f));racePrevious041=raceProgress041;raceFinishWait041=0;}
            }else raceFinishWait041=0;
            racePlace041=1;foreach(float a in raceRivalProgress041)if(a>raceProgress041)racePlace041++;
            if(raceProgress041>=Mathf.PI*2*raceLaps041){racePlace041=1+raceFinishers041;raceDone041=true;SyncPause(true);audio.Reward();}
        }
        void DrawRaceHUD041(Rect safe){
            var panel=new Rect(safe.center.x-207,12,414,71);front.Paint(panel,front.Ink,9);
            Center(new Rect(panel.x,panel.y+2,panel.width,27),"BABY DRIVER   /   "+racePlace041+" OF 4",18,front.Mint);
            Center(new Rect(panel.x,panel.y+31,panel.width,30),$"LAP {Mathf.Clamp(1+Mathf.FloorToInt(raceProgress041/(2*Mathf.PI)),1,raceLaps041)}/{raceLaps041}   •   {raceTime041:0.00}s   •   {car.Speed*2.237f:0} MPH",16,Color.white);
            Meter(new Rect(panel.x+10,panel.yMax-8,panel.width-20,4),raceProgress041/(2*Mathf.PI*raceLaps041),front.Gold);
            if(Time.time<raceStart041)Center(new Rect(safe.center.x-100,safe.center.y-60,200,120),Mathf.CeilToInt(raceStart041-Time.time).ToString(),84,front.Gold);
            if(front.Button(new Rect(12,12,95,36),"PAUSE")){frontOpen=true;SyncPause(true);}
            Center(new Rect(safe.xMax-211,15,192,26),CarViewLabel0411,12,front.Mint);
            if(front.Button(new Rect(12,53,95,36),"RETRY")){StartSession(9);SyncPause(false);}
        }
        void DrawRaceResults041(Rect safe){
            front.Paint(safe,new Color(.005f,.025f,.045f,.92f));float x=safe.center.x-215,y=safe.center.y-130;
            Center(new Rect(x,y,430,47),"BABY DRIVER",23,front.Mint);Center(new Rect(x,y+50,430,70),"FINISHED  #"+racePlace041,42,front.Gold);
            Center(new Rect(x,y+127,430,30),$"3 LAPS   •   {raceTime041:0.00} SECONDS",16,Color.white);
            if(front.Button(new Rect(x,y+190,207,48),"RETRY",true)){StartSession(9);SyncPause(false);}
            if(front.Button(new Rect(x+222,y+190,207,48),"FREE ROAM")){StartSession(1);SyncPause(false);}
        }
    }
}
