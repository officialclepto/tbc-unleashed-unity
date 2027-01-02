using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TBC.Preview
{
    // Touch visual and hit test share exactly the same safe-area coordinates.
    public sealed class PreviewControls : IDisposable
    {
        public struct ActionKey {
            public string Label;public Key Key;
            public ActionKey(string label,Key key){Label=label;Key=key;}
        }
        readonly ActionKey[] actions;readonly bool[] held,pressed,previous,found,edge;
        readonly int[] actionTouches;int moveId=-1,lookId=-1;
        Vector2 moveOrigin,lookPrevious;Texture2D ring,disc;Texture2D[] glyphs;GUIStyle textStyle,smallStyle;
        public Vector2 Move{get;private set;}public Vector2 Look{get;private set;}
        public bool IsHeld(int i)=>held[i];public bool Pressed(int i)=>pressed[i];
        public Rect Safe{get{var r=Screen.safeArea;return new Rect(r.x,Screen.height-r.yMax,r.width,r.height);}}
        float Scale=>Mathf.Max(.35f,Mathf.Min(Safe.width/(SurveyTheme?960f:900f),Safe.height/500f));
        float StickRadius=>68*Scale;
        Vector2 StickCenter=>new Vector2(Safe.x+102*Scale,Safe.yMax-105*Scale);
        public PreviewControls(params ActionKey[] a){
            actions=a;held=new bool[a.Length];pressed=new bool[a.Length];previous=new bool[a.Length];
            found=new bool[a.Length];edge=new bool[a.Length];actionTouches=new int[a.Length];Array.Fill(actionTouches,-1);
        }
        public Rect ReservedHud0411{get;set;}
        public string Context043,Service043;bool flying;public bool Practice{get;set;}public bool NearVehicle{get;set;}public bool NearDoor{get;set;}public bool SprintLock{get;set;}public bool Deploying{get;set;}public bool Armed{get;set;}public bool Locked{get;set;}public bool SurveyTheme{get;set;}
        bool Visible(int i,bool driving){
            if(!SurveyTheme)return flying?i!=4&&i!=7&&i!=8:!driving||(i!=2&&i!=4&&i!=8);
            if(Deploying)return i==0||i==1||i==7;
            if(Practice&&(i==0||i==7))return false;
            if(i==0&&!driving&&!flying&&!Deploying&&!NearVehicle&&!NearDoor)return false;
            if(i==5||i==6)return false; // time/recovery moved into the menu
            if(flying)return i<4;
            if(driving)return i==0||i==1||i==2||i==3||i==4||i==7||i==8;
            if(i==10)return Armed;
            if(i==9)return false; // live loadout bar replaces the old cycle button
            return true;
        }
        Rect ButtonRect(int i,bool driving){
            float s=Scale;Vector2 anchor=new Vector2(Safe.xMax,Safe.yMax);float x=0,y=0,size=62;
            switch(i){
                case 0:x=49;y=235;break;
                case 1:x=57;y=55;size=78;break;
                case 2:x=176;y=62;size=75;break;
                case 3:x=135;y=235;break;
                case 4:x=67;y=148;size=86;break;
                case 5:x=220;y=235;size=54;break;
                case 6:x=284;y=235;size=54;break;
                case 7:x=170;y=145;size=70;break;
                case 8:x=257;y=147;size=64;break;
            }
            if(SurveyTheme){
                switch(i){
                    case 0: if(!driving&&!flying)return new Rect(Safe.x+Safe.width*.37f-38*s,Safe.yMax-216*s,76*s,76*s); x=52;y=226;size=58;break;
                    case 1:x=175;y=148;size=65;break;
                    case 2:x=112;y=218;size=65;break;
                    case 3:x=257;y=234;size=50;break;
                    case 4:x=64;y=111;size=106;break;
                    case 7:x=246;y=75;size=64;break;
                    case 8:x=245;y=163;size=56;break;
                    case 10:x=317;y=163;size=54;break;
                    case 11:x=160;y=60;size=62;break;
                }
            }
            if(driving&&i==1){size=94;x=70;y=82;}
            if(driving&&i==7){x=167;y=82;size=68;}
            if(SurveyTheme&&driving){
                switch(i){
                    case 0:x=52;y=226;size=58;break;
                    case 1:x=55;y=142;size=76;break;
                    case 2:x=55;y=52;size=80;break;
                    case 3:x=128;y=226;size=54;break;
                    case 4:x=151;y=52;size=72;break;
                    case 7:x=151;y=142;size=64;break;
                    case 8:x=235;y=142;size=62;break;
                }
            }
            return new Rect(anchor.x-(x+size*.5f)*s,anchor.y-(y+size*.5f)*s,size*s,size*s);
        }
        static Vector2 Top(Vector2 p)=>new Vector2(p.x,Screen.height-p.y);
        public void Poll(bool driving,bool flight=false,bool suspended=false){
            flying=flight;
            Move=Vector2.zero;Look=Vector2.zero;Array.Clear(held,0,held.Length);Array.Clear(edge,0,edge.Length);
            if(suspended){
                moveId=lookId=-1;Array.Fill(actionTouches,-1);
                Array.Clear(previous,0,previous.Length);Array.Clear(pressed,0,pressed.Length);return;
            }
            var k=Keyboard.current;
            if(k!=null){
                Move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
                for(int i=0;i<actions.Length;i++){held[i]=k[actions[i].Key].isPressed;edge[i]=k[actions[i].Key].wasPressedThisFrame;}
            }
            var mouse=Mouse.current;
            if(mouse!=null&&(mouse.rightButton.isPressed||SurveyTheme&&Cursor.lockState==CursorLockMode.Locked))Look=mouse.delta.ReadValue();
            var screen=Touchscreen.current;bool moveFound=false,lookFound=false;Array.Clear(found,0,found.Length);
            if(screen!=null)foreach(var t in screen.touches){
                bool fresh=t.press.wasPressedThisFrame;
                if(!t.press.isPressed&&!fresh)continue;
                int id=t.touchId.ReadValue();Vector2 p=Top(t.position.ReadValue());
                if(fresh){
                    bool button=SurveyTheme&&ReservedHud0411.Contains(p);
                    for(int i=0;!button&&i<actions.Length;i++)if(Visible(i,driving)&&ButtonRect(i,driving).Contains(p)&&actionTouches[i]<0){actionTouches[i]=id;button=true;edge[i]=true;break;}
                    if(SurveyTheme&&!driving&&!flight&&!Practice&&!Deploying&&new Rect(Safe.x+30*Scale,Safe.yMax-210*Scale,140*Scale,30*Scale).Contains(p))button=true;
                    if(!button&&moveId<0&&p.x<Safe.x+Safe.width*.35f&&p.y>Safe.y+Safe.height*.48f){moveId=id;moveOrigin=p;}
                    else if(!button&&lookId<0&&p.y>Safe.y+Safe.height*.19f&&(!SurveyTheme||(p.x<Safe.xMax-49*Scale&&p.y<Safe.yMax-64*Scale))){lookId=id;lookPrevious=p;}
                }
                if(t.press.isPressed){
                    if(id==moveId){moveFound=true;var d=p-moveOrigin;Move=Vector2.ClampMagnitude(new Vector2(d.x,-d.y)/StickRadius,1);}
                    if(id==lookId){lookFound=true;var d=p-lookPrevious;Look+=new Vector2(d.x,-d.y)/(SurveyTheme?Scale:1);lookPrevious=p;}
                    for(int i=0;i<actions.Length;i++)if(id==actionTouches[i]&&Visible(i,driving)){
                        held[i]=true;found[i]=true;
                        if(i==4&&SurveyTheme&&Armed&&!driving&&!flying&&lookId<0){lookId=id;lookPrevious=p;lookFound=true;}
                    }
                }
            }
            if(SurveyTheme&&!driving&&!flight&&!Practice&&!Deploying&&SprintLock&&Move.sqrMagnitude>.04f)held[2]=true;
            if(!moveFound)moveId=-1;if(!lookFound)lookId=-1;
            for(int i=0;i<actions.Length;i++){if(!found[i])actionTouches[i]=-1;pressed[i]=edge[i]||(held[i]&&!previous[i]);previous[i]=held[i];}
            Move=Vector2.ClampMagnitude(Move,1);
            // Only touch actions override the throttle; keyboard WASD remains unchanged.
            if(SurveyTheme&&driving&&actions.Length>4&&(found[2]||found[4])){
                Move=new Vector2(Move.x,found[2]==found[4]?0:found[2]?1:-1);
            }
        }
        static Texture2D Circle(bool outline){
            const int n=128;var t=new Texture2D(n,n,TextureFormat.RGBA32,false){name=outline?"Touch outline":"Touch disc",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var p=new Color32[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float d=new Vector2((x+.5f-n*.5f)/(n*.5f),(y+.5f-n*.5f)/(n*.5f)).magnitude;
                float a=Mathf.Clamp01((.99f-d)*90);if(outline)a*=Mathf.Clamp01((d-.92f)*90);
                p[y*n+x]=new Color32(255,255,255,(byte)(a*255));
            }t.SetPixels32(p);t.Apply(false,true);return t;
        }
        static Texture2D Glyph(params Vector2[][] paths){
            const int n=64;var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Original touch icon",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pix=new Color32[n*n];
            foreach(var path in paths)for(int i=1;i<path.Length;i++){
                Vector2 a=path[i-1]*(n-1),b=path[i]*(n-1);int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)));
                for(int j=0;j<=steps;j++){
                    var p=Vector2.Lerp(a,b,(float)j/steps);
                    for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++){int px=Mathf.RoundToInt(p.x)+x,py=Mathf.RoundToInt(p.y)+y;if(px>=0&&px<n&&py>=0&&py<n&&x*x+y*y<=5)pix[py*n+px]=new Color32(255,255,255,255);}
                }
            }
            tex.SetPixels32(pix);tex.Apply(false,true);return tex;
        }
        static Vector2[] Path(params float[] xy){var a=new Vector2[xy.Length/2];for(int i=0;i<a.Length;i++)a[i]=new Vector2(xy[i*2],xy[i*2+1]);return a;}
        void MakeGlyphs(){
            glyphs=new Texture2D[12];
            glyphs[11]=Glyph(Path(.50f,.14f,.76f,.24f,.86f,.50f,.76f,.76f,.50f,.86f,.24f,.76f,.14f,.5f,.24f,.24f,.5f,.14f),Path(.5f,.06f,.5f,.33f),Path(.5f,.67f,.5f,.94f),Path(.06f,.5f,.33f,.5f),Path(.67f,.5f,.94f,.5f));
            glyphs[0]=Glyph(Path(.14f,.23f,.14f,.59f,.28f,.8f,.72f,.8f,.86f,.59f,.86f,.23f,.14f,.23f),Path(.15f,.51f,.85f,.51f),Path(.27f,.37f,.39f,.37f),Path(.62f,.37f,.74f,.37f));
            glyphs[1]=Glyph(Path(.5f,.15f,.5f,.84f,.23f,.57f),Path(.5f,.84f,.78f,.57f));
            glyphs[2]=Glyph(Path(.18f,.21f,.51f,.5f,.18f,.79f),Path(.48f,.21f,.81f,.5f,.48f,.79f));
            glyphs[3]=Glyph(Path(.10f,.49f,.26f,.68f,.5f,.76f,.74f,.68f,.90f,.49f,.74f,.30f,.5f,.22f,.26f,.30f,.10f,.49f),Path(.37f,.49f,.5f,.61f,.63f,.49f,.5f,.37f,.37f,.49f));
            glyphs[4]=Glyph(Path(.24f,.16f,.24f,.39f,.13f,.57f,.22f,.66f,.33f,.54f,.33f,.83f,.46f,.83f,.46f,.67f,.59f,.78f,.7f,.67f,.83f,.67f,.83f,.38f,.72f,.16f,.24f,.16f));
            glyphs[7]=Glyph(Path(.14f,.52f,.5f,.88f,.86f,.52f,.50f,.14f,.14f,.52f),Path(.5f,.31f,.5f,.73f),Path(.31f,.52f,.69f,.52f));
            glyphs[8]=Glyph(Path(.15f,.35f,.15f,.15f,.35f,.15f),Path(.65f,.15f,.85f,.15f,.85f,.35f),Path(.85f,.65f,.85f,.85f,.65f,.85f),Path(.35f,.85f,.15f,.85f,.15f,.65f),Path(.5f,.37f,.5f,.63f),Path(.37f,.5f,.63f,.5f));
            glyphs[9]=Glyph(Path(.17f,.71f,.83f,.71f,.61f,.88f),Path(.83f,.71f,.61f,.54f),Path(.83f,.29f,.17f,.29f,.39f,.12f),Path(.17f,.29f,.39f,.46f));
            glyphs[10]=Glyph(Path(.80f,.66f,.68f,.84f,.38f,.84f,.18f,.64f,.18f,.35f,.38f,.15f,.66f,.15f,.82f,.36f),Path(.80f,.66f,.80f,.92f),Path(.80f,.66f,.56f,.66f));
        }
        void Paint(Rect rect,Texture2D texture,Color tint){GUI.color=tint;GUI.DrawTexture(rect,texture);}
        string Label(int i,bool driving){
            if(flying){if(i==0)return "EXIT";if(i==1)return "DOWN";if(i==2)return "UP";}
            if(Deploying){if(i==1)return "CHUTE";if(i==7)return "DEPLOY";}
            if(SurveyTheme&&driving){if(i==2)return "GAS";if(i==4)return "REVERSE";if(i==8)return "SLIDE";}
            if(SurveyTheme&&Armed&&i==8)return "AIM";
            if(SurveyTheme&&i==11)return "CROUCH";
            switch(i){case 0:return driving?"EXIT":Deploying?"DROP":!string.IsNullOrEmpty(Context043)?Context043:NearDoor&&!NearVehicle?"ENTER":"ENTER VEHICLE";case 1:return driving?"BRAKE":SurveyTheme&&Locked?"EVADE":"JUMP";case 2:return "RUN";case 3:return "VIEW";case 4:return SurveyTheme&&Armed?"FIRE":"STRIKE";case 5:return "LIGHT";case 6:return "RESET";case 7:return !string.IsNullOrEmpty(Service043)?Service043:SurveyTheme&&!driving&&Locked?"GUARD":"USE";default:return actions[i].Label;}
        }
        public void Draw(bool driving,bool flight=false){
            flying=flight;
            if(!ring){ring=Circle(true);disc=Circle(false);if(SurveyTheme)MakeGlyphs();}
            float s=Scale;var old=GUI.color;var c=moveId>=0?moveOrigin:StickCenter;
            var baseRect=new Rect(c.x-StickRadius,c.y-StickRadius,StickRadius*2,StickRadius*2);
            if(!SurveyTheme||!OverdriveArt041.Draw(baseRect,"UI/stick")){Paint(baseRect,disc,new Color(.025f,.045f,.065f,.50f));Paint(baseRect,ring,new Color(.78f,.87f,.91f,.50f));}
            var stick=c+new Vector2(Move.x,-Move.y)*StickRadius*.62f;float knob=54*s;
            var handle=new Rect(stick.x-knob*.5f,stick.y-knob*.5f,knob,knob);
            Paint(handle,disc,new Color(.12f,.17f,.21f,.91f));Paint(handle,ring,new Color(.89f,.94f,.94f,.8f));
            if(textStyle==null){textStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};smallStyle=new GUIStyle(textStyle);}
            textStyle.fontSize=Mathf.Max(9,Mathf.RoundToInt(13*s));smallStyle.fontSize=Mathf.Max(8,Mathf.RoundToInt(11*s));
            textStyle.normal.textColor=Color.white;smallStyle.normal.textColor=new Color(.85f,.92f,.96f);
            for(int i=0;i<actions.Length;i++){
                if(!Visible(i,driving))continue;var r=ButtonRect(i,driving);bool primary=driving?i==2:i==4||SurveyTheme&&i==0&&NearVehicle&&!Deploying;
                Color accent=SurveyTheme?(primary?new Color(.19f,.92f,.87f,.98f):new Color(.20f,.87f,.82f,.92f)):primary?new Color(1,.67f,.25f,.95f):new Color(.74f,.86f,.94f,.65f);
                Paint(r,disc,held[i]?new Color(.63f,.35f,.12f,.94f):SurveyTheme?new Color(.015f,.037f,.060f,.82f):new Color(.035f,.055f,.08f,.68f));
                Paint(r,ring,accent);GUI.color=Color.white;
                string icon=driving||flying?null:i==0?(NearDoor&&!NearVehicle?"interact":"enter"):i==1?"jump":i==2?"sprint":i==3?"touch":i==4?(Armed?"aim":"attack"):i==7?"interact":i==8?(Armed?"aim":"fists"):i==10?"ammo":i==11?"crouch":null;
                if(SurveyTheme&&!driving&&!flying&&OverdriveArt041.Draw(r,primary?"UI/primary":"UI/small")){
                    if(held[i])Paint(r,disc,new Color(.20f,.80f,.95f,.18f));GUI.color=Color.white;
                }
                float iconSize=r.width*.66f;
                if(SurveyTheme&&icon!=null&&OverdriveArt041.Icon(new Rect(r.center.x-iconSize*.5f,r.center.y-iconSize*.53f,iconSize,iconSize),icon)){
                    GUI.Label(new Rect(r.x-18*s,r.yMax-3*s,r.width+36*s,18*s),Label(i,driving),smallStyle);
                }else if(SurveyTheme&&glyphs!=null&&i<glyphs.Length&&glyphs[i]&&!(driving&&(i==2||i==4))){
                    float size=r.width*.41f;
                    GUI.DrawTexture(new Rect(r.center.x-size*.5f,r.y+r.height*.15f,size,size),glyphs[Armed&&i==4?11:i]);
                    GUI.Label(new Rect(r.x,r.y+r.height*.56f,r.width,r.height*.36f),Label(i,driving),smallStyle);
                }else GUI.Label(r,Label(i,driving),r.width<65*s?smallStyle:textStyle);
            }
            GUI.color=Color.white;
            GUI.Label(new Rect(c.x-70*s,c.y+StickRadius+3*s,140*s,20*s),flying?"FLIGHT":driving?(SurveyTheme?"STEER / DRIVE":"STEER / THROTTLE"):"MOVE",smallStyle);
            GUI.color=old;
        }
        public void Dispose(){if(ring)UnityEngine.Object.Destroy(ring);if(disc)UnityEngine.Object.Destroy(disc);if(glyphs!=null)foreach(var g in glyphs)if(g)UnityEngine.Object.Destroy(g);}
    }
}
