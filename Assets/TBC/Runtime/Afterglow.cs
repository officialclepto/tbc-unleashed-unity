using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TBC.Preview
{
    public sealed partial class SurveyCityPreview
    {
        const string BestKey="TBC.Afterglow.River01";
        readonly List<Vector3> gates=new List<Vector3>();
        Transform gate;
        Material gateLight;
        int gateIndex=-1;
        float startAt,runPenalty,best;
        bool Racing=>gateIndex>=0;
        bool OnGrid=>Racing&&Time.time<startAt;
        float Elapsed=>Mathf.Max(0,Time.time-startAt)+runPenalty;
        void StartSession(int pick){
            if(signalActive)LeaveSignal();
            if(rangeActive)LeaveRange();outcomeUntil=0;
            ResetToHome();
            started=true;pitch=12;first=false;orbit=0;
            hitUntil=damageFlash=impactShake=evadeReady=evadeUntil=0;combo=-1;streetRefresh=-1;
            if(pick==8){BeginSignal();return;}
            if(pick==9){
                var start=new Vector3(-297,.84f,735.15f);traffic.ClearGrid(start);
                world.Tick(start,night,visuals.AllowAuxiliaryLights);Physics.SyncTransforms();
                motor.enabled=false;player.gameObject.SetActive(false);mode=Mode.Car;car.Reset(start,Quaternion.Euler(0,90,0));
                yaw=90;pitch=9;climate.SetHour(17.34f);message="Blue Water crossing   /   Take the arch out and the truss back.";return;
            }
            if(pick==5&&BeginRun())return;
            int selected=pick==1?2:pick==2?SurveyDistrictArt.SouthPark:pick==6?4:0;
            if(pick==7){BeginRange();return;}
            if(selected!=0)QuickTravel(selected);
            var place=locations.Places[selected];
            if(selected==2&&place.HasLot){
                var toward=(place.Road-place.Lot).normalized;
                if(toward.sqrMagnitude>.001f)car.Reset(place.Lot+Quaternion.LookRotation(-toward)*SurveyPoplarHouse.DrivewayPark,Quaternion.LookRotation(toward));
            }else car.Reset(place.Road+place.Heading*Vector3.right*1.55f,place.Heading);
            if(pick==3)climate.SetHour(20.8f);
            if(pick==6){
                Equip(0);Physics.SyncTransforms();
                message=people.StartSparring(player)?"Watch for GUARD. Block just before impact, then counter.":"Move into an open spot in the park and press USE.";
            }else message=selected==0?"Huron Avenue   /   Tap the map for jobs or approach your car.":place.Name;
        }
        bool BeginRun(){
            // Snap to the northern end of the Parkway rather than a nearby cross street.
            int from=roads.NearestNode(new Vector3(7,0,-161));
            int to=roads.NearestNode(new Vector3(-17,0,786));
            var path=roads.Route(from,to);
            if(path.Length<3)return false;
            gates.Clear();float segment=0;
            for(int i=1;i<path.Length;i++){
                Vector3 a=roads.Nodes[path[i-1]].Position,b=roads.Nodes[path[i]].Position;
                float d=Vector3.Distance(a,b);
                bool last=i==path.Length-1;
                bool bend=!last&&Vector3.Angle(b-a,roads.Nodes[path[i+1]].Position-b)>31;
                if(d>120){gates.Add((a+b)*.5f);segment=d*.5f;}else segment+=d;
                if(last||segment>=74||(bend&&segment>25)){gates.Add(b);segment=0;}
            }
            if(gates.Count<2)return false;
            var firstNode=roads.Nodes[from].Position;var heading=Quaternion.LookRotation(roads.Nodes[path[1]].Position-firstNode);
            var grid=firstNode+heading*new Vector3(1.35f,0,5);
            climate.StartRain();night=climate.Night;
            world.Tick(grid,night,visuals.AllowAuxiliaryLights);traffic.ClearGrid(grid);Physics.SyncTransforms();
            Stow();motor.enabled=false;player.gameObject.SetActive(false);mode=Mode.Car;
            car.Reset(grid,heading);lastCrash=-10;car.Root.SetPositionAndRotation(grid+Vector3.up*.75f,heading);
            Physics.SyncTransforms();yaw=heading.eulerAngles.y;pitch=10;
            cam.transform.SetPositionAndRotation(grid+heading*new Vector3(0,2.65f,-6.5f),Quaternion.Euler(pitch,yaw,0));
            lookVelocity=Vector3.zero;route=path;destination=-1;gateIndex=0;
            if(!gate)CreateGate();
            best=PlayerPrefs.GetFloat(BestKey,0);runPenalty=0;startAt=Time.time+3;NextGate();
            message="Afterglow   /   Follow the teal gates. Impacts cost 2 seconds.";return true;
        }
        void CreateGate(){
            gate=stage.Group("Afterglow • reusable timing gate",Vector3.zero);
            gateLight=new Material(stage.Paint(new Color(.04f,.82f,.76f)));
            gateLight.EnableKeyword("_EMISSION");
            void Stripe(Vector3 p,Vector3 size,float angle=0){
                var stripe=stage.Box("Timing light",p,size,Color.white,false,gate);
                stripe.transform.localRotation=Quaternion.Euler(0,0,angle);
                var r=stripe.GetComponent<Renderer>();r.sharedMaterial=gateLight;r.shadowCastingMode=ShadowCastingMode.Off;
            }
            foreach(int side in new[]{-1,1}){
                Stripe(new Vector3(3.45f*side,1.65f,0),new Vector3(.105f,3.25f,.105f));
                for(int i=0;i<3;i++)Stripe(new Vector3(3.22f*side,1+i*.58f,0),new Vector3(.73f,.16f,.14f),side*42);
                Stripe(new Vector3(.27f*side,3.95f,0),new Vector3(.79f,.17f,.17f),side*36);
            }
            for(int i=0;i<11;i++)Stripe(new Vector3((i-5)*.62f,.091f,0),new Vector3(.43f,.018f,.26f));
        }
        void NextGate(){
            waypoint=gates[gateIndex];hasWaypoint=true;
            var axis=waypoint-(gateIndex>0?gates[gateIndex-1]:Flat(car.Root.position));
            gate.SetPositionAndRotation(waypoint,Quaternion.LookRotation(axis));gate.gameObject.SetActive(true);
            if(gateLight.HasProperty("_EmissionColor"))gateLight.SetColor("_EmissionColor",gateIndex==gates.Count-1?new Color(3,1,.1f):new Color(.07f,2.5f,2));
        }
        void TickRun(){
            if(mode!=Mode.Car){StopRun();return;}
            if(OnGrid)return;
            if(Vector3.Distance(Flat(focus),waypoint)>5.4f)return;
            audio.Reward();
            if(++gateIndex<gates.Count){NextGate();return;}
            float finish=Elapsed;bool record=best<=0||finish<best;
            int prize=record?250:75;
            if(record){best=finish;PlayerPrefs.SetFloat(BestKey,best);PlayerPrefs.Save();}
            progress.Earn(prize,false);StopRun();
            message=$"{(record?"New best":"Afterglow")}   {finish:0.00}s   /   Best {best:0.00}s    +${prize}";
        }
        void StopRun(){gateIndex=-1;if(gate)gate.gameObject.SetActive(false);ClearWaypoint();}
        void DisposeRun(){if(gateLight)Destroy(gateLight);}
    }
}
