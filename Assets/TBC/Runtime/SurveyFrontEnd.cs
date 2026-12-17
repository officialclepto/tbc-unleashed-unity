using UnityEngine;
namespace TBC.Preview
{
    // Shared, safe-area canvas for the title, driving instruments and loadout.
    public sealed class SurveyFrontEnd : System.IDisposable
    {
        readonly Texture2D background=Resources.Load<Texture2D>("Branding/MenuBackground");
        readonly Texture2D logo=Resources.Load<Texture2D>("Branding/Logo");
        readonly Texture2D icon=Resources.Load<Texture2D>("Branding/AppIcon");
        public readonly Color Ink=new Color(.023f,.043f,.068f,.93f),Mint=new Color(.31f,.94f,.84f),
            Gold=new Color(1f,.68f,.23f),Fog=new Color(.71f,.80f,.85f),Slate=new Color(.085f,.14f,.185f,.94f);
        readonly Texture2D button,hover;
        GUIStyle type;
        public bool Settings;
        static Texture2D Solid(Color c){var t=new Texture2D(1,1);t.SetPixel(0,0,c);t.Apply();return t;}
        readonly string artStatus;
        public SurveyFrontEnd(int packCount=0){
            button=Solid(Slate);hover=Solid(new Color(.10f,.32f,.37f));
            artStatus=packCount==0?"FALLBACK ART":"ART  "+packCount.ToString();
        }
        public GUIStyle ButtonStyle(){
            var s=new GUIStyle(GUI.skin.button){fontStyle=FontStyle.Bold,fontSize=12,border=new RectOffset(),padding=new RectOffset(4,4,1,1)};
            s.normal.background=button;s.hover.background=s.active.background=hover;
            s.normal.textColor=s.hover.textColor=s.active.textColor=Color.white;
            return s;
        }
        public void Paint(Rect r,Color c,float radius=0){
            if(r.width<=0||r.height<=0)return;
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
        }
        public void Text(Rect r,string label,int size,Color tint,TextAnchor align=TextAnchor.MiddleLeft,bool bold=true,bool wrap=false){
            if(type==null)type=new GUIStyle(GUI.skin.label){padding=new RectOffset(),clipping=TextClipping.Clip};
            type.fontSize=size;type.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            type.alignment=align;type.normal.textColor=tint;type.wordWrap=wrap;GUI.Label(r,label,type);
        }
        public bool Hit(Rect r)=>GUI.Button(r,GUIContent.none,GUIStyle.none);
        public bool Button(Rect r,string label,bool primary=false){
            bool hit=Hit(r);bool hot=r.Contains(Event.current.mousePosition);
            Paint(r,primary?(hot?new Color(1,.78f,.42f):Gold):hot?new Color(.12f,.29f,.33f):Slate,7);
            Text(r,label,Mathf.Clamp(Mathf.RoundToInt(r.height*.35f),11,17),primary?Ink:Color.white,TextAnchor.MiddleCenter);
            return hit;
        }
        bool EventCard(Rect r,string no,string name,string details,Color accent){
            bool hit=Hit(r);bool hot=r.Contains(Event.current.mousePosition);
            Paint(r,hot?Slate:Ink,9);
            Paint(new Rect(r.x,r.y+13,3,r.height-26),accent,1);
            Text(new Rect(r.x+16,r.y,42,r.height),no,22,accent);
            Text(new Rect(r.x+61,r.y+6,r.width-81,26),name,18,Color.white);
            Text(new Rect(r.x+61,r.y+30,r.width-68,22),details,12,Fog,TextAnchor.MiddleLeft,false);
            return hit;
        }
        public int Draw(Rect r,bool pause,string quality,string climate,string clock,bool auto,bool touch,System.Action changeQuality,System.Action changeWeather,System.Action changeTime,System.Action changeAuto,System.Action changeTouch,bool aimAssist=false,string fireStyle="MANUAL",System.Action toggleAssist=null,System.Action cycleFireStyle=null){
            float x=r.x+32,w=340,cy=r.center.y,y=cy-208;
            if(background)GUI.DrawTexture(r,background,ScaleMode.ScaleAndCrop);
            Paint(r,new Color(.014f,.032f,.054f,pause?.48f:.19f));
            for(int i=0;i<36;i++){
                float strip=r.width*.81f/36;
                Paint(new Rect(r.x+i*strip,r.y,strip+1,r.height),new Color(.013f,.029f,.055f,Mathf.SmoothStep(.97f,.04f,i/35f)));
            }
            Paint(new Rect(x,y,32,3),Mint);Text(new Rect(x+43,y-10,w-43,23),"PORT HURON     /     MICHIGAN",12,Mint);
            if(logo)GUI.DrawTexture(new Rect(x,y+18,w,110),logo,ScaleMode.ScaleToFit);
            else{
                Text(new Rect(x,y+24,w,36),"TWIN BRIDGE CITY",29,Color.white);
                Text(new Rect(x-2,y+51,w+14,64),"UNLEASHED",50,Gold);
            }
            y+=140;
            if(Settings){
                float h=35;
                if(Button(new Rect(x,y,w,h),"GRAPHICS     /     "+quality.ToUpperInvariant()))changeQuality();y+=42;
                if(Button(new Rect(x,y,w,h),"WEATHER     /     "+climate))changeWeather();y+=42;
                if(Button(new Rect(x,y,w,h),"TIME     /     "+clock))changeTime();y+=42;
                if(Button(new Rect(x,y,w,h),auto?"AUTO WEATHER     ON":"AUTO WEATHER     OFF"))changeAuto();y+=42;
                if(Button(new Rect(x,y,w,h),touch?"TOUCH CONTROLS     ON":"TOUCH CONTROLS     OFF"))changeTouch();y+=42;
                if(Button(new Rect(x,y,w,h),"BACK",true))Settings=false;
                var panel=new Rect(r.xMax-425,cy+28,390,144);Paint(panel,Ink,9);
                Text(new Rect(panel.x+20,panel.y+14,350,30),quality.ToUpperInvariant()+"   /   "+(quality=="Performance"?"30 FPS TARGET":"60 FPS TARGET"),16,Mint);
                string hint=quality=="Performance"?"Lower resolution and simpler lighting for slower phones.":quality=="Quality"?"Full resolution with local reflections where supported. Switch to Balanced if turns start to stutter.":"Reduced resolution with bloom, color grading and surface detail. A good starting point on a newer phone.";
                Text(new Rect(panel.x+20,panel.y+44,350,84),hint,15,Color.white,TextAnchor.MiddleLeft,false,true);
                if(toggleAssist!=null&&Button(new Rect(panel.x,panel.y-90,390,38),"AIM ASSIST / "+(aimAssist?"ON":"OFF")))toggleAssist();
                if(cycleFireStyle!=null&&Button(new Rect(panel.x,panel.y-45,390,38),"FIRE MODE / "+fireStyle))cycleFireStyle();
            }else{
                if(Button(new Rect(x,y,w,52),pause?"RESUME":"PLAY DOWNTOWN",true))return pause?4:0;
                Text(new Rect(x,y+66,w,25),"NEW START",12,Fog);
                if(Button(new Rect(x,y+97,166,40),pause?"DOWNTOWN":"NIGHT SHIFT"))return pause?0:3;
                if(Button(new Rect(x+174,y+97,166,40),"POPLAR HOME"))return 1;
                if(Button(new Rect(x,y+145,166,40),"SOUTH PARK"))return 2;
                if(Button(new Rect(x+174,y+145,166,40),pause?"NIGHT SHIFT":"SETTINGS")){if(pause)return 3;Settings=true;}
                if(pause&&Button(new Rect(x,y+195,w,38),"SETTINGS"))Settings=true;
                float right=r.xMax-413,top=cy-157;
                Paint(new Rect(right,top-38,213,28),Ink,6);
                Text(new Rect(right+12,top-38,193,28),"QUICK START     /     EVENTS",12,Mint);
                if(EventCard(new Rect(right,top,380,61),"01","Afterglow","Rain • Huron Ave to Edison Pkwy",Gold))return 5;
                if(EventCard(new Rect(right,top+70,380,61),"02","Pine Grove","Batting • 10-pitch challenge",Mint))return 6;
                if(EventCard(new Rect(right,top+140,380,61),"03","Volt Range","45 seconds • Seven weapons",Mint))return 7;
                if(EventCard(new Rect(right,top+210,380,61),"04","Last Signal","Aircraft drop • 15 rivals • Loot & survive",Gold))return 8;
                if(EventCard(new Rect(right,top+280,380,61),"05","Blue Water Run","Free drive • Both spans at sunset",Mint))return 9;
                if(pause)Text(new Rect(right,top+342,388,23),"A new session ends this activity.",12,Color.white);
            }
            Paint(new Rect(0,r.yMax-36,r.width,36),Ink);
            if(icon)GUI.DrawTexture(new Rect(30,r.yMax-31,26,26),icon,ScaleMode.ScaleToFit);
            Text(new Rect(icon?69:32,r.yMax-36,420,36),(pause?"PAUSED   /   RIVER CITY":"UNLEASHED     /     040     RIVER CITY")+"     /     "+artStatus,12,Fog);
            Text(new Rect(r.xMax-434,r.yMax-36,400,36),clock+"      "+climate+"      /      "+quality.ToUpperInvariant(),12,Mint,TextAnchor.MiddleRight);
            return -1;
        }
        public void Dispose(){Object.Destroy(button);Object.Destroy(hover);}
    }
}
