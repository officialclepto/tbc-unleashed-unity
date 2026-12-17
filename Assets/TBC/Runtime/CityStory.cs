using UnityEngine;

namespace TBC.Preview
{
    // Adapt the owner's web game's first three story chapters and two downtown side jobs
    // into the current Unity prototype's coordinates. Progress is local, narrative-only missions.
    public sealed class CityStory
    {
        public sealed class Job {
            public readonly string Title,Intro,End;public readonly int Reward;public readonly Vector3[] Points;public readonly string[] Tasks;
            public Job(string title,string intro,string end,int reward,Vector3[] points,string[] tasks){Title=title;Intro=intro;End=end;Reward=reward;Points=points;Tasks=tasks;}
        }
        static Vector3 At(float x,float z)=>new Vector3(x,0,z);
        public readonly Job[] Jobs={
            new Job("Dead air","Mara heard your brother's unreleased song. Find the cinema's reel.","Northline's test pressing points to a second recording.",350,new[]{At(-15,-9),At(65,-42),At(101,35)},new[]{"Meet Mara outside Sperry's","Collect the test pressing at Harbor Supply","Deliver the reel to the riverwalk"}),
            new Job("The missing verse","Dre kept the missing verse in an archive. Find the tape and bring it home.","The recovered verse ends with a mysterious voice.",550,new[]{At(89,35),At(-79,112),At(-87,-3)},new[]{"Talk to Dre at Marine Works","Recover the backup near River Medical","Play the recovered tape at Poplar"}),
            new Job("Own the night","Take the master back to the waterfront. The city is listening.","The broadcast is live. Chapter one complete.",950,new[]{At(-87,-3),At(0,86),At(83,127),At(-15,8)},new[]{"Collect the master at home","Check the park broadcast relay","Activate the lighthouse relay","Finish the show at McMorran"}),
            new Job("Sold out","A film reel is waiting at McMorran. Get it to the cinema.", "The hometown film is ready for the screen.",540,new[]{At(-15,8),At(-15,-9)},new[]{"Collect the reel at McMorran","Deliver the reel to Sperry's"}),
            new Job("After the encore","Record the park crowd and bring the mix back to the arena.","The night's closing show has its recording.",825,new[]{At(-15,-9),At(0,86),At(-15,8)},new[]{"Meet the film crew","Record the park crowd","Bring the master to McMorran"})
        };
        const string SaveKey="TBC.UnityPreview.StoryChapters009";
        readonly Transform beacon;readonly CityProgress progress;
        int current=-1,step,completed;
        public bool Active=>current>=0;
        public int Completed=>completed;
        public bool Unlocked(int index)=>index<3?index<=completed:true;
        public string Objective=>Active?Jobs[current].Title+" • "+Jobs[current].Tasks[step]:"";
        public Vector3 Goal=>Active?Jobs[current].Points[step]:Vector3.zero;
        public CityStory(PreviewStage s,CityProgress progress){
            this.progress=progress;completed=Mathf.Clamp(PlayerPrefs.GetInt(SaveKey,0),0,3);
            beacon=s.Group("Story mission beacon",Vector3.zero);
            Color gold=new Color(.93f,.44f,.13f);
            s.Part("Story ring",PrimitiveType.Cylinder,Vector3.up*.09f,new Vector3(2.5f,.025f,2.5f),gold,false,beacon);
            s.Part("Story light",PrimitiveType.Cylinder,Vector3.up*1.65f,new Vector3(.12f,1.65f,.12f),gold,false,beacon);
            beacon.gameObject.SetActive(false);
        }
        public string Start(int index){
            if(!Unlocked(index))return "Finish the preceding chapter first.";
            current=index;step=0;beacon.position=Goal;beacon.gameObject.SetActive(true);
            return Jobs[index].Intro;
        }
        public bool Use(Vector3 position,bool driving,out string result){
            result="";if(!Active)return false;
            position.y=0;
            if(Vector3.Distance(position,Goal)>3.8f){result="Follow the orange story marker.";return false;}
            if(driving){result="Park and walk to the story marker.";return true;}
            var job=Jobs[current];step++;
            if(step<job.Points.Length){beacon.position=Goal;result=job.Tasks[step];return true;}
            progress.Earn(job.Reward,true);
            if(current<3&&current==completed){completed++;PlayerPrefs.SetInt(SaveKey,completed);PlayerPrefs.Save();}
            result=job.End+" +$"+job.Reward;Cancel();return true;
        }
        public void Cancel(){current=-1;step=0;beacon.gameObject.SetActive(false);}
    }
}
