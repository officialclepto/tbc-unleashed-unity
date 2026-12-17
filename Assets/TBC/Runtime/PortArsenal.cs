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
            public readonly float Range,FarDamage,HeadMultiplier,AimTime,AimFov,Recoil,MovePenalty,SprintDelay;
            public readonly Trigger FireMode;
            public Spec(string name,string mode,Trigger trigger,int cap,int reserve,int damage,float cycle,float reload,float spread,float range=72,float farDamage=.65f,float headMultiplier=1.5f,float aimTime=.15f,float aimFov=44,float recoil=.8f,float movePenalty=.75f,float sprintDelay=.14f){
                Name=name;Mode=mode;FireMode=trigger;Capacity=cap;Reserve=reserve;Damage=damage;Cycle=cycle;Reload=reload;Spread=spread;Range=range;FarDamage=farDamage;HeadMultiplier=headMultiplier;AimTime=aimTime;AimFov=aimFov;Recoil=recoil;MovePenalty=movePenalty;SprintDelay=sprintDelay;
            }
        }
        public static readonly Spec[] Catalog={
            new Spec("Fists","Melee",Trigger.None,0,0,0,0,0,0),
            new Spec("Ember","Single",Trigger.Single,12,36,28,.27f,1.04f,.85f,65,.55f,1.55f,.105f,46,1.48f,.75f,.12f),
            new Spec("Relay","Burst",Trigger.Burst,18,54,16,.086f,1.34f,1.2f,85,.68f,1.45f,.138f,43,.48f,.95f,.15f),
            new Spec("Breakwater","Auto",Trigger.Automatic,26,52,19,.101f,1.48f,1.05f,105,.68f,1.5f,.165f,39,.71f,.8f,.16f),
            new Spec("Atlas","Heavy",Trigger.Launcher,1,5,98,.55f,2.24f,.75f,72,.65f,1,.235f,49,3.9f,1.2f,.23f),
            new Spec("Harbor","Scatter",Trigger.Single,6,24,52,.66f,1.8f,2.2f,35,.24f,1.2f,.19f,48,2.2f,1.4f,.21f),
            new Spec("Sentinel","Marksman",Trigger.Single,8,32,44,.42f,1.7f,.75f,135,.75f,1.65f,.21f,35,1.75f,.85f,.18f),
            new Spec("Current","Auto",Trigger.Automatic,24,72,14,.085f,1.25f,1.45f,65,.46f,1.45f,.12f,46,.53f,1.05f,.12f)
        };
        readonly int[] rounds=new int[Catalog.Length],spare=new int[Catalog.Length];
        public int Slot{get;private set;}
        public int Loaded=>rounds[Slot];
        public int Reserve=>spare[Slot];
        public Spec Current=>Catalog[Slot];
        public bool Carbine{get;private set;}
        public int Count=>Carbine?Catalog.Length:3;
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
        public float FocusTime=>Current.AimTime;
        public float FocusFov=>Current.AimFov;
        public float Impulse=>Current.Recoil;
        public int DamageAt(float distance,bool head){
            float t=Math.Max(0,Math.Min(1,(distance-Current.Range*.25f)/(Current.Range*.75f)));
            return Math.Max(1,(int)Math.Round(Current.Damage*(1+(Current.FarDamage-1)*t)*(head?Current.HeadMultiplier:1)));
        }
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

