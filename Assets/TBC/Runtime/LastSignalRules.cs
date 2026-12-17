using System;

namespace TBC.Preview
{
    // Clock and ranking are independent of the renderer and of the free-roam save.
    public sealed class LastSignalRules
    {
        public const int Entrants=16;
        public const float InitialRadius=310;
        public float Elapsed{get;private set;}
        public int Alive{get;private set;}=Entrants;
        public int Kills{get;private set;}
        public int Place{get;private set;}
        public bool Finished=>Place>0;
        public int Phase=>Math.Min(4,(int)(Elapsed/60));
        public bool Closing=>Elapsed>=240||Elapsed%60>=26;
        public float Seconds=>Math.Max(0,Elapsed>=240?264-Elapsed:(Closing?60:26)-Elapsed%60);
        static float Size(int step)=>step==0?InitialRadius:step==1?225:step==2?144:step==3?71:step==4?20:0;
        public float Next=>Size(Phase+1);
        public float Radius{
            get{
                float t=Phase==4?(Elapsed-240)/24:(Elapsed%60-26)/34;
                return Size(Phase)+(Next-Size(Phase))*Math.Max(0,Math.Min(1,t));
            }
        }
        public void Tick(float dt){if(!Finished)Elapsed+=Math.Max(0,dt);}
        public float Exposure(float distance,float dt){
            if(Finished||distance<=Radius&&Radius>0)return 0;
            return Math.Max(0,dt)*(Elapsed>=264?65:5+Phase*4);
        }
        public void Eliminate(bool player,bool byPlayer){
            if(Finished)return;
            if(player)Place=Alive;
            else if(byPlayer)Kills++;
            Alive--;
            if(!player&&Alive==1)Place=1;
        }
    }
}
