using System;
using UnityEngine;
namespace TBC.Preview
{
    // Original generated preview audio, no licensed sound pack or external dependencies.
    public sealed class CityAudio : IDisposable
    {
        readonly AudioSource engine,fx,rotor,weather,gunFx;
        readonly System.Random shotPitch=new System.Random(1985);
        readonly AudioClip motor,step,impact,chime,strike,contact,rotorClip,shot,relay,autoShot,heavy,boom,rainClip,release,seat,action;
        float footTime,previousReload;
        public CityAudio(Transform root,Transform car){
            engine=car.gameObject.AddComponent<AudioSource>();engine.playOnAwake=false;engine.loop=true;engine.spatialBlend=.65f;engine.minDistance=2;engine.maxDistance=20;engine.volume=0;
            fx=root.gameObject.AddComponent<AudioSource>();fx.playOnAwake=false;fx.spatialBlend=0;fx.volume=.6f;
            gunFx=root.gameObject.AddComponent<AudioSource>();gunFx.playOnAwake=false;gunFx.spatialBlend=0;gunFx.volume=.67f;
            motor=Make("Preview engine",1f,(t,i)=>.32f*Mathf.Sin(2*Mathf.PI*42*t)+.18f*Mathf.Sin(2*Mathf.PI*84*t)+.07f*Mathf.Sin(2*Mathf.PI*126*t));
            step=Noise("Footstep",.12f,138,.34f);impact=Noise("Vehicle impact",.19f,251,.65f);
            chime=Make("Reward",.28f,(t,i)=>.28f*(1-t/.28f)*Mathf.Sin(2*Mathf.PI*(t<.12f?620:830)*t));
            strike=Noise("Strike swing",.13f,197,.28f);contact=Noise("Training contact",.15f,274,.72f);
            rotor=root.gameObject.AddComponent<AudioSource>();rotor.playOnAwake=false;rotor.loop=true;rotor.spatialBlend=0;rotor.volume=0;
            rotorClip=Make("Helicopter rotor",1f,(t,i)=>.24f*Mathf.Sin(2*Mathf.PI*28*t)*(.5f+.5f*Mathf.Sin(2*Mathf.PI*13*t))+.07f*Mathf.Sin(2*Mathf.PI*56*t));
            rotor.clip=rotorClip;rotor.Play();
            shot=Report("Ember",811,127,.24f);
            relay=Report("Relay",579,179,.16f);
            autoShot=Report("Breakwater",718,91,.31f);
            heavy=Report("Atlas",260,69,.41f);boom=Noise("Impact pulse",.65f,711,1.44f);
            release=Mechanism(421,760,.12f);seat=Mechanism(632,390,.16f);action=Mechanism(84,1140,.09f);
            weather=root.gameObject.AddComponent<AudioSource>();weather.playOnAwake=false;weather.loop=true;weather.spatialBlend=0;weather.volume=0;
            var rng=new System.Random(819);float smooth=0;
            rainClip=Make("Rain ambience",2.5f,(t,i)=>{smooth=smooth*.65f+((float)rng.NextDouble()*2-1)*.35f;return smooth*.28f;});
            weather.clip=rainClip;weather.Play();
            engine.clip=motor;engine.Play();
        }
        static AudioClip Make(string name,float duration,Func<float,int,float> sample){
            const int rate=22050;int count=Mathf.RoundToInt(duration*rate);var data=new float[count];
            for(int i=0;i<count;i++)data[i]=sample((float)i/rate,i);
            var clip=AudioClip.Create(name,count,1,rate,false);clip.SetData(data,0);return clip;
        }
        static AudioClip Report(string name,int seed,float note,float length){
            var random=new System.Random(seed);float low=0;
            return Make(name,length,(t,i)=>{
                float n=(float)random.NextDouble()*2-1;
                low=Mathf.Lerp(low,n,.22f);
                float punch=Mathf.Sin(2*Mathf.PI*note*(t+.006f*(1-Mathf.Exp(-t*150))))*.46f;
                return Mathf.Clamp((n*.48f+punch)*Mathf.Exp(-t*44)+low*Mathf.Exp(-t*3/length),-1,1);
            });
        }
        static AudioClip Mechanism(int seed,float pitch,float duration){
            var rng=new System.Random(seed);
            return Make("Handling",duration,(t,i)=>{
                float click=(float)rng.NextDouble()-.5f;
                float tap=Mathf.Sin(t*pitch*2*Mathf.PI)*.32f+Mathf.Sin(t*pitch*3.05f*Mathf.PI)*.23f;
                return (tap+click)*Mathf.Exp(-t*65)+(t>.042f?click*.56f*Mathf.Exp(-90*(t-.042f)):0);
            });
        }
        public void ReloadProgress(float phase){
            if(previousReload<.105f&&phase>=.105f)fx.PlayOneShot(release,.40f);
            if(previousReload<.61f&&phase>=.61f)fx.PlayOneShot(seat,.57f);
            if(previousReload<.85f&&phase>=.85f)fx.PlayOneShot(action,.44f);
            previousReload=phase;
        }
        static AudioClip Noise(string name,float duration,int seed,float volume){
            var random=new System.Random(seed);float low=0;
            return Make(name,duration,(t,i)=>{low=low*.77f+((float)random.NextDouble()*2-1)*.23f;return low*volume*Mathf.Pow(Mathf.Clamp01(1-t/duration),2);});
        }
        public void Tick(bool driving,float speed,float walk,float throttle,float dt){
            float target=driving?.18f+Mathf.Abs(throttle)*.08f:0;
            engine.volume=Mathf.MoveTowards(engine.volume,target,dt*1.1f);
            float gear=speed<8?0:speed<15?1:speed<22?2:3;
            float rpm=Mathf.Clamp01(speed/(10+gear*7));
            engine.pitch=Mathf.MoveTowards(engine.pitch,.72f+rpm*1.54f+Mathf.Abs(throttle)*.17f,dt*3.4f);
            if(!driving&&walk>.12f){footTime+=dt;if(footTime>=Mathf.Lerp(.62f,.29f,walk)){footTime=0;fx.PlayOneShot(step,.35f);}}
            else footTime=0;
        }
        public void Flight(bool active,float dt){rotor.volume=Mathf.MoveTowards(rotor.volume,active?.22f:0,dt*.6f);}
        public void Weather(float rain,float dt){weather.volume=Mathf.MoveTowards(weather.volume,rain*.35f,dt*.24f);}
        public void ResumeEngine(){if(!engine.isPlaying)engine.Play();}
        public void DistantShot(float range){fx.PlayOneShot(relay,Mathf.Lerp(.22f,.025f,range/52));}
        public void Shot(int slot=1){gunFx.pitch=.94f+(float)shotPitch.NextDouble()*.12f;gunFx.PlayOneShot(slot==2||slot==7?relay:slot==3||slot==6?autoShot:slot==4||slot==5?heavy:shot,.70f);}
        public void Detonate(){fx.PlayOneShot(boom,.87f);fx.PlayOneShot(heavy,.64f);}
        public void Strike()=>fx.PlayOneShot(strike,.5f);
        public void Contact()=>fx.PlayOneShot(contact,.65f);
        public void Crash()=>fx.PlayOneShot(impact,.7f);
        public void Reward()=>fx.PlayOneShot(chime,.45f);
        public void Dispose(){foreach(var source in new[]{engine,fx,rotor,weather,gunFx})if(source){source.Stop();UnityEngine.Object.Destroy(source);}
            foreach(var clip in new[]{motor,step,impact,chime,strike,contact,rotorClip,shot,relay,autoShot,heavy,boom,rainClip,release,seat,action})if(clip)UnityEngine.Object.Destroy(clip);}
    }
}

