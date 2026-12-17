using UnityEngine;
using System.Collections.Generic;

namespace TBC.Preview
{
    // Named road anchors use the source network; individual building/site coordinates remain concept lots.
    public sealed class SurveyLocations
    {
        public sealed class Place {
            public string Name,Street;public Vector3 Road,Lot,Marker;public Quaternion Heading;public int Node;public bool HasLot;
        }
        public readonly Place[] Places;
        public Vector3[] Reservations{get{var list=new Vector3[Places.Length];for(int i=0;i<list.Length;i++)list[i]=Places[i].Lot;return list;}}
        public SurveyLocations(SurveyRoadNetwork net){
            var list=new List<Place>();
            void Add(string name,string street,Vector3 approx,float size,bool east=false){
                var road=net.NamedPoint(street,approx,out var rotation);var best=road;float score=float.MaxValue;
                for(int radius=10;radius<=75;radius+=3)for(int a=0;a<24;a++){
                    float angle=a*Mathf.PI/12;
                    var p=road+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*radius;
                    if(net.InWater(p)||!net.InBounds(p)||net.Clearance(p)<size||east&&p.x<road.x+2)continue;
                    bool clear=true;foreach(var other in list)if(Vector3.Distance(p,other.Lot)<26){clear=false;break;}
                    if(clear&&radius<score){score=radius;best=p;}
                }
                // Never place a structure on a roadway if there is no suitable lot.
                bool hasLot=score<float.MaxValue;
                var toward=(road-best).normalized;
                var marker=hasLot?best+toward*(east?size-3:Mathf.Min(6,size*.55f)):road;
                list.Add(new Place{Name=name,Street=street,Road=road,Lot=hasLot?best:road,Marker=marker,Heading=rotation,Node=net.NearestNode(road),HasLot=hasLot});
            }
            Add("Huron Avenue / Sperry's","Huron Ave",new Vector3(0,0,40),12);
            Add("McMorran Arena","Huron Ave",new Vector3(0,0,-45),13);
            Add("Poplar safehouse","Poplar St",new Vector3(-277,0,412),15);
            Add("Edison waterfront","Thomas Edison Pkwy",new Vector3(-72,0,681),10);
            Add("Pine Grove Park","Pine Grove Park Dr",new Vector3(-79,0,201),12);
            Add("Military river crossing","Military St",new Vector3(3,0,-305),10);
            Add("24th Street district","24th St",new Vector3(-900,0,-793),12);
            Add("North shore lighthouse","Gratiot Ave",new Vector3(-86,0,759),11);
            Add("North airfield","Poplar St",new Vector3(-350,0,1190),15);
            Add("DoubleTree riverfront","Thomas Edison Pkwy",new Vector3(-93,0,638),19,true);
            Add("Thomas Edison Depot","Thomas Edison Pkwy",new Vector3(-41,0,719),14,true);
            Add("Blue Water Bridge walk","Thomas Edison Pkwy",new Vector3(-20,0,781),12,true);
            Places=list.ToArray();
        }
        public void Build(PreviewStage s,DowntownArt art,SurveyRoadNetwork net){
            var slate=new Color(.18f,.22f,.25f);var concrete=new Color(.57f,.59f,.57f);var cyan=new Color(.20f,.76f,.82f);
            for(int i=0;i<Places.Length;i++){
                var p=Places[i];var r=s.Group("Landmark "+p.Name,p.Lot);
                var direction=p.Road-p.Lot;direction.y=0;r.rotation=direction.sqrMagnitude>.1f?Quaternion.LookRotation(-direction.normalized):p.Heading;
                bool valid=p.HasLot&&net.Clearance(p.Lot)>9f&&!net.InWater(p.Lot);
                if(valid){
                    // Site access pad is visual only, avoids road collision issues.
                    art.Surface("Landmark paved site",new Vector3(0,.019f,0),new Vector3(17,.035f,17),concrete,"pavers",false,r,new Vector2(8,8));
                    string slot=new[]{"Sperry","McMorran","PoplarHouse","EdisonStatue","PineGrove","RiverCrossing","WestDistrict","Lighthouse","Airfield","DoubleTree","EdisonDepot","BridgeWalk"}[i];
                    var original=Resources.Load<GameObject>("Landmarks/"+slot);
                    if(original&&i!=2){
                        var model=Object.Instantiate(original,r,false);foreach(var col in model.GetComponentsInChildren<Collider>(true))col.enabled=false;
                        // Conservative collision for owner-provided visual assets, pending measured colliders.
                        if(i!=3&&i!=4&&i!=8){var col=r.gameObject.AddComponent<BoxCollider>();col.center=Vector3.up*1.4f;col.size=new Vector3(9,2.8f,7);}
                    }else if(i==0)art.Sperry(p.Lot);
                    else if(i==1)art.McMorran(p.Lot);
                    else if(i==2){
                        // Keep the working garage and spawn markers separate from the owner home facade.
                        SurveyWaterfront.Home(s,art,r,original);
                        // The open garage intentionally remains a playable separate structure.
                        s.Box("Garage back",new Vector3(0,1.6f,3.9f),new Vector3(9,3.2f,.25f),concrete,true,r);
                        foreach(float x in new[]{-4.4f,4.4f})s.Box("Garage side",new Vector3(x,1.6f,0),new Vector3(.25f,3.2f,8),concrete,true,r);
                        s.Box("Garage roof",new Vector3(0,3.35f,0),new Vector3(9.3f,.25f,8.3f),slate,true,r);
                        s.Box("Workbench",new Vector3(3,.65f,2.7f),new Vector3(2,.95f,.8f),slate,true,r);
                        s.Box("Rest locker",new Vector3(-3,1,2.8f),new Vector3(1,2,.75f),slate,true,r);
                        s.Box("Bench cushion",new Vector3(-2.9f,.52f,-1.3f),new Vector3(1.5f,.3f,2.0f),new Color(.45f,.49f,.51f),true,r);
                        s.Box("Bench base",new Vector3(-2.9f,.23f,-1.3f),new Vector3(1.55f,.46f,2.05f),slate,true,r);
                        Vector3 start=p.Lot+(p.Road-p.Lot).normalized*5;
                        var driveway=art.Surface("Poplar access driveway",(start+p.Road)*.5f+Vector3.up*.027f,new Vector3(3.8f,.035f,Vector3.Distance(start,p.Road)),concrete,"pavers",false,null,new Vector2(2,Mathf.Max(1,Vector3.Distance(start,p.Road)/2)));
                        if(Vector3.Distance(start,p.Road)>.1f)driveway.transform.rotation=Quaternion.LookRotation(p.Road-start);
                    }else if(i==9){SurveyWaterfront.Hotel(s,art,r);}
                    else if(i==10){SurveyWaterfront.Depot(s,art,r);}
                    else if(i==11){SurveyWaterfront.Lookout(s,art,r);}
                    else if(i==7){
                        s.Part("Lighthouse tower",PrimitiveType.Cylinder,new Vector3(0,7,0),new Vector3(3.5f,7,3.5f),new Color(.89f,.86f,.78f),true,r);
                        s.Part("Gallery",PrimitiveType.Cylinder,new Vector3(0,14,0),new Vector3(4.2f,.3f,4.2f),slate,false,r);
                        s.Box("Lantern",new Vector3(0,15.1f,0),new Vector3(2.7f,1.8f,2.7f),cyan,false,r);
                        s.Part("Roof",PrimitiveType.Sphere,new Vector3(0,16.3f,0),new Vector3(3.9f,1.3f,3.9f),slate,false,r);
                    }else if(i==6)art.Storefront("RIVER MEDICAL",p.Lot,12,6,8,new Color(.76f,.75f,.70f),0,0);
                    else if(i==8){
                        art.Surface("Airfield helipad",new Vector3(0,.044f,0),new Vector3(14,.08f,14),slate,"asphalt",false,r,new Vector2(7,7));
                        foreach(float x in new[]{-1.2f,1.2f})s.Box("Helipad H",new Vector3(x,.095f,0),new Vector3(.4f,.01f,3.5f),Color.white,false,r);
                        s.Box("Helipad H bar",new Vector3(0,.095f,0),new Vector3(2.8f,.01f,.4f),Color.white,false,r);
                    }else{
                        for(int j=0;j<3;j++){Vector3 pos=new Vector3(-5+j*5,0,3.5f);art.Details(p.Lot+r.rotation*pos,r.eulerAngles.y);}
                    }
                }
                var marker=s.Group("Interaction marker "+p.Name,p.Marker+Vector3.up*.05f);
                s.Part("Marker disc",PrimitiveType.Cylinder,Vector3.zero,new Vector3(1.9f,.025f,1.9f),cyan,false,marker);
                if(valid&&i!=0&&i!=1){var sign=s.Sign(p.Name.ToUpperInvariant(),p.Marker+Vector3.up*2.4f,new Vector3(0,r.eulerAngles.y,0),1,Color.white);sign.transform.localScale=Vector3.one*2.5f;}
            }
        }
    }
}
