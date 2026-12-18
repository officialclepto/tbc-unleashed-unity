using UnityEngine;
using System.Collections.Generic;

namespace TBC.Preview
{
    // Named road anchors use the source network; individual building/site coordinates remain concept lots.
    public sealed class SurveyLocations
    {
        public sealed class Place {
            public string Name,Street;public Vector3 Road,Lot,Marker;public Quaternion Heading;public int Node;public bool HasLot;public GarageDoor043 Garage;public float ArenaWidth044;
        }
        public readonly Place[] Places;
        public Vector3[] Reservations{get{
            var list=new List<Vector3>();foreach(var p in Places){
                list.Add(p.Lot);
                if(p.ArenaWidth044<=0)continue;
                var heading=Quaternion.LookRotation((p.Lot-p.Road).normalized);
                for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
                    list.Add(p.Lot+heading*new Vector3(x*p.ArenaWidth044*.5f,0,z*p.ArenaWidth044*.40f));
            }
            return list.ToArray();
        }}
        public SurveyLocations(SurveyRoadNetwork net){
            var list=new List<Place>();
            void Add(string name,string street,Vector3 approx,float size,bool east=false,bool exactAnchor=false,bool west=false){
                var road=net.NamedPoint(street,approx,out var rotation);if(exactAnchor&&net.Clearance(approx)<0)road=approx;var best=road;float score=float.MaxValue;
                // On the compact Poplar block, test an oriented property footprint rather than an oversized circle.
                if(exactAnchor){
                    var axis=rotation*Vector3.right;
                    foreach(float side in new[]{1f,-1f})for(float offset=16;offset<=25;offset+=1){
                        var away=axis*side;var q=road+away*offset;var heading=Quaternion.LookRotation(away);
                        bool safe=net.Clearance(q)>9;
                        for(float x=-8;x<=7;x+=3)for(float z=-11;z<=10;z+=3){
                            var corner=q+heading*new Vector3(x,0,z);
                            if(net.InWater(corner)||!net.InBounds(corner)||net.Clearance(corner)<1f)safe=false;
                        }
                        if(safe&&offset<score){score=offset;best=q;}
                    }
                }
                if(score==float.MaxValue)for(int radius=10;radius<=75;radius+=3)for(int a=0;a<24;a++){
                    float angle=a*Mathf.PI/12;
                    var p=road+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*radius;
                    if(net.InWater(p)||!net.InBounds(p)||net.Clearance(p)<size||east&&p.x<road.x+2||west&&p.x>road.x-2)continue;
                    bool clear=true;foreach(var other in list)if(Vector3.Distance(p,other.Lot)<26){clear=false;break;}
                    if(clear&&radius<score){score=radius;best=p;}
                }
                // Never place a structure on a roadway if there is no suitable lot.
                bool hasLot=score<float.MaxValue;
                var toward=(road-best).normalized;
                var marker=hasLot?best+toward*(exactAnchor?11f:east?size-3:Mathf.Min(6,size*.55f)):road;
                list.Add(new Place{Name=name,Street=street,Road=road,Lot=hasLot?best:road,Marker=marker,Heading=rotation,Node=net.NearestNode(road),HasLot=hasLot});
            }
            Add("Huron Avenue / Sperry's","Huron Ave",new Vector3(0,0,40),12);
            Add("McMorran Arena","Huron Ave",new Vector3(0,0,-45),13);
            // Intersections of Poplar with Lyon and Mansfield in the owner's source graph.
            Vector3? a=null,b=null,scott=null;
            for(int i=0;i<net.Nodes.Length;i++){
                bool poplar=false,lyon=false,mansfield=false,scottAve=false;
                foreach(int e in net.Links[i]){
                    string n=net.Edges[e].name;poplar|=n=="Poplar St";lyon|=n=="Lyon St";mansfield|=n=="Mansfield St";scottAve|=n=="Scott Ave";
                }
                if(poplar&&lyon)a=net.Nodes[i].Position;if(poplar&&mansfield)b=net.Nodes[i].Position;if(poplar&&scottAve)scott=net.Nodes[i].Position;
            }
            // Scott Ave crosses the middle; choose the north half of the requested block to keep the lot on Poplar.
            Vector3 anchor=b.HasValue&&scott.HasValue?(b.Value+scott.Value)*.5f:a.HasValue&&b.HasValue?(a.Value+b.Value)*.5f:new Vector3(-285.4f,0,617.9f);
            Add("Poplar safehouse","Poplar St",anchor,19,false,true);
            Add("Edison waterfront","Thomas Edison Pkwy",new Vector3(-72,0,681),10);
            Add("Pine Grove Park","Pine Grove Park Dr",new Vector3(-79,0,201),19);
            Add("Military river crossing","Military St",new Vector3(3,0,-305),10);
            Add("24th Street district","24th St",new Vector3(-900,0,-793),12);
            Add("North shore lighthouse","Gratiot Ave",new Vector3(-86,0,759),11);
            Add("North airfield","Poplar St",new Vector3(-350,0,1190),15);
            Add("DoubleTree riverfront","Thomas Edison Pkwy",new Vector3(-93,0,638),19,true);
            Add("Thomas Edison Depot","Thomas Edison Pkwy",new Vector3(-41,0,719),14,true);
            Add("Blue Water Bridge walk","Thomas Edison Pkwy",new Vector3(-20,0,781),12,true);
            // Existing source covers the requested south-end streets; reserve connected, fictionalized sites.
            Add("South Park / Lincoln Park","Electric Ave",new Vector3(-420,0,-1370),16);
            Add("Delhut housing courtyard","Grant Pl",new Vector3(-710,0,-1560),17);
            Add("River Medical Center","Pine Grove Ave",new Vector3(-103.7f,0,188.3f),19,false,false,true);
            Add("County detention / booking","24th St",new Vector3(-900,0,-1150),19);
            Add("River District Market","Military St",new Vector3(-230,0,-1500),13);
            Add("Volt Sporting Goods","Huron Ave",new Vector3(0,0,-155),13);
            Add("Port Huron Police Station","10th St",new Vector3(-300,0,-500),13);
            Add("Northlight camp","Northlight Pkwy",new Vector3(-380,0,2440),17);
            Add("Frontier service yard","Frontier Hwy",new Vector3(-2500,0,40),17);
            Add("South Basin terminal","South Basin Dr",new Vector3(-860,0,-2500),17);
            Add("Blue Water Bridge ramp","10th Ave",new Vector3(-326,0,742),10);
            Add("Quay Street Diner","Quay St",new Vector3(-26,0,-180),13);
            Add("Harbor Corner Shop","Huron Ave",new Vector3(-18,0,110),13);
            Add("River National Bank","Military St",new Vector3(10,0,-275),12);
            Add("Twin Bridge Fuel — north","Pine Grove Ave",new Vector3(-135,0,470),13);
            Add("Twin Bridge Fuel — west","24th St",new Vector3(-900,0,-680),13);
            Add("Twin Bridge Fuel — south","Electric Ave",new Vector3(-480,0,-1420),13);
            Add("Delhut east apartments","Grant Pl",new Vector3(-620,0,-1500),14);
            Add("Delhut west apartments","Lincoln Ave",new Vector3(-810,0,-1490),14);
            ExpandArena044(net,list);
            Places=list.ToArray();
        }
        // Only enlarge the approved textured arena. Keep the old lot and marker when no safe larger lot fits.
        static void ExpandArena044(SurveyRoadNetwork net,List<Place> list){
            var prefab=Resources.Load<GameObject>(LandmarkDetail044.Slot("McMorran"));
            if(!LandmarkDetail044.Valid(prefab,"McMorran"))return;
            var b=prefab.transform.Find("Near").GetComponent<MeshFilter>().sharedMesh.bounds;
            var arena=list[1];var original=arena.Lot;
            foreach(float width in new[]{32f,30f,28f,26f,24f,22f,20f}){
                float halfX=width*.5f+1.2f,halfZ=width*b.size.z/b.size.x*.5f+1.2f;
                float best=float.MaxValue;Vector3 lot=original,marker=arena.Marker;
                bool Dry(Vector3 q)=>net.InBounds(q)&&!net.InWater(q)&&net.Clearance(q)>=.8f;
                for(float distance=16;distance<=75;distance+=2)for(int a=0;a<24;a++){
                    float angle=a*Mathf.PI/12;
                    var away=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                    var q=arena.Road+away*distance;
                    float score=Vector3.Distance(q,original);
                    if(score>=best||!Dry(q)||net.Clearance(q)<9f)continue;
                    bool clear=true;float extent=Mathf.Sqrt(halfX*halfX+halfZ*halfZ);
                    foreach(var other in list)if(other!=arena&&Vector3.Distance(q,other.Lot)<extent+14f){clear=false;break;}
                    if(!clear)continue;
                    var rotation=Quaternion.LookRotation(away);
                    // Dense oriented footprint samples, including a border and the entrance.
                    int nx=Mathf.CeilToInt(halfX*2/2.5f),nz=Mathf.CeilToInt(halfZ*2/2.5f);
                    for(int x=0;x<=nx&&clear;x++)for(int z=0;z<=nz;z++){
                        var point=q+rotation*new Vector3(Mathf.Lerp(-halfX,halfX,(float)x/nx),0,Mathf.Lerp(-halfZ,halfZ,(float)z/nz));
                        if(!Dry(point)){clear=false;break;}
                    }
                    var entry=q-away*(halfZ+1.5f);
                    if(!clear||!Dry(entry))continue;
                    best=score;lot=q;marker=entry;
                }
                if(best<float.MaxValue){
                    arena.Lot=lot;arena.Marker=marker;arena.HasLot=true;arena.ArenaWidth044=width;
                    Debug.Log("044 McMorran approved arena: "+width+"m game width, lot "+lot);
                    return;
                }
            }
            Debug.LogWarning("044 McMorran: no larger road-clear lot found; retaining original placement.");
        }
        public void Build(PreviewStage s,DowntownArt art,SurveyRoadNetwork net){
            var slate=new Color(.18f,.22f,.25f);var concrete=new Color(.57f,.59f,.57f);var cyan=new Color(.20f,.76f,.82f);
            for(int i=0;i<Places.Length;i++){
                var p=Places[i];var r=s.Group("Landmark "+p.Name,p.Lot);
                var direction=p.Road-p.Lot;direction.y=0;r.rotation=direction.sqrMagnitude>.1f?Quaternion.LookRotation(-direction.normalized):p.Heading;
                bool valid=p.HasLot&&net.Clearance(p.Lot)>9f&&!net.InWater(p.Lot);
                if(valid){
                    if(i==LandmarkArt040.Bank){if(!LandmarkDetail044.TryPlace("Bank",r,new Vector3(16.8f,10.3f,10.5f),net))LandmarkArt040.BankFacade(s,art,r);p.Marker=p.Lot+r.rotation*Vector3.back*7;}
                    else if(LandmarkArt040.Gas(i)){LandmarkArt040.GasStation(s,art,r);p.Marker=p.Lot+r.rotation*Vector3.back*7;}
                    else if(LandmarkArt040.Housing(i)){LandmarkArt040.Townhomes(s,art,r);p.Marker=p.Lot+r.rotation*Vector3.back*7.5f;}
                    else if(i>=19&&i<=21){
                        SurveyDistrictArt.Perimeter(s,art,r,i);
                        p.Marker=p.Lot+r.rotation*Vector3.back*8.5f;
                    }
                    else if(i==22){p.Marker=p.Road;}
                    else if(i>=12){SurveyDistrictArt.Build(s,art,r,i);p.Marker=p.Lot+r.rotation*Vector3.back*(i==12?10.7f:i==13?7.5f:7.6f);}
                    else{
                    // Site access pad is visual only, avoids road collision issues.
                    if(i!=2&&i!=4&&p.ArenaWidth044<=0)art.Surface("Landmark paved site",new Vector3(0,.019f,0),new Vector3(17,.035f,17),concrete,"pavers",false,r,new Vector2(8,8));
                    string slot=new[]{"Sperry","McMorran","PoplarHouse","EdisonStatue","PineGrove","RiverCrossing","WestDistrict","Lighthouse","Airfield","DoubleTree","EdisonDepot","BridgeWalk"}[i];
                    var original=Resources.Load<GameObject>("Landmarks/"+slot);
                    if(i==4){RiverfrontField.Build(s,art,r);p.Marker=p.Lot+r.rotation*Vector3.back*12.6f;}
                    else if(i==3){SurveyWaterfront.Edison(s,art,r);}
                    else if(i==0&&LandmarkDetail044.TryPlace("Sperry",r,new Vector3(16,10,13),net)){p.Marker=p.Lot+r.rotation*Vector3.back*9.2f;}
                    else if(i==1&&LandmarkDetail044.TryPlace("McMorran",r,p.ArenaWidth044>0?new Vector3(p.ArenaWidth044,p.ArenaWidth044,p.ArenaWidth044):new Vector3(19,11,13),net)){if(p.ArenaWidth044<=0)p.Marker=p.Lot+r.rotation*Vector3.back*11.3f;}
                    else if(original&&i!=2){
                        var model=Object.Instantiate(original,r,false);foreach(var col in model.GetComponentsInChildren<Collider>(true))col.enabled=false;
                        // Conservative collision for owner-provided visual assets, pending measured colliders.
                        if(i!=3&&i!=4&&i!=8){var col=r.gameObject.AddComponent<BoxCollider>();col.center=Vector3.up*1.4f;col.size=new Vector3(9,2.8f,7);}
                    }else if(i==0){LandmarkArt040.Sperry(s,art,r);p.Marker=p.Lot+r.rotation*Vector3.back*9.2f;}
                    else if(i==1){LandmarkArt040.Arena(s,art,r);p.Marker=p.Lot+r.rotation*Vector3.back*11.3f;}
                    else if(i==2){
                        p.Garage=SurveyPoplarHouse.Build(s,art,r,original,p.Road);p.Marker=r.TransformPoint(new Vector3(3.2f,0,-7.15f));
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
                }
                var marker=s.Group("Interaction marker "+p.Name,p.Marker+Vector3.up*.05f);
                s.Part("Marker disc",PrimitiveType.Cylinder,Vector3.zero,new Vector3(1.9f,.025f,1.9f),cyan,false,marker);
                if(valid&&i!=0&&i!=1){var sign=s.Sign(p.Name.ToUpperInvariant(),p.Marker+Vector3.up*2.4f,new Vector3(0,r.eulerAngles.y,0),1,Color.white);sign.transform.localScale=Vector3.one*2.5f;}
            }
        }
    }
}
