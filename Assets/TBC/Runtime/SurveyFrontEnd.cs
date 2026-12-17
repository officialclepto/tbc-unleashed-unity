using UnityEngine;
namespace TBC.Preview
{
    // Original, owner-provided branding installed separately by the editor pack importer.
    public sealed class SurveyFrontEnd : System.IDisposable
    {
        readonly Texture2D background=Resources.Load<Texture2D>("Branding/MenuBackground");
        readonly Texture2D logo=Resources.Load<Texture2D>("Branding/Logo");
        readonly Texture2D icon=Resources.Load<Texture2D>("Branding/AppIcon");
        readonly Texture2D button,hover;
        GUIStyle title,body,choice,muted;
        public bool Settings;
        static Texture2D Solid(Color c){var t=new Texture2D(1,1);t.SetPixel(0,0,c);t.Apply();return t;}
        public SurveyFrontEnd(){button=Solid(new Color(.065f,.11f,.15f,.95f));hover=Solid(new Color(.08f,.38f,.40f,.98f));}
        public static void Paint(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        void Init(){if(title!=null)return;
            title=new GUIStyle(GUI.skin.label){fontSize=34,fontStyle=FontStyle.Bold,wordWrap=true};
            title.normal.textColor=Color.white;
            body=new GUIStyle(GUI.skin.label){fontSize=16,fontStyle=FontStyle.Bold};body.normal.textColor=new Color(.86f,.95f,.95f);
            muted=new GUIStyle(GUI.skin.label){fontSize=12,wordWrap=true};muted.normal.textColor=new Color(.65f,.79f,.81f);
            choice=new GUIStyle(GUI.skin.button){fontSize=17,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(15,10,0,0),border=new RectOffset()};
            choice.normal.background=button;choice.hover.background=hover;choice.active.background=hover;
            choice.normal.textColor=choice.hover.textColor=choice.active.textColor=Color.white;
        }
        bool Button(Rect r,string label,bool primary=false){Paint(new Rect(r.x-3,r.y,3,r.height),primary?new Color(1,.63f,.24f):new Color(.20f,.87f,.79f));return GUI.Button(r,label,choice);}
        // Returns 0 downtown, 1 home, 2 South Park, 3 night, 4 resume; -1 no action.
        public int Draw(Rect r,bool pause,string quality,string climate,string clock,bool auto,bool touch,System.Action changeQuality,System.Action changeWeather,System.Action changeTime,System.Action changeAuto,System.Action changeTouch){
            Init();float left=r.x+32,w=Mathf.Min(r.width*.43f,420),top=r.y+26;
            Paint(r,new Color(.025f,.045f,.067f));
            if(background){GUI.color=Color.white;GUI.DrawTexture(r,background,ScaleMode.ScaleAndCrop);GUI.color=Color.white;}
            for(int i=0;i<20;i++){float t=i/19f;Paint(new Rect(r.x+r.width*.70f*t,r.y,r.width*.70f/19f+1,r.height),new Color(.015f,.027f,.045f,Mathf.Lerp(.96f,.04f,t)));}
            Paint(new Rect(r.x,r.yMax-38,r.width,38),new Color(.012f,.022f,.036f,.9f));
            if(logo){GUI.DrawTexture(new Rect(left,top,w,108),logo,ScaleMode.ScaleToFit);}
            else{GUI.Label(new Rect(left,top,w,78),"TWIN BRIDGE CITY",title);GUI.Label(new Rect(left,top+77,w,27),"UNLEASHED",body);}
            float y=top+115;
            GUI.Label(new Rect(left,y,w,24),pause?"PAUSED":"PORT HURON  /  MOBILE HORIZON",body);y+=30;
            float h=Mathf.Clamp((r.yMax-y-82)/6f,32,44);
            if(Settings){
                if(Button(new Rect(left,y,w,h),"GRAPHICS  /  "+quality.ToUpperInvariant()))changeQuality();y+=h+6;
                if(Button(new Rect(left,y,w,h),"WEATHER  /  "+climate))changeWeather();y+=h+6;
                if(Button(new Rect(left,y,w,h),"TIME  /  "+clock))changeTime();y+=h+6;
                if(Button(new Rect(left,y,w,h),auto?"AUTO WEATHER: ON":"AUTO WEATHER: OFF"))changeAuto();y+=h+6;
                if(Button(new Rect(left,y,w,h),touch?"TOUCH CONTROLS: ON":"TOUCH CONTROLS: OFF"))changeTouch();y+=h+6;
                if(Button(new Rect(left,y,w,h),"BACK"))Settings=false;
            }else{
                if(pause){if(Button(new Rect(left,y,w,h),"RESUME GAME",true))return 4;y+=h+6;}
                if(Button(new Rect(left,y,w,h),"FREE ROAM  /  DOWNTOWN",!pause))return 0;y+=h+6;
                if(Button(new Rect(left,y,w,h),"POPLAR SAFEHOUSE"))return 1;y+=h+6;
                if(Button(new Rect(left,y,w,h),"SOUTH PARK"))return 2;y+=h+6;
                if(Button(new Rect(left,y,w,h),"NIGHT SHIFT  /  DOWNTOWN"))return 3;y+=h+6;
                if(Button(new Rect(left,y,w,h),"SETTINGS"))Settings=true;
            }
            if(icon)GUI.DrawTexture(new Rect(r.xMax-78,r.yMax-82,58,58),icon,ScaleMode.ScaleToFit);
            GUI.Label(new Rect(left,r.yMax-32,w,24),"BUILD 024  •  NATIVE UNITY PREVIEW",muted);
            return -1;
        }
        public void Dispose(){Object.Destroy(button);Object.Destroy(hover);}
    }
}
