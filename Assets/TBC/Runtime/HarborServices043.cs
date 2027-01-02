using UnityEngine;
namespace TBC.Preview {
    public sealed partial class SurveyCityPreview {
        const int TowFine043=175;
        const string HomeBank043="TBC.043.HomeBank";
        Vector3 safe043,wardrobe043;
        float refuel043,empty043,hide043;int gas043=-1,quote043;
        bool impounded043;
        Transform serviceHose043;
        bool Refueling043=>refuel043>0;
        bool Near043(int n,float range)=>locations.Places[n].HasLot&&Vector3.Distance(Flat(Focus),locations.Places[n].Marker)<range;
        bool NearHomeExit043=>Vector3.Distance(player.position,door040)<1.8f;
        bool NearInteriorExit043{
            get{
                if(inside<0||inside==2)return false;
                var p=locations.Places[inside];var axis=(p.Road-p.Lot).normalized;
                return Vector3.Distance(Flat(player.position),p.Lot+axis*4.8f)<2.4f;
            }
        }
        int GasNear043(){
            for(int i=LandmarkArt040.GasNorth;i<=LandmarkArt040.GasSouth;i++)
                if(locations.Places[i].HasLot&&Vector3.Distance(Flat(car.Root.position),Pump043(i))<3.5f)return i;
            return -1;
        }
        void UpdateContext043(){
            input.NearDoor=input.NearVehicle=false;input.Context043=null;input.Service043=null;
            if(Competitive||gym041||race041||Paused||people.Restrained)return;
            if(mode==Mode.Car){if(GasNear043()>=0&&car.Speed<1.4f)input.Service043=Refueling043?"CANCEL":"REFUEL";return;}
            if(mode!=Mode.Foot)return;
            if(inside==2){if(NearHomeExit043){input.NearDoor=true;input.Context043="EXIT HOME";}return;}
            if(inside>=0){if(NearInteriorExit043){input.NearDoor=true;input.Context043="EXIT";}return;}
            float d=Vector3.Distance(player.position,car.Root.position),h=Vector3.Distance(player.position,heli.Root.position);
            if(h<4.8f&&h<d){input.NearVehicle=true;input.Context043="ENTER HELI";return;}
            if(d<3.6f){input.NearVehicle=true;input.Context043=impounded043?"RELEASE $175":"ENTER VEHICLE";return;}
            if(Near043(2,2.6f)){input.NearDoor=true;input.Context043="ENTER HOME";return;}
            if(people.Wanted==0&&Near043(1,3.2f)&&!people.SparringActive){input.NearDoor=true;input.Context043="SPAR";return;}
            for(int i=0;i<locations.Places.Length;i++)if(SurveyDistrictArt.Enterable(i)&&Near043(i,3.2f)){input.NearDoor=true;input.Context043="ENTER";return;}
        }
        Vector3 Pump043(int id){
            var p=locations.Places[id];var away=Flat(p.Lot-p.Road).normalized;
            var rotation=away.sqrMagnitude>.001f?Quaternion.LookRotation(away):p.Heading;
            var a=p.Lot+rotation*new Vector3(-3.2f,0,-2.7f);
            var b=p.Lot+rotation*new Vector3(3.2f,0,-2.7f);
            return Vector3.Distance(a,Flat(car.Root.position))<Vector3.Distance(b,Flat(car.Root.position))?a:b;
        }
        bool TryRefuel043(){
            if(Refueling043){CancelFuel043();message="Refueling cancelled; no charge.";return true;}
            int n=GasNear043();if(n<0||car.Speed>=1.4f)return false;
            quote043=Mathf.CeilToInt((100-car.Fuel)*2.25f);
            if(quote043<=0){message="Tank already full.";return true;}
            if(progress.Credits<quote043){message="Refueling costs $"+quote043+".";return true;}
            gas043=n;refuel043=4;empty043=0;
            if(!serviceHose043){serviceHose043=stage.Box("Refuel hose",Vector3.zero,new Vector3(.06f,.06f,1),new Color(.08f,.09f,.1f),false).transform;}
            serviceHose043.gameObject.SetActive(true);message="Refueling — keep the car stopped.";return true;
        }
        void CancelFuel043(){refuel043=0;gas043=-1;if(serviceHose043)serviceHose043.gameObject.SetActive(false);}
        void ClearService043(){CancelFuel043();empty043=hide043=0;impounded043=false;}
        bool ReleaseImpound043(){
            if(!impounded043)return true;
            if(!progress.Spend(TowFine043)){message="Impound release costs $"+TowFine043+".";return false;}
            impounded043=false;car.SetFuel(20);audio.Reward();return true;
        }
        void TickService043(float dt){
            if(Competitive||race041||Racing)return;
            var g=locations.Places[2].Garage;
            if(g&&g.Tick(car.Root.position,car.Speed,mode==Mode.Car)&&car.Condition.Health<100){car.Repair();audio.Reward();message="Poplar garage: vehicle repaired.";}
            if(inside==2&&people.Wanted>0){
                hide043+=dt;
                if(hide043>=18){people.Clear();message="Police lost your trail. Home is safe.";}
            }else hide043=0;
            if(Refueling043){
                if(mode!=Mode.Car||GasNear043()!=gas043||car.Speed>1.8f){CancelFuel043();message="Refueling cancelled; no charge.";return;}
                refuel043-=dt;
                var start=Pump043(gas043)+Vector3.up*1.05f;var end=car.Root.position-car.Root.right*.85f-car.Root.forward*1.2f;
                end=Vector3.Lerp(start,end,Mathf.Clamp01((4-refuel043)/.8f));
                var diff=end-start;if(serviceHose043&&diff.sqrMagnitude>.001f){serviceHose043.position=(start+end)*.5f;serviceHose043.rotation=Quaternion.LookRotation(diff);serviceHose043.localScale=new Vector3(.055f,.055f,diff.magnitude);}
                if(refuel043<=0){if(progress.Spend(quote043)){car.Refuel();audio.Reward();message="Tank filled for $"+quote043+".";}else message="Not enough cash.";CancelFuel043();}
                return;
            }
            if(impounded043||car.Fuel>.01f||car.Speed>1.0f){empty043=0;return;}
            // A dry car left at a station can still be filled before towing.
            if(GasNear043()>=0){empty043=0;return;}
            empty043+=dt;
            if(empty043<14)return;
            if(mode==Mode.Car){var p=SafeRoadside(car.Root.position,car.Root.rotation,3);ExitAt(p+Vector3.up*.16f,car.Root.eulerAngles.y);}
            var station=locations.Places[SurveyDistrictArt.Station];
            car.Reset(SafeRoadside(station.Road,station.Heading,3),station.Heading);car.SetFuel(0);
            empty043=0;impounded043=true;message="Car towed to police station. $175 release fee includes emergency fuel.";
        }
        void DrawService043(Rect safe){
            if(Refueling043||empty043>0||inside==2&&people.Wanted>0){
                float t=Refueling043?1-refuel043/4:empty043>0?empty043/14:hide043/18;
                string label=Refueling043?"REFUELING  $"+quote043:empty043>0?"EMPTY TANK — TOW IMMINENT":"KEEP LOW — POLICE SEARCHING";
                var r=new Rect(safe.center.x-150,safe.y+66,300,44);
                front.Paint(r,front.Ink,5);front.Text(new Rect(r.x+8,r.y,r.width-16,25),label,13,front.Gold,TextAnchor.MiddleCenter);
                front.Paint(new Rect(r.x+12,r.y+29,(r.width-24)*Mathf.Clamp01(t),5),front.Mint,3);
            }
            if(mode==Mode.Foot&&inside==2&&Vector3.Distance(player.position,safe043)<1.9f){
                var r=new Rect(safe.center.x-142,safe.center.y-45,284,96);front.Paint(r,front.Ink,7);
                int bank=PlayerPrefs.GetInt(HomeBank043,0);
                front.Text(new Rect(r.x+10,r.y+4,r.width-20,30),"HOME SAFE  $"+bank,16,front.Gold,TextAnchor.MiddleCenter);
                if(front.Button(new Rect(r.x+8,r.y+42,130,42),"DEPOSIT $100")&&bank<=999899&&progress.Spend(100)){PlayerPrefs.SetInt(HomeBank043,bank+100);PlayerPrefs.Save();}
                if(front.Button(new Rect(r.x+146,r.y+42,130,42),"WITHDRAW $100")&&bank>=100&&progress.Credits<=999899){PlayerPrefs.SetInt(HomeBank043,bank-100);progress.Earn(100);PlayerPrefs.Save();}
                }
        }
    }
}
