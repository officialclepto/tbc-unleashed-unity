using System;

namespace TBC.Preview
{
    // Pure game state shared by the touch, mouse and keyboard triggers.
    public sealed class PortArsenal
    {
        public enum Trigger { None, Single, Burst, Automatic }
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
            new Spec("Breakwater","Auto",Trigger.Automatic,26,52,19,.115f,1.55f,.93f)
        };
        readonly int[] rounds=new int[4],spare=new int[4];
        public int Slot{get;private set;}
        public int Loaded=>rounds[Slot];
        public int Reserve=>spare[Slot];
        public Spec Current=>Catalog[Slot];
        public bool Carbine{get;private set;}
        public int Count=>Carbine?4:3;
        public bool Reloading=>reload>0;
        public float ReloadProgress=>Reloading?Math.Max(0,1-reload/Current.Reload):0;
        public float Bloom{get;private set;}
        int burst;
        float wait,reload;
        public PortArsenal(bool unlocked){
            Carbine=unlocked;
            for(int i=1;i<Catalog.Length;i++){rounds[i]=Catalog[i].Capacity;spare[i]=Catalog[i].Reserve;}
        }
        public void Restock(){
            for(int i=1;i<Catalog.Length;i++)spare[i]=Catalog[i].Capacity*5;
        }
        public void Unlock(){Carbine=true;Select(3);}
        public void Cancel(){burst=0;reload=0;Bloom=0;}
        public bool Select(int index){
            if(index<0||index>=Count)return false;
            if(Slot!=index){Cancel();Slot=index;wait=.20f;}
            return true;
        }
        public bool Reload(){
            if(Reloading||Slot==0||Reserve<=0||Loaded>=Current.Capacity)return false;
            burst=0;reload=Current.Reload;return true;
        }
        public void Advance(float dt){
            dt=Math.Max(0,dt);
            wait=Math.Max(0,wait-dt);Bloom=Math.Max(0,Bloom-1.9f*dt);
            if(!Reloading)return;
            reload=Math.Max(0,reload-dt);
            if(!Reloading){
                int take=Math.Min(Reserve,Current.Capacity-Loaded);
                rounds[Slot]+=take;spare[Slot]-=take;
            }
        }
        public bool TryShot(bool pressed,bool held){
            if(Slot==0||Reloading||wait>.00001f)return false;
            if(!pressed&&burst==0&&!(held&&Current.FireMode==Trigger.Automatic))return false;
            if(Loaded==0){burst=0;Reload();return false;}
            if(Current.FireMode==Trigger.Burst&&burst==0)burst=3;
            rounds[Slot]--;wait=Current.Cycle;
            if(burst>0){burst--;if(burst==0||Loaded==0){burst=0;wait=.34f;}}
            Bloom=Math.Min(1,Bloom+.32f);return true;
        }
    }
}
