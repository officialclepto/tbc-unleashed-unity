using System;
using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    // Deterministic generated art for the first downtown slice. Geometry is an interpretation,
    // not a surveyed recreation; user-owned landmark models can replace these prefabs later.
    public sealed class DowntownArt : IDisposable
    {
        readonly PreviewStage s;
        readonly List<Material> materials=new List<Material>();
        readonly List<Texture2D> textures=new List<Texture2D>();
        readonly Dictionary<Material,Color> roadColors=new Dictionary<Material,Color>();
        readonly Dictionary<Material,Color> snowSurfaces=new Dictionary<Material,Color>();
        readonly Dictionary<string,Material> cache=new Dictionary<string,Material>();
        readonly Material lit;readonly bool detailed;
        bool hasAsphalt,hasGrass;
        public int PackSurfaces=>(hasAsphalt?1:0)+(hasGrass?1:0);
        readonly Color cream=new Color(.79f,.73f,.61f), red=new Color(.51f,.055f,.080f), metal=new Color(.10f,.13f,.15f), gold=new Color(.96f,.67f,.25f);
        readonly Color glass=new Color(.12f,.24f,.32f), warmGlass=new Color(.64f,.47f,.26f);
        public DowntownArt(PreviewStage stage,bool detailed=false){s=stage;this.detailed=detailed;lit=Resources.Load<Material>("PreviewSurface");}
        Material MaterialFor(string kind,Color tint,Vector2 tile,float smooth=.25f){
            string key=kind+":"+tint.ToString()+":"+tile.ToString()+":"+smooth;
            if(cache.TryGetValue(key,out var m))return m;
            // Optional owner PBR material slots override generated surface textures without editing original assets.
            bool packed=detailed&&(kind=="grass"||kind=="asphalt")&&Resources.Load<Texture2D>("Crossfire030/"+kind+"Color")&&Resources.Load<Texture2D>("Crossfire030/"+kind+"Relief");
            if(packed){if(kind=="asphalt")hasAsphalt=true;else hasGrass=true;}
            var supplied=packed?null:Resources.Load<Material>("Materials/City/"+kind);
            bool terrain=kind=="asphalt"||kind=="pavers"||kind=="grass"||kind=="roof";
            bool structure=kind=="brick"||kind=="cedar"||kind=="siding";
            bool responsive=terrain||detailed&&(structure||kind=="glass"||kind=="paint");
            var climateShader=responsive?Resources.Load<Shader>("SurveyWeatherSurface"):null;
            bool importLit=supplied&&supplied.shader&&supplied.shader.name=="Universal Render Pipeline/Lit"&&supplied.renderQueue<2500;
            bool custom=climateShader&&climateShader.isSupported&&(!supplied||importLit&&detailed);
            m=custom?new Material(climateShader):supplied?new Material(supplied):lit?new Material(lit):new Material(Shader.Find("Universal Render Pipeline/Lit"));
            // The source grass is a dry olive/brown photograph, not a neutral albedo.
            // Keep its texture detail, but restore the green ground palette. Asphalt stays neutral.
            Color baseColor=packed?(kind=="grass"?new Color(.58f,1f,.80f):Color.white):supplied&&supplied.HasProperty("_BaseColor")?supplied.GetColor("_BaseColor")*Color.Lerp(Color.white,tint,.22f):tint;
            if(packed&&kind=="grass"&&!custom)baseColor=new Color(.58f,1f,.50f);
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",baseColor);
            if(!supplied&&m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);
            if(custom){
                m.SetFloat("_SurfaceType",kind=="asphalt"?1:structure?2:kind=="glass"?3:kind=="paint"?4:kind=="grass"?6:0);
                m.SetFloat("_BumpScale",terrain?.84f:.96f);
            }
            if(supplied){
                if(custom){
                    foreach(string prop in new[]{"_BaseMap","_BumpMap","_OcclusionMap","_MetallicGlossMap"}){
                        var tex=supplied.GetTexture(prop);if(tex)m.SetTexture(prop,tex);
                    }
                    foreach(string prop in new[]{"_BumpScale","_Smoothness","_Metallic"})m.SetFloat(prop,supplied.GetFloat(prop));
                    m.SetFloat("_HasMask",supplied.GetTexture("_MetallicGlossMap")?1:0);
                    m.SetFloat("_SourceMode",2);
                }
                if(m.HasProperty("_BaseMap"))m.SetTextureScale("_BaseMap",tile);
            }else if(terrain||structure||kind=="water"){
                string prefix=(packed?"Crossfire030/":"PortHuronBakes/")+kind;
                var tex=detailed&&(custom||packed)?Resources.Load<Texture2D>(prefix+"Color"):null;
                var detail=tex?Resources.Load<Texture2D>(prefix+"Relief"):null;
                if(tex&&detail&&custom){
                    m.SetTexture("_Relief",detail);m.SetFloat("_SourceMode",1);
                    if(packed)m.SetFloat("_BumpScale",kind=="grass"?.90f:1.18f);
                }else if(!tex){
                    tex=Pattern(kind);
                    if(m.HasProperty("_BumpMap")){
                        m.SetTexture("_BumpMap",normals[kind]);m.SetFloat("_BumpScale",kind=="asphalt"?.45f:.72f);m.EnableKeyword("_NORMALMAP");
                        if(custom)m.SetFloat("_SourceMode",2);
                    }
                }
                m.SetTexture("_BaseMap",tex);m.SetTextureScale("_BaseMap",tile);
            }
            if(kind=="light"){
                m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",tint*1.7f);
            }
            if(m.HasProperty("_SnowRole"))m.SetFloat("_SnowRole",kind=="grass"?1f:kind=="roof"?.94f:kind=="pavers"?.82f:kind=="glass"?0:kind=="paint"?.74f:.70f);
            if(kind=="asphalt")roadColors[m]=baseColor;
            if(kind=="grass"||kind=="roof")snowSurfaces[m]=baseColor;
            materials.Add(m);cache[key]=m;return m;
        }
        public void SetWeather(int mode){
            foreach(var pair in roadColors){
                pair.Key.SetColor("_BaseColor",mode==1?pair.Value*.73f:mode==2?Color.Lerp(pair.Value,new Color(.53f,.58f,.63f),.48f):pair.Value);
                pair.Key.SetFloat("_Smoothness",mode==1?.86f:mode==2?.35f:.25f);
            }
        }
        public void SetClimate(float wet,float snow){
            foreach(var pair in roadColors){
                if(pair.Key.HasProperty("_SnowRole"))continue;
                pair.Key.SetColor("_BaseColor",Color.Lerp(pair.Value*Mathf.Lerp(1,.69f,wet),new Color(.59f,.64f,.67f),snow*.65f));
                pair.Key.SetFloat("_Smoothness",Mathf.Lerp(Mathf.Lerp(.25f,.87f,wet),.32f,snow));
            }
            foreach(var pair in snowSurfaces)if(!pair.Key.HasProperty("_SnowRole"))pair.Key.SetColor("_BaseColor",Color.Lerp(pair.Value,new Color(.79f,.83f,.88f),snow*.78f));
        }
        readonly Dictionary<string,Texture2D> patterns=new Dictionary<string,Texture2D>();
        readonly Dictionary<string,Texture2D> normals=new Dictionary<string,Texture2D>();
        Texture2D Pattern(string kind){
            if(patterns.TryGetValue(kind,out var tex))return tex;
            const int n=256;tex=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Procedural "+kind,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            var normal=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name=kind+" normal",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            var rng=new System.Random(321+kind.Length*13);var p=new Color32[n*n];var heights=new float[n*n];var np=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float grain=(float)rng.NextDouble(),weather=Mathf.PerlinNoise(x*.039f,y*.039f),fine=Mathf.PerlinNoise(x*.23f,y*.23f);
                float v,h;
                if(kind=="brick"){
                    int row=y/32,shift=(row%2)*32,a=(x+shift)%64,b=y%32;
                    float joint=Mathf.Clamp01(Mathf.Min(Mathf.Min(a,63-a),Mathf.Min(b,31-b))/3f);
                    v=Mathf.Lerp(.53f,.78f+.16f*Mathf.Sin((row*7+(x+shift)/64)*1.9f),joint);
                    h=.1f+joint*.65f+fine*.08f;
                }else if(kind=="pavers"){
                    int a=x%64,b=y%64;float joint=Mathf.Clamp01(Mathf.Min(Mathf.Min(a,63-a),Mathf.Min(b,63-b))/2f);
                    v=Mathf.Lerp(.48f,.86f+.07f*Mathf.Sin((x/64)*9+(y/64)*3),joint);h=.2f+joint*.45f+fine*.065f;
                }else if(kind=="cedar"){
                    int row=y/32,a=(x+(row%2)*16)%32,b=y%32;
                    float joint=Mathf.Clamp01(Mathf.Min(Mathf.Min(a,31-a),Mathf.Min(b,31-b))/2f);
                    v=Mathf.Lerp(.52f,.79f+.14f*Mathf.Sin((row*8+x/32)*2),joint);h=.16f+joint*.5f+fine*.08f;
                }else if(kind=="siding"||kind=="roof"){
                    int seam=y%(kind=="siding"?32:16);
                    v=.78f+.13f*weather-(seam<2?.24f:0);h=seam<2?.16f:.48f+fine*.09f;
                }else if(kind=="water"){
                    // Small directional wavelets plus low-frequency swells; not a flat blue material.
                    float wave=.5f+.5f*Mathf.Sin(y*.35f+Mathf.Sin(x*.11f)*2.1f+weather*2.5f);
                    v=.70f+.15f*wave+.10f*weather;h=.30f+.32f*wave+.1f*fine;
                }else if(kind=="grass"){v=.60f+.32f*weather+.08f*grain;h=.38f+.12f*fine+.045f*grain;}
                else{v=.64f+.22f*weather+.07f*fine+.10f*grain;h=.43f+.14f*fine+.035f*grain;}
                v=Mathf.Clamp01(v+(grain-.5f)*.08f+(weather-.5f)*.08f);
                byte j=(byte)(v*255);p[y*n+x]=new Color32(j,j,j,255);heights[y*n+x]=h;
            }
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float dx=heights[y*n+(x+1)%n]-heights[y*n+(x+n-1)%n],dy=heights[((y+1)%n)*n+x]-heights[((y+n-1)%n)*n+x];
                var v=new Vector3(-dx*1.7f,-dy*1.7f,1).normalized;
                np[y*n+x]=new Color32((byte)((v.x*.5f+.5f)*255),(byte)((v.y*.5f+.5f)*255),(byte)((v.z*.5f+.5f)*255),255);
            }
            tex.SetPixels32(p);tex.Apply(true,true);normal.SetPixels32(np);normal.Apply(true,true);
            patterns[kind]=tex;normals[kind]=normal;textures.Add(tex);textures.Add(normal);return tex;
        }
        public Material SurveyMaterial(string kind,Color tint,float smooth=.25f)=>MaterialFor(kind,tint,Vector2.one,smooth);
        public GameObject Surface(string name,Vector3 p,Vector3 size,Color color,string kind,bool collision,Transform parent=null,Vector2? repeat=null,float smooth=.25f){
            GameObject o=s.Box(name,p,size,color,collision,parent);
            o.GetComponent<Renderer>().sharedMaterial=MaterialFor(kind,color,repeat??new Vector2(Mathf.Max(1,size.x/2),Mathf.Max(1,size.z/2)),smooth);
            return o;
        }
        void Part(string name,Transform parent,float x,float y,float z,float w,float h,float d,Color c,bool col=false){
            s.Box(name,new Vector3(x,y,z),new Vector3(w,h,d),c,col,parent);
        }
        void Glow(string name,Transform parent,Vector3 p,Vector3 dim,Color c){
            Surface(name,p,dim,c,"light",false,parent,Vector2.one,.5f);
        }
        void Label(string text,Transform parent,Vector3 p,float width,float height,Color color,Vector3 rotation){
            var sign=s.Sign(text,p,rotation,1f,color,parent);
            // Explicit scale against the TextMesh bounds instead of relying on font world size.
            var renderer=sign.GetComponent<Renderer>();var size=renderer.localBounds.size;
            if(size.x>.001f&&size.y>.001f){
                float scale=Mathf.Min(width/size.x,height/size.y);sign.transform.localScale=Vector3.one*scale;
            }
        }
        void Glass(Transform root,float x,float y,float z,float w,float h,bool bright){
            Part("Window recess",root,x,y,z,w+.15f,h+.15f,.14f,metal);
            Surface("Glazing",new Vector3(x,y,z-.084f),new Vector3(w,h,.035f),bright?warmGlass:glass,"glass",false,root,Vector2.one,.86f);
            Part("Window mullion",root,x,y,z-.11f,.045f,h,.045f,cream);
            Part("Window transom",root,x,y+h*.25f,z-.11f,w,.045f,.045f,cream);
            Part("Stone sill",root,x,y-h*.5f,z-.14f,w+.16f,.11f,.20f,cream);
        }
        public void Storefront(string name,Vector3 p,float width,float height,float depth,Color paint,float rot,int variant){
            var root=s.Group(name,p);root.localEulerAngles=Vector3.up*rot;
            Surface("Masonry shell",new Vector3(0,height*.5f,0),new Vector3(width,height,depth),paint,"brick",true,root,new Vector2(width*.6f,height*.4f));
            float front=-depth*.5f;
            Part("Foundation",root,0,.45f,front-.1f,width,.9f,.2f,metal);
            Part("Upper cornice",root,0,height-.15f,0,width+.45f,.38f,depth+.45f,cream);
            Part("Parapet",root,0,height+.25f,front,width+.18f,.45f,.22f,paint);
            for(float y=3.2f;y<height-1;y+=2.8f)for(float x=-width*.5f+1.3f;x<width*.5f-.6f;x+=2.4f)Glass(root,x,y+1.1f,front-.06f,1.55f,1.6f,(variant+(int)(x*3+y))%5==0);
            for(float x=-width*.5f+1.2f;x<width*.5f-.5f;x+=2.4f)Glass(root,x,1.45f,front-.06f,1.85f,2.2f,(variant+(int)(x*3))%3==0);
            Part("Door frame",root,0,1.35f,front-.15f,1.5f,2.7f,.18f,metal);
            Surface("Double door",new Vector3(0,1.35f,front-.26f),new Vector3(1.33f,2.52f,.09f),glass,"glass",false,root,Vector2.one,.8f);
            Part("Door bar",root,0,1.12f,front-.33f,1.24f,.055f,.05f,cream);
            var palette=new[]{new Color(.19f,.29f,.25f),new Color(.46f,.11f,.13f),new Color(.17f,.23f,.34f),new Color(.37f,.28f,.16f)};
            Color accent=palette[Mathf.Abs(variant)%palette.Length];
            Part("Shop sign fascia",root,0,3.05f,front-.20f,width-.4f,.68f,.24f,accent);
            Label(name,root,new Vector3(0,3.06f,front-.34f),width*.88f,.47f,cream,Vector3.zero);
            if(variant%2==0){
                var awning=s.Box("Fabric canopy",new Vector3(0,2.64f,front-.65f),new Vector3(width-.4f,.14f,.94f),accent,false,root);awning.transform.localEulerAngles=new Vector3(12,0,0);
                for(int i=0;i<(int)width;i+=2)Part("Awning seam",root,-width/2+.5f+i,2.55f,front-1.06f,.10f,.10f,.22f,cream);
            }
            for(int side=-1;side<=1;side+=2)Part("Corner pilaster",root,side*(width*.5f-.13f),height*.5f,front-.14f,.23f,height,.24f,cream);
            // Side elevations: selected windows, stone banding and service entrances.
            // Local +/−X walls used to be featureless boxes when viewed from the street.
            for(int side=-1;side<=1;side+=2){
                var wall=s.Group("Side elevation",new Vector3(side*width*.5f,0,0),root);
                wall.localEulerAngles=new Vector3(0,-side*90,0);
                for(float y=4.25f;y<height-.75f;y+=2.8f)
                    for(float x=-depth*.5f+1.75f;x<depth*.5f-1.1f;x+=3.2f)
                        Glass(wall,x,y,-.075f,1.3f,1.55f,(variant+(int)(y+x*2))%4==0);
                Part("Side stone belt",wall,0,3.08f,-.075f,depth,.16f,.16f,cream);
                Part("Service door",wall,depth*.27f,1.15f,-.11f,1.26f,2.3f,.16f,metal);
                Part("Service door inset",wall,depth*.27f,1.14f,-.21f,1.08f,2.1f,.10f,new Color(.27f,.29f,.30f));
            }
            // Rooftop service boxes help the aerial silhouette without extra real-time lights.
            Part("Roof HVAC",root,width*.25f,height+.42f,depth*.2f,1.45f,.64f,1.0f,metal);
        }
        public void McMorran(Vector3 pos){
            var r=s.Group("McMorran Arena — landmark proxy",pos);r.localEulerAngles=Vector3.up*90;
            const float w=17f,d=14f,h=9.3f,z=-d*.5f;
            Surface("Arena masonry",new Vector3(0,h*.5f,0),new Vector3(w,h,d),new Color(.55f,.32f,.24f),"brick",true,r,new Vector2(9,5));
            Part("Venue cornice",r,0,h+.06f,0,w+.5f,.4f,d+.4f,cream);
            for(int i=-3;i<=3;i++){
                float x=i*2.22f;
                Glass(r,x,4.25f,z-.05f,1.86f,5.3f,i%3==0);
                Part("Colonnade",r,x+.99f,3.8f,z-.62f,.23f,7.6f,.55f,cream);
                Part("Entrance doors",r,x,1.16f,z-.24f,1.36f,2.32f,.22f,metal);
                Part("Door glass",r,x,1.50f,z-.37f,1.18f,1.44f,.05f,glass);
            }
            Part("Entrance canopy",r,0,3.05f,z-1.08f,w-.5f,.5f,2.15f,metal);
            Part("Arena name panel",r,0,7.85f,z-.20f,w-.6f,1.22f,.25f,metal);
            Label("McMORRAN ARENA",r,new Vector3(0,7.86f,z-.35f),w-1.3f,.91f,cream,Vector3.zero);
            Label("PORT HURON   •   HOME ICE",r,new Vector3(0,3.07f,z-2.18f),w-2f,.33f,new Color(.63f,.89f,1),Vector3.zero);
            for(int i=-6;i<=6;i++)Glow("Canopy lamp",r,new Vector3(i*1.22f,2.77f,z-1.60f),new Vector3(.31f,.045f,.31f),gold);
            // Clock tower inspired by the original game's landmark detailing.
            Part("Clock tower",r,-w*.40f,6.3f,z+.25f,2.9f,12.6f,2.65f,cream,true);
            Part("Tower trim",r,-w*.40f,12.72f,z+.25f,3.2f,.25f,2.95f,metal);
            var clock=s.Part("Clock dial",PrimitiveType.Cylinder,new Vector3(-w*.4f,10.82f,z-1.17f),new Vector3(2.15f,.09f,2.15f),metal,false,r);
            clock.transform.localEulerAngles=new Vector3(90,0,0);
            for(int i=0;i<12;i++){float t=i*Mathf.PI/6;
                Part("Clock index",r,-w*.4f+Mathf.Sin(t)*.84f,10.82f+Mathf.Cos(t)*.84f,z-1.29f,.08f,.15f,.035f,gold);
            }
            Part("Clock hand",r,-w*.40f,11.12f,z-1.32f,.055f,.62f,.05f,cream);
            var hand=s.Box("Clock minute hand",new Vector3(-w*.4f+.24f,10.82f,z-1.33f),new Vector3(.48f,.065f,.05f),cream,false,r);
            hand.transform.localEulerAngles=new Vector3(0,0,-18);
        }
        public void Sperry(Vector3 pos){
            var r=s.Group("Sperry's Moviehouse — landmark proxy",pos);r.localEulerAngles=Vector3.up*90;
            const float w=13.6f,h=13.0f,d=14f,z=-d*.5f;
            Surface("Moviehouse facade",new Vector3(0,h*.5f,0),new Vector3(w,h,d),cream,"brick",true,r,new Vector2(8,6));
            for(int floor=0;floor<4;floor++)for(int i=-2;i<=2;i++)Glass(r,i*2.48f,1.8f+floor*3.03f,z-.055f,2.04f,2.42f,(i+floor)%4==0);
            for(int i=0;i<3;i++)Part("Red upper trim",r,0,h-.9f+i*.43f,0,w+.3f,.19f,d+.3f,red);
            Part("Marquee",r,0,3.74f,z-1.10f,w-.1f,1.08f,2.10f,red);
            Glow("Marquee illuminated face",r,new Vector3(0,3.75f,z-2.17f),new Vector3(w-.46f,.72f,.055f),new Color(.88f,.67f,.35f));
            Label("SPERRY'S   •   MOVIEHOUSE",r,new Vector3(0,3.75f,z-2.23f),w-.8f,.48f,metal,Vector3.zero);
            for(int i=0;i<30;i++)foreach(float y in new[]{3.17f,4.30f})Glow("Marquee bulb",r,new Vector3(-w*.46f+i*w*.92f/29f,y,z-2.19f),new Vector3(.12f,.12f,.10f),gold);
            Part("Vertical blade",r,w*.32f,9.0f,z-1.0f,1.4f,8.2f,.42f,red);
            Glow("Blade edge",r,new Vector3(w*.32f-.69f,9,z-1.24f),new Vector3(.055f,8.1f,.05f),new Color(.95f,.12f,.23f));
            string letters="SPERRYS";
            for(int i=0;i<letters.Length;i++)Label(letters[i].ToString(),r,new Vector3(w*.32f,12.45f-i*1.05f,z-1.24f),1.2f,.92f,cream,Vector3.zero);
            for(int i=-1;i<=1;i++){
                Part("Cinema glass doors",r,i*1.45f,1.35f,z-.25f,1.35f,2.7f,.24f,glass);
                Part("Cinema push bar",r,i*1.45f,1.1f,z-.39f,1.2f,.09f,.09f,cream);
            }
            for(int side=-1;side<=1;side+=2){Part("Poster board",r,side*4.6f,1.65f,z-.28f,1.62f,2.24f,.24f,metal);
                Glow("Poster panel",r,new Vector3(side*4.6f,1.65f,z-.42f),new Vector3(1.34f,1.90f,.06f),side==1?new Color(.35f,.63f,.76f):new Color(.79f,.41f,.17f));
                Label("NOW\nSHOWING",r,new Vector3(side*4.6f,1.7f,z-.47f),1.25f,1.42f,cream,Vector3.zero);}
        }
        public void StreetSign(Vector3 p,string first,string second,float yaw=0){
            var r=s.Group("Street corner signs",p);r.rotation=Quaternion.Euler(0,yaw,0);
            s.Part("Galvanized post",PrimitiveType.Cylinder,new Vector3(0,1.76f,0),new Vector3(.10f,1.76f,.10f),metal,true,r);
            Color green=new Color(.045f,.29f,.19f);
            Part("Street sign plate",r,0,3.12f,0,2.65f,.37f,.085f,green);
            Label(first,r,new Vector3(0,3.13f,-.050f),2.49f,.26f,Color.white,Vector3.zero);
            Label(first,r,new Vector3(0,3.13f,.050f),2.49f,.26f,Color.white,new Vector3(0,180,0));
            Part("Cross street plate",r,0,3.51f,0,.085f,.37f,2.65f,green);
            Label(second,r,new Vector3(-.05f,3.52f,0),2.49f,.26f,Color.white,new Vector3(0,90,0));
            Label(second,r,new Vector3(.05f,3.52f,0),2.49f,.26f,Color.white,new Vector3(0,-90,0));
        }
        public void Signal(Vector3 p,float rot){
            var r=s.Group("Traffic signal",p);r.localEulerAngles=Vector3.up*rot;
            s.Part("Steel traffic post",PrimitiveType.Cylinder,new Vector3(0,2.3f,0),new Vector3(.16f,2.3f,.16f),metal,true,r);
            Part("Signal mast",r,1.40f,4.54f,0,2.85f,.10f,.12f,metal);
            Part("Signal housing",r,2.70f,4.1f,0,.36f,1.18f,.26f,metal);
            for(int i=0;i<3;i++){
                Color col=i==0?new Color(.22f,.035f,.025f):i==1?new Color(.30f,.17f,.04f):new Color(.12f,.85f,.26f);
                Glow("Signal lens",r,new Vector3(2.70f,4.51f-i*.41f,-.15f),new Vector3(.23f,.26f,.05f),col);
            }
        }
        public void Lamp(Vector3 p,int orientation){
            var r=s.Group("Downtown streetlight",p);r.localEulerAngles=Vector3.up*orientation;
            s.Part("Base",PrimitiveType.Cylinder,new Vector3(0,.13f,0),new Vector3(.36f,.13f,.36f),metal,true,r);
            s.Part("Post",PrimitiveType.Cylinder,new Vector3(0,2.43f,0),new Vector3(.14f,2.43f,.14f),metal,true,r);
            var arm=s.Box("Mast",new Vector3(.43f,4.82f,0),new Vector3(.99f,.13f,.15f),metal,false,r);arm.transform.localEulerAngles=new Vector3(0,0,8);
            Part("Lamp housing",r,.88f,4.84f,0,.70f,.16f,.31f,metal);
            Glow("Lamp diffuser",r,new Vector3(.88f,4.73f,0),new Vector3(.63f,.06f,.27f),gold);
        }
        public void Details(Vector3 p,float rotation){
            var r=s.Group("Street furniture",p);r.localEulerAngles=Vector3.up*rotation;
            Part("Bench seat",r,0,.48f,0,1.75f,.12f,.48f,new Color(.39f,.22f,.13f));
            Part("Bench back",r,0,.82f,.22f,1.75f,.42f,.09f,new Color(.39f,.22f,.13f));
            foreach(float x in new[]{-.69f,.69f})Part("Bench leg",r,x,.23f,0,.12f,.46f,.45f,metal,true);
            s.Part("Litter bin",PrimitiveType.Cylinder,new Vector3(1.52f,.49f,0),new Vector3(.51f,.49f,.51f),metal,true,r);
            Part("Planter base",r,-1.65f,.32f,0,.89f,.64f,.94f,cream,true);
            var shrub=new Color(.18f,.35f,.16f);
            s.Part("Planter shrub",PrimitiveType.Sphere,new Vector3(-1.65f,.87f,0),new Vector3(.83f,.75f,.84f),shrub,false,r);
        }
        public void Dispose(){foreach(var m in materials)if(m)UnityEngine.Object.Destroy(m);foreach(var t in textures)if(t)UnityEngine.Object.Destroy(t);}
    }
}
