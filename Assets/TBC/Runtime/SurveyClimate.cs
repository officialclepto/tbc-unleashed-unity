using UnityEngine;

namespace TBC.Preview
{
    // Fictional compressed local day, not live meteorology. Four presets blend without hard jumps.
    public sealed class SurveyClimate
    {
        readonly CityVisuals visuals;readonly CityWeather precipitation;readonly DowntownArt art;readonly SurveyWaterfront waterfront;
        public float Hour{get;private set;}=8.2f;
        public float Cloud{get;private set;}=.08f;
        public float Wetness{get;private set;}
        public float Snow{get;private set;}
        public bool Night=>Hour<6.05f||Hour>19.0f;
        public bool Slippery=>Wetness>.18f||Snow>.18f;
        public int WeatherIndex{get;private set;}
        static readonly string[] Labels={"SUNNY","CLOUDY","RAIN","SNOW"};
        static readonly float[] CloudTargets={.08f,.78f,1f,.83f};
        static readonly float[] Times={6.45f,12f,17.8f,.5f};
        public string Label=>Labels[WeatherIndex];
        public string Clock=>$"{(int)Hour:00}:{(int)((Hour-(int)Hour)*60):00}";
        float nextVisual,weatherAge,weatherInterval;int timePreset=-1;bool automatic=true;
        public bool Automatic=>automatic;
        public SurveyClimate(CityVisuals visuals,CityWeather precipitation,DowntownArt art,SurveyWaterfront waterfront){
            this.visuals=visuals;this.precipitation=precipitation;this.art=art;this.waterfront=waterfront;Randomize();Cloud=CloudTargets[WeatherIndex];Wetness=WeatherIndex==2?.55f:0;Snow=WeatherIndex==3?.45f:0;Apply();
        }
        public void NextTime(){
            // Select next named cinematic time; cycle through four times regardless of automatic clock.
            timePreset=(timePreset+1)%4;Hour=Times[timePreset];Apply();
        }
        public void StartRain(){
            weatherAge=0;WeatherIndex=2;Cloud=.67f;Wetness=.87f;Snow=0;SetHour(19.12f);
        }
        public void SetHour(float value){Hour=Mathf.Repeat(value,24);Apply();}
        public void NextWeather(){automatic=false;WeatherIndex=(WeatherIndex+1)%4;weatherAge=0;}
        public void Randomize(){if(!automatic)return;WeatherIndex=Random.Range(0,Labels.Length);weatherInterval=Random.Range(95f,240f);weatherAge=0;}
        public void ToggleAuto(){automatic=!automatic;weatherAge=0;if(automatic)Randomize();}
        public void Tick(float dt){
            Hour=Mathf.Repeat(Hour+dt/60f,24f);
            if(automatic){weatherAge+=dt;if(weatherAge>weatherInterval){int old=WeatherIndex;Randomize();if(WeatherIndex==old)WeatherIndex=(old+Random.Range(1,4))%4;}}
            float cloudTarget=CloudTargets[WeatherIndex];
            Cloud=Mathf.MoveTowards(Cloud,cloudTarget,dt*.12f);
            Wetness=Mathf.MoveTowards(Wetness,WeatherIndex==2?1f:Snow>.10f?.24f:0,dt*(WeatherIndex==2?.11f:.009f));
            Snow=Mathf.MoveTowards(Snow,WeatherIndex==3?1f:0,dt*(WeatherIndex==3?.085f:WeatherIndex==2?.018f:.0035f));
            // For a transition to clear/cloudy, the old precipitation tapers off.
            int precipitationMode=WeatherIndex==3?2:WeatherIndex==2?1:0;
            precipitation.SetMode(precipitationMode,precipitationMode==1?Wetness:precipitationMode==2?Snow:0);
            if(Time.time>=nextVisual){nextVisual=Time.time+.16f;Apply();}
            waterfront.Tick(Time.time,visuals.SkyColor,visuals.HorizonColor,Cloud,visuals.SunStrength);
        }
        void Apply(){
            visuals.SetAtmosphere(Hour,Cloud,Wetness,Snow);
            art.SetClimate(Wetness,Snow);
            Shader.SetGlobalFloat("_TBCWet",Wetness);Shader.SetGlobalFloat("_TBCSnow",Snow);Shader.SetGlobalColor("_TBCSky",visuals.SkyColor);Shader.SetGlobalColor("_TBCHorizon",visuals.HorizonColor);
        }
    }
}
