using System;

namespace TBC.Preview
{
    // Pure game state shared by the touch, mouse and keyboard triggers.
    public sealed class PortArsenal
    {
        public enum Trigger { None, Single, Burst, Automatic, Launcher }
        public readonly struct Spec
        {
            public readonly string Name,Mode;
            public readonly int Capacity,Reserve,Damage;
            public readonly float Cycle,Reload,Spread;
            public readonly Trigger FireMode;
            public Spec(string name,string mode,Trigger trigger,int cap,int reserve,int damage,float cycle,float reload,float spread){
                Name=name;Mode=mode;FireMode=trigger;Capacity=cap;Reserve=reserve;Damage=damage;Cycle=cycle;Reload=reload;Spread=spread;
            }
        }
        public static readonly Spec[] Catalog={
            new Spec("Fists","Melee",Trigger.None,0,0,0,0,0,0),
            new Spec("Ember","Single",Trigger.Single,12,36,28,.27f,1.04f,.50f),
            new Spec("Relay","Burst",Trigger.Burst,18,54,16,.086f,1.34f,.83f),
            new Spec("Breakwater","Auto",Trigger.Automatic,26,52,19,.101f,1.48f,.88f),
            new Spec("Atlas","Heavy",Trigger.Launcher,1,5,98,.55f,2.24f,.75f)
        };
        readonly int[] rounds=new int[5],spare=new int[5];
        public int Slot{get;private set;}
        public int Loaded=>rounds[Slot];
        public int Reserve=>spare[Slot];
        public Spec Current=>Catalog[Slot];
        public bool Carbine{get;private set;}
        public int Count=>Carbine?5:3;
        public bool Reloading=>reload>0;
        public float ReloadProgress=>Reloading?Math.Max(0,1-reload/Current.Reload):0;
        public float Bloom{get;private set;}
        int burst;
        float wait,reload,overrun;
        bool continuous;
        public PortArsenal(bool unlocked){
            Carbine=unlocked;
            for(int i=1;i<Catalog.Length;i++){rounds[i]=Catalog[i].Capacity;spare[i]=Catalog[i].Reserve;}
        }
        public float FocusTime=>Slot==1?.105f:Slot==2?.138f:Slot==3?.165f:.235f;
        public float FocusFov=>Slot==3?29:Slot==4?49:Slot==2?43:46;
        public float Impulse=>Slot==4?3.9f:Slot==3?.71f:Slot==1?1.48f:.48f;
        public void Scavenge(){
            if(Slot>0)spare[Slot]=Math.Min(Catalog[Slot].Capacity*5,spare[Slot]+Catalog[Slot].Capacity);
        }
        public void Restock(){
            for(int i=1;i<Catalog.Length;i++)spare[i]=Catalog[i].Capacity*5;
        }
        public void Unlock(){Carbine=true;Select(3);}
        public void Cancel(){burst=0;reload=0;Bloom=overrun=0;continuous=false;}
        public bool Select(int index){
            if(index<0||index>=Count)return false;
            if(Slot!=index){Cancel();Slot=index;wait=.20f;}
            return true;
        }
        public bool Reload(){
            if(Reloading||Slot==0||Reserve<=0||Loaded>=Current.Capacity)return false;
            burst=0;overrun=0;continuous=false;reload=Current.Reload;return true;
        }
        public void Advance(float dt){
            dt=Math.Max(0,dt);
            // Carry only the part of the last trigger interval that fell between frames.
            // Never bank idle time or emit multiple shots to catch up after a stall.
            overrun=continuous&&wait>0?Math.Min(.05f,Math.Max(0,dt-wait)):0;
            wait=Math.Max(0,wait-dt);Bloom=Math.Max(0,Bloom-1.9f*dt);
            if(!Reloading)return;
            reload=Math.Max(0,reload-dt);
            if(!Reloading){
                int take=Math.Min(Reserve,Current.Capacity-Loaded);
                rounds[Slot]+=take;spare[Slot]-=take;
            }
        }
        public bool TryShot(bool pressed,bool held){
            bool automatic=Current.FireMode==Trigger.Automatic;
            if(automatic&&!held){continuous=false;overrun=0;}
            if(Slot==0||Reloading||wait>.00001f)return false;
            if(!pressed&&burst==0&&!(held&&Current.FireMode==Trigger.Automatic))return false;
            if(Loaded==0){burst=0;Reload();return false;}
            if(Current.FireMode==Trigger.Burst&&burst==0)burst=3;
            rounds[Slot]--;
            wait=Current.Cycle-(continuous?Math.Min(overrun,Current.Cycle*.5f):0);
            continuous=automatic&&held||burst>1;overrun=0;
            if(burst>0){burst--;if(burst==0||Loaded==0){burst=0;wait=.34f;}}
            Bloom=Math.Min(1,Bloom+(Slot==3?.30f:.23f));
            if(Loaded==0&&Reserve>0)Reload();
            return true;
        }
    }
}
