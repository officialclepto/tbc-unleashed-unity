using UnityEngine;
namespace TBC.Preview
{
    // Shared, safe-area canvas for the title, driving instruments and loadout.
    public sealed class SurveyFrontEnd : System.IDisposable
    {
        readonly Texture2D background=OverdriveArt041.Get("Brand/Menu")??Resources.Load<Texture2D>("Branding/MenuBackground");
        readonly Texture2D logo=Resources.Load<Texture2D>("Harbor043/Brand/Logo")??OverdriveArt041.Get("Brand/Logo")??Resources.Load<Texture2D>("Branding/Logo");
        readonly Texture2D icon=Resources.Load<Texture2D>("Harbor043/Brand/iOS")??Resources.Load<Texture2D>("Branding/AppIcon");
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
        bool EventCard(Rect r,string iconKey,string name,string details,Color accent){
            bool hit=Hit(r);bool hot=r.Contains(Event.current.mousePosition);
            Paint(r,new Color(.02f,.07f,.10f,hot?1f:.97f),9);Paint(new Rect(r.x,r.y+8,4,r.height-16),accent,2);
            OverdriveArt041.Icon(new Rect(r.x+12,r.y+5,49,r.height-10),iconKey);
            Text(new Rect(r.x+72,r.y+5,r.width-100,27),name,18,Color.white);
            Text(new Rect(r.x+72,r.y+32,r.width-90,23),details,12,Fog,TextAnchor.MiddleLeft,false);
            Text(new Rect(r.xMax-26,r.y,23,r.height),"›",25,accent,TextAnchor.MiddleCenter);
            return hit;
        }
        public int Draw(Rect r,bool pause,string quality,string climate,string clock,bool auto,bool touch,System.Action changeQuality,System.Action changeWeather,System.Action changeTime,System.Action changeAuto,System.Action changeTouch,bool aimAssist=false,string fireStyle="MANUAL",System.Action toggleAssist=null,System.Action cycleFireStyle=null){
            float x=r.x+36,w=Mathf.Min(345,r.width*.35f),cy=r.center.y,y=r.y+34;
            Paint(r,new Color(.027f,.037f,.052f,1));
            // The full-bleed scene remains visible between solid, deliberately separated menu panels.
            if(background)GUI.DrawTexture(r,background,ScaleMode.ScaleAndCrop);
            Paint(r,new Color(.014f,.023f,.039f,.32f));
            Paint(new Rect(r.x,r.y,w+72,r.height),new Color(.025f,.039f,.055f,.97f));
            if(logo)GUI.DrawTexture(new Rect(x,y,w,Settings?94:164),logo,ScaleMode.ScaleToFit);
            else{
                Text(new Rect(x,y+20,w,40),"TWIN BRIDGE CITY",27,Color.white);
                Text(new Rect(x,y+60,w,43),"UNLEASHED",38,Gold);
            }
            y+=Settings?108:182;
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
                if(pause&&Button(new Rect(x,y-3,w,43),"RESUME",true))return 4;
                float start=y+(pause?50:0);
                if(Button(new Rect(x,start,w,52),"FREE ROAM",!pause))return 1;
                if(Button(new Rect(x,start+62,w,42),"SETTINGS"))Settings=true;
                Text(new Rect(x,start+113,w,32),"Story jobs available in Free Roam",12,Fog,TextAnchor.MiddleLeft,false);
                float cardWidth=Mathf.Min(325,(r.width-w-125)*.48f);
                float right=r.xMax-cardWidth-26,top=r.y+88;
                Text(new Rect(right,top-35,cardWidth,27),"GAME MODES",17,Gold);
                if(EventCard(new Rect(right,top,cardWidth,67),"aim","TBC ROYAL","Drop • loot • survive",Gold))return 8;
                if(EventCard(new Rect(right,top+77,cardWidth,67),"rifle","DEADSHOT","Timed shooting range",Mint))return 7;
                if(EventCard(new Rect(right,top+154,cardWidth,67),"fists","DA GYM","Cage & bag training",Mint))return 6;
                if(EventCard(new Rect(right,top+231,cardWidth,67),"carpin","BABY DRIVER","Four cars • Three laps",Gold))return 9;
            }
            Paint(new Rect(0,r.yMax-36,r.width,36),Ink);
            if(icon)GUI.DrawTexture(new Rect(30,r.yMax-31,26,26),icon,ScaleMode.ScaleToFit);
            Text(new Rect(icon?69:32,r.yMax-36,420,36),(pause?"PAUSED  /  HARBORLINE":"UNLEASHED  /  043 HARBORLINE"),12,Fog);
            Text(new Rect(r.xMax-434,r.yMax-36,400,36),clock+"      "+climate+"      /      "+quality.ToUpperInvariant(),12,Mint,TextAnchor.MiddleRight);
            return -1;
        }
        public void Dispose(){Object.Destroy(button);Object.Destroy(hover);}
    }
}
