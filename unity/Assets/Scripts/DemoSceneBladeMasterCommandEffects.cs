using System;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        enum BmCommandInk { None=-1, Slash, Rise, Thrust, Blast, Vortex, UppercutArc, Land }
        const int BmInkCell=64,BmInkFrames=8,BmInkKinds=(int)BmCommandInk.Land+1,BmCommandPoolSize=24;
        readonly Sprite[,] bmCommandInk=new Sprite[BmInkKinds,BmInkFrames];
        Texture2D bmCommandAtlas;
        sealed class BmCommandParticle {
            public EffectView view;public bool active;public BmCommandInk ink;
            public Vector2 origin,size;public float born,life,angle;public int facing;
        }
        readonly BmCommandParticle[] bmCommandParticles=new BmCommandParticle[BmCommandPoolSize];
        float bmCommandVisualAge,bmCommandLastClock=-1,bmCommandLastElapsed=-1;
        string bmCommandLastClip;int bmCommandLastFacing,bmCommandNextParticle;
        RoomDefinition bmCommandLastRoom;GameModel bmCommandLastGame;
        Vector2 bmCommandLastActor;
        internal int BladeMasterCommandFxEmissions {get;private set;}
        internal int BladeMasterCommandFxActive {get;private set;}
        internal int BladeMasterCommandFxPoolSize {get{return bmCommandParticles[0]==null?0:BmCommandPoolSize;}}

        // One point-sampled atlas and one fixed renderer pool serve every command.
        void EnsureBladeMasterCommandEffects(){
            EnsureBladeMasterSourceEffects();
            if(bmCommandAtlas)return;
            int width=BmInkCell*BmInkFrames,height=BmInkCell*BmInkKinds;
            var pixels=new Color32[width*height];
            for(int kind=0;kind<BmInkKinds;kind++)for(int frame=0;frame<BmInkFrames;frame++)
                for(int y=0;y<BmInkCell;y++)for(int x=0;x<BmInkCell;x++){
                    int tone=BmCommandPixel((BmCommandInk)kind,frame,x,y);
                    if(tone==0)continue;
                    uint color=BmCommandPalette((BmCommandInk)kind,tone);
                    byte opacity=(byte)(kind==(int)BmCommandInk.Vortex||frame<5?255:(8-frame)*64);
                    pixels[(kind*BmInkCell+y)*width+frame*BmInkCell+x]=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,opacity);
                }
            bmCommandAtlas=new Texture2D(width,height,TextureFormat.RGBA32,false){name="BM command pixel atlas",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            bmCommandAtlas.SetPixels32(pixels);bmCommandAtlas.Apply(false,false);
            for(int kind=0;kind<BmInkKinds;kind++)for(int frame=0;frame<BmInkFrames;frame++){
                var sprite=Sprite.Create(bmCommandAtlas,new Rect(frame*BmInkCell,kind*BmInkCell,BmInkCell,BmInkCell),new Vector2(.5f,.5f),1,0,SpriteMeshType.FullRect);
                sprite.name="BM "+((BmCommandInk)kind)+" "+frame;bmCommandInk[kind,frame]=sprite;
            }
            for(int i=0;i<BmCommandPoolSize;i++){
                var view=CreateEffect();view.root.name="BM pooled command ink "+i;view.root.SetActive(false);
                bmCommandParticles[i]=new BmCommandParticle{view=view};
            }
        }
        static uint BmCommandPalette(BmCommandInk kind,int tone){
            bool hot=kind==BmCommandInk.Blast;
            if(kind==BmCommandInk.Vortex)return tone==1?0x271634u:tone==2?0x7047a9u:tone==3?0xce9ef9u:0xf2eaffu;
            if(kind==BmCommandInk.Land)return tone==1?0x54434du:tone==2?0xb78f78u:tone==3?0xf5c47du:0xfff3d5u;
            if(hot)return tone==1?0x6f1422u:tone==2?0xe34b2bu:tone==3?0xffb65bu:0xfff4d4u;
            return tone==1?0x295374u:tone==2?0x60b8d2u:tone==3?0xcaf7f4u:0xfffce5u;
        }
        static int BmCommandPixel(BmCommandInk kind,int frame,int x,int y){
            int px=x-32,py=y-32;float t=frame/7f,r=Mathf.Sqrt(px*px+py*py),angle=Mathf.Atan2(py,px);
            float radius=13+frame*2.5f;
            int hash=(x*13+y*7+frame*5)%23;
            bool chip=frame>2&&Math.Abs(px)>12&&hash<2&&Math.Abs(py)<26&&(x+frame*3)%7<3;
            if(kind==BmCommandInk.Slash||kind==BmCommandInk.Rise){
                float outer=kind==BmCommandInk.Rise?28:26;
                float arc=kind==BmCommandInk.Rise?angle-Mathf.PI*.20f:angle;
                bool edge=r<outer&&r>outer-(8-frame*.7f)&&arc>-1.8f+t*.4f&&arc<1.7f-t*.65f&&px>-13;
                if(edge){if(r>outer-1.8f)return 4;if(r>outer-4)return 3;return 2;}
                if(frame<5&&r>outer-13&&r<outer-11&&px>0&&py<16)return 1;
                return chip?3:0;
            }
            if(kind==BmCommandInk.UppercutArc){
                // DashJumpComboZ1 sweeps the Nasod hand from below the hips to
                // above the shoulder. A single tapered ribbon follows that turn.
                float head=Mathf.Lerp(-1.32f,2.16f,t);
                float sweep=Mathf.Min(head+2.03f,2.25f);
                float behind=Mathf.Repeat(head-angle,2*Mathf.PI);
                if(behind>sweep)return 0;
                float along=behind/sweep;
                float thickness=6.3f*Mathf.Sin(Mathf.PI*along);
                float inward=26-r;
                if(inward<0||inward>thickness)return 0;
                return inward<1.6f?4:inward<3.4f?3:2;
            }
            if(kind==BmCommandInk.Thrust){
                float half=(29-px)*.27f+1;
                bool shaft=px>-27+frame&&px<30&&Math.Abs(py)<half;
                if(shaft)return Math.Abs(py)<half*.25f?4:Math.Abs(py)<half*.6f?3:2;
                if(px<18&&px>-25&&Math.Abs(py)<18&&((py+32)%9==0)&&hash>7)return 1;
                return chip?3:0;
            }
            if(kind==BmCommandInk.Blast){
                float spikes=18+6*Mathf.Cos(angle*7+frame*.4f),limit=spikes*(.65f+t*.65f);
                if(r<limit&&r>Math.Max(0,(frame-2)*3)){if(r<limit*.45f)return 4;if(r<limit*.75f)return 3;return 2;}
                if(frame>3&&Math.Abs(px)+Math.Abs(py)<47&&hash<3&&((x/3+y/3)%3==0))return 1;
                return 0;
            }
            if(kind==BmCommandInk.Vortex){
                if(r<7+frame*.3f)return r<4?1:2;
                float spiral=Mathf.Repeat(angle*2+r*.30f-frame*(Mathf.PI*2/BmInkFrames),Mathf.PI*2);
                if(r>8&&r<29&&spiral<1.12f)return spiral<.22f?4:spiral<.65f?3:2;
                if(r>27&&r<30&&hash>7&&((x+y)/4)%3==0)return 2;
                return 0;
            }
            // Low landing fan: stones, expanding broken rim and central flare.
            float groundR=Mathf.Sqrt(px*px+py*py*5);
            if(py>-10&&py<13&&groundR>radius-3&&groundR<radius+1)return frame<4?3:2;
            if(frame<4&&Math.Abs(px)<(4-frame*.6f)&&py>-7&&py<24-frame*3)return 4;
            if(py>-6&&py<20&&hash<3&&Math.Abs(px)>8&&Math.Abs(px)<25+frame&&((x/2+y/2)%3==0))return 2;
            return 0;
        }
        static BmCommandInk BladeMasterCommandInk(string clip){
            switch(clip){
                case "bm-z1":case "bm-z2":case "bm-z3":case "bm-xz":case "bm-xzz":case "bm-dash-z2":case "bm-air-z":case "bm-dash-air-z2":return BmCommandInk.Slash;
                case "bm-z4":case "bm-zzz-up-z":case "bm-xzzz":case "bm-xxz":case "bm-xxzzz":case "bm-dash-z3":return BmCommandInk.Rise;
                case "bm-xxzz":return BmCommandInk.Slash;
                case "bm-dash-z1":return BmCommandInk.Thrust;
                case "bm-zzx":case "bm-zzxx":case "bm-x1":case "bm-x2":case "bm-dash-x1":case "bm-air-x":return BmCommandInk.None;
                case "bm-dash-air-z1":return BmCommandInk.UppercutArc;
                case "bm-x3":case "bm-vortex-end":case "bm-dash-air-x1":return BmCommandInk.Blast;
                case "bm-zzzx":return BmCommandInk.Vortex;
                case "bm-zzzxz":return BmCommandInk.Slash;
                case "bm-dash-air-z3":return BmCommandInk.None;
                case "bm-dash-air-z4":return BmCommandInk.None;
                case "bm-dive-land":case "bm-wave-land":return BmCommandInk.Land;
                case "bm-dash-air-xz":return BmCommandInk.Slash;
                default:throw new ArgumentException("Unaudited BM command effect: "+clip);
            }
        }
        void EmitBladeMasterCommandInk(AnimationData clip,float clock,Vector2 actor,int facing,int window){
            if(clip.frames==null||clip.frames.Length==0)return;
            var ink=BladeMasterCommandInk(clip.id);var frame=clip.frames[Mathf.Clamp(Mathf.FloorToInt(clock*clip.fps),0,clip.frames.Length-1)];var geometry=frame.attackGeometry;
            if(geometry==null)return;
            bool hand=ink==BmCommandInk.UppercutArc||ink==BmCommandInk.Blast;
            var a=hand?geometry.leftHandStart:geometry.weaponBase;var b=hand?geometry.leftHandEnd:geometry.weaponAttackEnd;
            if(a==null||b==null)return;
            Vector2 tip=new Vector2(b[0]*facing,b[1]),basePoint=new Vector2(a[0]*facing,a[1]);
            Vector2 center=actor+(basePoint+tip)*.5f,size=new Vector2(hand?43:74,hand?46:66);float angle=0;
            if(ink==BmCommandInk.Thrust){
                Vector2 blade=new Vector2(b[0]-a[0],b[1]-a[1]);
                float reach=Mathf.Clamp(blade.magnitude,28,64);
                center=actor+basePoint+(tip-basePoint)*.68f;
                angle=Mathf.Atan2(blade.y,blade.x)*Mathf.Rad2Deg;
                size=new Vector2(reach,reach*.36f);
            }
            if(ink==BmCommandInk.Rise){size=new Vector2(70,80);center=actor+new Vector2(facing*28,37);}
            if(ink==BmCommandInk.Blast){size=new Vector2(68,66);center=actor+tip+new Vector2(facing*12,0);}
            if(ink==BmCommandInk.Vortex){size=new Vector2(84,66);center=actor+new Vector2(facing*35,28);}
            if(ink==BmCommandInk.UppercutArc){size=new Vector2(86,73);center=new Vector2(facing*4,26);}
            if(ink==BmCommandInk.Land){size=new Vector2(100,40);center=actor+new Vector2(facing*22,8);}
            if(ink==BmCommandInk.Slash||ink==BmCommandInk.Rise){
                // The crescent follows the actual blade sweep. The former
                // fixed +/-15 degree fan stayed on screen after the sword
                // moved behind the actor, reading as a disconnected sticker.
                Vector2 nativeDirection=new Vector2(b[0]-a[0],b[1]-a[1]);float reach=Mathf.Clamp(nativeDirection.magnitude,28,64);
                angle=Mathf.Atan2(nativeDirection.y,nativeDirection.x)*Mathf.Rad2Deg;
                center=actor+basePoint+(tip-basePoint)*.42f;size=new Vector2(reach*1.15f,reach*1.08f);
            }
            var particle=bmCommandParticles[bmCommandNextParticle++%BmCommandPoolSize];particle.active=true;particle.ink=ink;particle.origin=center;particle.size=size;particle.facing=facing;particle.angle=angle*facing;
            particle.born=ink==BmCommandInk.UppercutArc?clock:bmCommandVisualAge;particle.life=ink==BmCommandInk.Vortex?.34f:ink==BmCommandInk.Blast||ink==BmCommandInk.Land?.28f:ink==BmCommandInk.Slash||ink==BmCommandInk.Rise?.10f:.16f;
            particle.view.root.SetActive(true);BladeMasterCommandFxEmissions++;
        }
        void ResetBladeMasterCommandEffects(){
            if(bmCommandParticles[0]!=null)foreach(var p in bmCommandParticles){p.active=false;p.view.root.SetActive(false);}
            bmCommandLastClip=null;bmCommandLastClock=-1;BladeMasterCommandFxActive=0;
        }
        void RenderBladeMasterCommands(){
            if(game==null)return;
            if(!game.IsBladeMaster){if(bmCommandLastClip!=null||BladeMasterCommandFxActive>0)ResetBladeMasterCommandEffects();return;}
            EnsureBladeMasterCommandEffects();
            if(bmCommandLastGame!=game||bmCommandLastRoom!=game.CurrentRoom||game.elapsed+.001f<bmCommandLastElapsed||game.player.hp<=0||(RenderPlayerPosition-bmCommandLastActor).sqrMagnitude>200*200)ResetBladeMasterCommandEffects();
            bmCommandLastGame=game;bmCommandLastRoom=game.CurrentRoom;bmCommandLastElapsed=game.elapsed;
            bmCommandVisualAge+=trailFrameDelta;
            string clipId=game.player.clip;float clock=RenderPlayerClock;int facing=game.player.facing;Vector2 actor=RenderPlayerPosition;
            bool newAction=clipId!=bmCommandLastClip||clock+.001f<bmCommandLastClock||facing!=bmCommandLastFacing;
            if(!game.paused&&game.player.hp>0&&game.ActiveSkillId==""&&libraries.TryGetValue(ActiveHeroArt.id,out var lib)&&lib.clips.TryGetValue(clipId,out var clip)&&clipId.StartsWith("bm-",StringComparison.Ordinal)){
                var timing=game.GetActionTiming(clipId);
                float from=newAction?-1:bmCommandLastClock;
                bool modelFlurry=clipId=="bm-xxzz"||clipId=="bm-xxzzz";
                for(int index=0;timing!=null&&!modelFlurry&&index<timing.hitWindows.Count;index++){
                    var window=timing.hitWindows[index];var ink=BladeMasterCommandInk(clipId);
                    if(ink==BmCommandInk.None)continue; // Bare-hand attacks use the normal on-contact impact.
                    float step=ink==BmCommandInk.Slash||ink==BmCommandInk.Rise?1f/30:window.repeatInterval>0?Mathf.Max(.10f,window.repeatInterval):10;
                    // Jump directly to newly crossed events even for a held dive
                    // window. Work per frame depends on dt, not window length.
                    float first=window.start+Mathf.Max(0,Mathf.Floor((from-window.start+.00001f)/step)+1)*step;
                    for(float at=first;at<=Mathf.Min(window.end,clock)+.00001f;at+=step)
                        EmitBladeMasterCommandInk(clip,at,actor,facing,index);
                }
                // Independent Nasod bursts and waves are rendered from actual
                // model Effect instances. A clip clock alone cannot prove that
                // its MP-gated projectile was emitted, and duplicated its burst.
            }
            bmCommandLastClip=clipId;bmCommandLastClock=clock;bmCommandLastFacing=facing;bmCommandLastActor=actor;BladeMasterCommandFxActive=0;
            foreach(var p in bmCommandParticles){if(!p.active)continue;bool handTrace=p.ink==BmCommandInk.UppercutArc;
                float age=handTrace?(clipId=="bm-dash-air-z1"&&facing==p.facing?clock-p.born:p.life):bmCommandVisualAge-p.born;
                if(age<0||age>=p.life||game.player.hp<=0){p.active=false;p.view.root.SetActive(false);continue;}
                int frame=Mathf.Min(7,(int)(age/p.life*8));var v=p.view;v.sprite.sprite=bmCommandInk[(int)p.ink,frame];v.sprite.enabled=true;v.sprite.flipX=p.facing<0;
                // The world-space blade ribbon carries sword movement. This
                // short pixel accent must not mask the actual wrist/blade path.
                v.sprite.color=new Color(1,1,1,p.ink==BmCommandInk.Slash||p.ink==BmCommandInk.Rise?.22f:1);v.sprite.sortingOrder=heroView.sortingOrder+3;
                v.root.transform.localPosition=handTrace?actor+p.origin:p.origin;v.root.transform.localScale=new Vector3(p.size.x/BmInkCell,p.size.y/BmInkCell,1);v.root.transform.localRotation=Quaternion.Euler(0,0,p.angle);BladeMasterCommandFxActive++;
            }
        }
    }
}
