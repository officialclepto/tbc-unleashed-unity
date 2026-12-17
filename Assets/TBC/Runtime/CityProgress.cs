using UnityEngine;
namespace TBC.Preview
{
    // Local preview-only economy. No network, cloud or real currency.
    public sealed class CityProgress
    {
        const string Key="TBC.Unleashed.UnityPreview.Build004.Credits";
        const string JobKey="TBC.Unleashed.UnityPreview.Build004.Jobs";
        public int Credits{get;private set;}
        public int CompletedJobs{get;private set;}
        public CityProgress(){Credits=Mathf.Clamp(PlayerPrefs.GetInt(Key,0),0,999999);CompletedJobs=Mathf.Max(0,PlayerPrefs.GetInt(JobKey,0));}
        public void Earn(int amount,bool job=false){Credits=Mathf.Clamp(Credits+Mathf.Max(amount,0),0,999999);if(job)CompletedJobs++;Save();}
        public bool Spend(int amount){if(amount<0||Credits<amount)return false;Credits-=amount;Save();return true;}
        void Save(){PlayerPrefs.SetInt(Key,Credits);PlayerPrefs.SetInt(JobKey,CompletedJobs);PlayerPrefs.Save();}
    }
}
