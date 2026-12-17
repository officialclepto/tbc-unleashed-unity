using System.Collections.Generic;
using UnityEngine;
namespace TBC.Preview
{
    // Actual sliced artwork, with dynamic data and touch hitboxes drawn separately.
    internal static class OverdriveArt041
    {
        static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        public static Texture2D Get(string key){
            if(!textures.TryGetValue(key,out var t)){t=Resources.Load<Texture2D>("Overdrive041/"+key);textures[key]=t;}return t;
        }
        public static bool Draw(Rect r,string key,ScaleMode mode=ScaleMode.ScaleToFit){
            var t=Get(key);if(!t)return false;GUI.DrawTexture(r,t,mode);return true;
        }
        public static bool Icon(Rect r,string key)=>Draw(r,"UI/"+key);
    }
}
