using UnityEngine;
namespace TBC.Preview
{
    // Single active mission, explicitly interacted with. No reward for merely crossing a marker.
    public sealed class HarborJobs
    {
        public enum Phase{Available,Deliver,Return}
        public Phase State{get;private set;}
        public Vector3 Goal=>State==Phase.Available?HarborDistrict.Depot:State==Phase.Deliver?HarborDistrict.Drop:HarborDistrict.Return;
        public string Objective=>State==Phase.Available?"Visit Harbor Delivery • press Q / USE":State==Phase.Deliver?"Deliver cargo at the riverwalk • park and walk to marker":"Return paperwork to Marine Works • press Q / USE";
        public bool Carrying=>State!=Phase.Available;
        readonly Transform beacon;
        readonly CityProgress progress;
        float started;
        public HarborJobs(PreviewStage stage,CityProgress progress){
            this.progress=progress;beacon=stage.Group("Harbor job beacon",Goal);
            Color c=new Color(.16f,.92f,.66f);
            stage.Part("Job ring",PrimitiveType.Cylinder,Vector3.up*.095f,new Vector3(3.2f,.025f,3.2f),c,false,beacon);
            stage.Part("Job beacon",PrimitiveType.Cylinder,Vector3.up*1.8f,new Vector3(.14f,1.8f,.14f),c,false,beacon);
            stage.Part("Job diamond",PrimitiveType.Sphere,Vector3.up*3.8f,Vector3.one*.65f,c,false,beacon);
        }
        public bool Near(Vector3 p){p.y=0;return Vector3.Distance(p,Goal)<3.2f;}
        public bool Use(Vector3 p,bool driving,out string message){
            if(!Near(p)){message="Move to the green job marker.";return false;}
            if(driving){message="Park and exit the car to use this marker.";return false;}
            if(State==Phase.Available){State=Phase.Deliver;started=Time.time;message="Cargo collected. Head to the riverwalk.";}
            else if(State==Phase.Deliver){State=Phase.Return;message="Cargo delivered. Return the paperwork to the next green marker.";}
            else{int reward=Time.time-started<=100?350:250;progress.Earn(reward,true);State=Phase.Available;message="Delivery complete! +$"+reward;}
            beacon.position=Goal;return true;
        }
        public void Cancel(){State=Phase.Available;beacon.position=Goal;}
    }
}
