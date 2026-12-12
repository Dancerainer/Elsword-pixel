using System;
using System.IO;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        Sprite bmCutInk,bmWaveInk,bmCoreInk,bmBurstInk,bmRingInk,bmStreakInk;
        [Serializable] sealed class BmEffectLibraries {public SpriteLibraryData[] libraries;public BmEffectBlend[] blends;}
        [Serializable] sealed class BmEffectBlend {public string id,source,destination;}
        readonly System.Collections.Generic.Dictionary<string,Material> bmSourceMaterials=new System.Collections.Generic.Dictionary<string,Material>();
        bool bmSourceEffectsReady;
        void EnsureBladeMasterSourceEffects(){
            if(bmSourceEffectsReady)return;
            var asset=Resources.Load<TextAsset>(BladeMasterResourceRoot+"effects/library");string json=asset?asset.text:null;
            if(json==null&&!Application.isMobilePlatform){string p=Path.Combine(Application.streamingAssetsPath,"blade-master/effects/library.json");if(File.Exists(p))json=File.ReadAllText(p);}
            if(string.IsNullOrEmpty(json))throw new InvalidOperationException("Missing Blade Master source effect library.");
            var source=JsonUtility.FromJson<BmEffectLibraries>(json);
            if(source==null||source.libraries==null||source.libraries.Length<37)throw new InvalidOperationException("Incomplete Blade Master source effect library.");
            foreach(var library in source.libraries){
                if(library==null||library.clips==null||library.clips.Length==0||library.clips[0].frames==null||library.clips[0].frames.Length==0)throw new InvalidOperationException("Empty Blade Master source effect component.");
                if(!libraries.ContainsKey(library.id))MakeLibrary(library,false);
            }
            var shader=Resources.Load<Shader>("Pixel/Shaders/NativeSkillSprite");
            if(!shader||source.blends==null)throw new InvalidOperationException("Missing Blade Master effect blend declarations.");
            foreach(var blend in source.blends){var material=new Material(shader){name="BM source blend "+blend.id};material.SetInt("_SrcBlend",BmBlendFactor(blend.source));material.SetInt("_DstBlend",BmBlendFactor(blend.destination));bmSourceMaterials.Add(blend.id,material);}
            EnsureBladeMasterSkillInk();bmSourceEffectsReady=true;
        }
        static int BmBlendFactor(string factor){switch(factor){case "D3DBLEND_ZERO":return 0;case "D3DBLEND_ONE":return 1;case "D3DBLEND_SRCCOLOR":return 3;case "D3DBLEND_INVSRCCOLOR":return 6;case "D3DBLEND_SRCALPHA":return 5;case "D3DBLEND_INVSRCALPHA":return 10;case "D3DBLEND_DESTALPHA":return 7;case "D3DBLEND_INVDESTALPHA":return 8;default:throw new InvalidOperationException("Unsupported BM effect blend: "+factor);}}

        void EnsureBladeMasterEffects(){
            EnsureBladeMasterSourceEffects();
            if(bmCutInk)return;
            // Integer cells keep these effects sharp under the same point sampler as the actors.
            bmCutInk=MakeShape("BM crescent",(x,y)=>{
                float px=(x/2*2-50)/48f,py=(y/2*2-50)/48f;
                float outer=px*px+py*py,inner=(px+.31f)*(px+.31f)+py*py;
                return outer<1&&inner>.82f&&px>-.35f;
            },100,100);
            bmWaveInk=MakeShape("BM shockwave",(x,y)=>{
                int px=x/2*2,py=y/2*2;
                float half=(1-px/100f)*32+3;
                return Math.Abs(py-50)<half&&px>5&&((px+py)/6%5!=0||Math.Abs(py-50)<half*.55f);
            },100,100);
            bmCoreInk=MakeShape("BM Nasod core",(x,y)=>{
                int px=x/2*2-50,py=y/2*2-50;
                return px*px+py*py<1800&&Math.Abs(px)+Math.Abs(py)<58;
            },100,100);
            bmBurstInk=MakeShape("BM blade impact",(x,y)=>{
                int px=Math.Abs(x/2*2-50),py=Math.Abs(y/2*2-50);
                return px+py<26||(px<7&&py<46)||(py<6&&px<47)||(Math.Abs(px-py)<4&&px<33);
            },100,100);
            bmRingInk=MakeShape("BM acceleration ring",(x,y)=>{
                int px=x/2*2-50,py=y/2*2-50,r=px*px+py*py;
                return r>1750&&r<2260&&(Math.Abs(px)>9||Math.Abs(py)>25);
            },100,100);
            bmStreakInk=MakeShape("BM sword streak",(x,y)=>{
                int px=x/2*2,py=y/2*2;
                return Math.Abs(py-50)<Math.Max(2,12-Math.Abs(px-50)/5)&&px>3&&px<97;
            },100,100);
        }

        bool RenderBladeMasterEffect(EffectView view,Effect effect){
            if(effect.type==null||!effect.type.StartsWith("bm-",StringComparison.Ordinal))return false;
            EnsureBladeMasterEffects();view.sprite.enabled=false;
            float t=Mathf.Clamp01(RenderedEffectAge(effect)/Mathf.Max(.001f,effect.lifetime));
            float alpha=Mathf.Clamp01((1-t)*2.8f);
            int facing=effect.followPlayer?game.player.facing:effect.facing;
            Vector2 center=SkillEffectOrigin(effect);
            Vector2 size=new Vector2(Mathf.Max(.08f,effect.scaleX),Mathf.Max(.08f,effect.scaleY));
            if(RenderBladeMasterSourceEffect(view,effect,center,facing))return true;
            bool cannon=effect.type=="bm-maximum-cannon"||effect.type=="bm-cannon-blade"||effect.type=="bm-seven-burst";
            bool wave=effect.type=="bm-shockwave-divider"||effect.type=="bm-shockwave-cutter";
            bool buff=effect.type=="bm-bloody-accel"||effect.type=="bm-giga-drive";
            bool flame=effect.type=="bm-flame-sword"||effect.type=="bm-power-assault";
            if(effect.type=="bm-sonic-slash"||effect.type=="bm-command-flurry"){
                // Sonic Slash and the XXZ flurry use the same alternating sword
                // strokes. The combo uses its own contact times and smaller reach.
                if(effect.phase==14){
                    BmPart(view,0,"bm-sonic-finish",RenderedEffectAge(effect),center-new Vector2(facing*34,0),facing,heroView.sortingOrder+2,0,.76f);
                }else{
                    EnsureBladeMasterCommandEffects();
                    var stroke=bmCommandInk[(int)BmCommandInk.Slash,Mathf.Min(7,(int)(t*8))];
                    float angle=(effect.phase%2==0?-19:21)*facing;
                    MinorPart(view,0,stroke,center,size*(100f/BmInkCell),C(0xffffff,alpha),facing,angle,heroView.sortingOrder+2);
                }
                return true;
            }
            if(effect.type=="bm-command-vortex"){
                EnsureBladeMasterCommandEffects();
                float age=RenderedEffectAge(effect);
                var spiral=bmCommandInk[(int)BmCommandInk.Vortex,Mathf.FloorToInt(age*18)%BmInkFrames];
                MinorPart(view,0,spiral,center,size*(100f/BmInkCell),C(0xffffff,.78f),facing,0,heroView.sortingOrder+2);
                return true;
            }
            if(effect.type.StartsWith("bm-command-",StringComparison.Ordinal)){
                EnsureBladeMasterCommandEffects();
                var ink=effect.type=="bm-command-shock"||effect.type=="bm-command-dive"?BmCommandInk.Land:BmCommandInk.Blast;
                var sprite=bmCommandInk[(int)ink,Mathf.Min(7,(int)(t*8))];
                MinorPart(view,0,sprite,center,size*(100f/BmInkCell),C(0xffffff,alpha*.78f),facing,0,heroView.sortingOrder+2);
                return true;
            }
            uint outer=cannon||flame?0xe25824u:buff&&effect.type=="bm-bloody-accel"?0x981c40u:0x155ca8u;
            uint light=cannon||flame?0xffc36du:buff&&effect.type=="bm-bloody-accel"?0xff4268u:0x85eaffu;
            if(buff){
                float growth=.75f+t*.5f;
                MinorPart(view,0,bmRingInk,center,size*growth,C(outer,alpha*.66f),facing,0,42);
                MinorPart(view,1,bmRingInk,center,size*(growth*.83f),C(light,alpha*.8f),facing,0,44);
                for(int i=0;i<3;i++){
                    float angle=(i*120+t*130)*Mathf.Deg2Rad;
                    Vector2 mote=center+new Vector2(Mathf.Cos(angle)*size.x*39,Mathf.Sin(angle)*size.y*39);
                    MinorPart(view,i+2,bmBurstInk,mote,Vector2.one*.1f,C(0xffefdb,alpha),1,0,46);
                }
                return true;
            }
            if(effect.type=="bm-shadow-step"){
                if(effect.phase>0){
                    EnsureBladeMasterCommandEffects();
                    var thrust=bmCommandInk[(int)BmCommandInk.Thrust,Mathf.Min(7,(int)(t*8))];
                    MinorPart(view,0,thrust,center,size*(100f/BmInkCell),C(0xffffff,alpha),facing,0,heroView.sortingOrder+2);
                    MinorPart(view,1,bmBurstInk,center+new Vector2(facing*size.x*34,0),Vector2.one*.17f,C(0xe6fcff,alpha),facing,0,heroView.sortingOrder+3);
                    return true;
                }
                for(int i=0;i<3;i++)MinorPart(view,i,bmStreakInk,center+new Vector2(-facing*i*8,(i-1)*9),
                    new Vector2(size.x*(1-i*.16f),.4f),C(i==0?0xe6faffu:0x4b899fu,alpha*(.75f-i*.18f)),facing,0,42);
                return true;
            }
            Sprite shape=cannon?bmCoreInk:wave?bmWaveInk:bmCutInk;
            float angleZ=0;
            if(!cannon&&!wave)angleZ=(effect.phase%2==0?-32:30)*facing;
            // Model effects carry the actual collision bounds. Keep their full-size outer edge.
            MinorPart(view,0,shape,center,size,C(outer,alpha*.7f),facing,angleZ,43);
            MinorPart(view,1,shape,center+new Vector2(facing*1.5f,0),size*.84f,C(light,alpha*.95f),facing,angleZ,44);
            MinorPart(view,2,shape,center+new Vector2(facing*2.5f,0),new Vector2(size.x*.68f,size.y*(cannon?.68f:.45f)),C(0xf5fff4,alpha),facing,angleZ,45);
            if(cannon){
                MinorPart(view,3,bmBurstInk,center,size*(.58f+t*.3f),C(0xfff2bd,alpha),facing,effect.phase*19,46);
                MinorPart(view,4,bmRingInk,center,size*(.9f+t*.22f),C(0xff9f55,alpha*.65f),facing,0,42);
            }else{
                Vector2 edge=center+new Vector2(facing*size.x*30,size.y*8);
                MinorPart(view,3,bmBurstInk,edge,Vector2.one*(.10f+Mathf.Min(size.x,size.y)*.15f),C(0xf1ffff,alpha*.8f),facing,angleZ,46);
                if(effect.type=="bm-hypersonic-stab"||effect.type=="bm-extreme-blade"||effect.type=="bm-wolf-fang")
                    MinorPart(view,4,bmStreakInk,center,new Vector2(size.x*1.12f,.55f),C(0xcefcff,alpha*.75f),facing,0,46);
            }
            return true;
        }
    }
}
