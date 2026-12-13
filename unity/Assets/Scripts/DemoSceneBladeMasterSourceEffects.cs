using System;
using UnityEngine;
namespace ElswordPixel {
    public sealed partial class DemoScene {
        bool BmPart(EffectView view,int slot,string id,float age,Vector2 origin,int facing,int layer,float rotation=0,float scale=1,bool loop=false,float intensity=1,float aspectY=1){
            bool found=NativePart(view,slot,id,age,origin,facing,layer,loop,rotation,scale,scale*aspectY);
            if(!found)throw new InvalidOperationException("Missing BM effect component: "+id);
            if(skillComponentViews.TryGetValue(view,out var list)&&slot<list.Count&&list[slot].enabled){var renderer=list[slot];
                if(!doubleOriginalMaterials.ContainsKey(renderer))doubleOriginalMaterials.Add(renderer,renderer.sharedMaterial);
                renderer.sharedMaterial=bmSourceMaterials[id];
                renderer.color=new Color(intensity,intensity,intensity,1);
                BindSkillSpriteTexture(renderer);
            }
            return true;
        }
        // Source components retain their own asymmetric origin and animated
        // silhouette. Damage-box dimensions are never used to squash a mesh.
        bool RenderBladeMasterSourceEffect(EffectView view,Effect e,Vector2 center,int facing){
            if(!bmSourceEffectsReady)return false;
            float age=RenderedEffectAge(e);int front=heroView.sortingOrder+2,back=heroView.sortingOrder-1;
            Vector2 torso=center-new Vector2(facing*42,0),feet=new Vector2(center.x,center.y-28);
            switch(e.type){
                case "bm-command-dive-ready":
                    DrawBmSkillInk(view,0,BmSkillInk.Ready,age/e.lifetime,center+new Vector2(facing*7,2),facing,front,.68f);return true;
                case "bm-command-dive-echo":{
                    var hero=libraries[ActiveHeroArt.id];const string dive="bm-dash-air-z3";
                    var pose=hero.frames.At(dive,Mathf.FloorToInt(e.phase*.001f*hero.clips[dive].fps),out _);
                    Vector2 poseCenter=center;
                    if(spriteOffsets.TryGetValue(pose,out var offset))poseCenter+=new Vector2(offset.x*facing,offset.y);
                    MinorPart(view,0,pose,poseCenter,heroView.transform.localScale,new Color(.48f,.66f,1,.46f*(1-age/e.lifetime)),facing,0,back);
                    Vector2 step=new Vector2(e.offsetX,e.offsetY);
                    if(step.sqrMagnitude>=36){
                        // The ribbon follows the travelled segment up to the
                        // landing point, including slopes and low ceilings.
                        float angle=(Mathf.Atan2(step.y,step.x*facing)*Mathf.Rad2Deg+16)*facing;
                        DrawBmSkillInk(view,1,BmSkillInk.Dive,age/e.lifetime,center+Vector2.up*24+step*.5f,facing,front,
                            Mathf.Clamp((step.magnitude+19)/112,.27f,1.15f),angle);
                    }
                    return true;
                }
                case "bm-command-dive-slicer":
                    DrawBmSkillInk(view,0,BmSkillInk.Dive,age/e.lifetime,center,facing,front,.72f,16*facing);
                    return true;
                case "bm-command-dive-cross":
                    DrawBmSkillInk(view,0,BmSkillInk.Cross,age/e.lifetime,center,facing,front+1,.75f);return true;
                case "bm-command-dive-hit":
                    DrawBmSkillInk(view,0,BmSkillInk.Hit,age/e.lifetime,center,facing,front+2,.76f);return true;
                case "bm-command-air-wave":{
                    // The source attaches a narrow Pro01/02/01D crescent to
                    // one travelling dummy. Its local origin is at the nose.
                    float tilt=GameModel.BladeMasterAirWaveAngle*facing;
                    Vector2 nose=center+RotateSkillOffset(new Vector2(19*facing,0),tilt);
                    float phase=Mathf.Clamp01(age/e.lifetime);
                    float waveClock=Mathf.Lerp(.035f,.25f,phase);
                    BmPart(view,0,"bm-wave-shadow",waveClock,nose,facing,back,tilt,.20f,false,1,.70f);
                    BmPart(view,1,"bm-wave-front",waveClock,nose,facing,front,tilt,.20f,false,1,.70f);
                    BmPart(view,2,"bm-wave-core",waveClock*.68f,nose,facing,front+1,tilt,.20f,false,1,.70f);
                    return true;
                }
                case "bm-shockwave-divider":case "bm-shockwave-cutter":{
                    float angle=e.type=="bm-shockwave-divider"?30*facing:0;
                    Vector2 tip=center+new Vector2(facing*40,0);
                    BmPart(view,0,"bm-wave-shadow",age,tip,facing,back,angle,.55f,true);
                    BmPart(view,1,"bm-wave-front",age,tip,facing,front,angle,.55f,true);
                    BmPart(view,2,"bm-wave-core",age,tip,facing,front+1,angle,.55f,true);return true;
                }
                case "bm-berserker-blade":
                    BmPart(view,0,e.phase==0?"bm-berserk-1":e.phase==1?"bm-berserk-2":"bm-berserk-3",age,torso,facing,front);
                    if(e.phase==2)BmPart(view,1,"bm-berserk-end",age,torso,facing,front+1);return true;
                case "bm-bloody-accel":
                    BmPart(view,0,"bm-bloody-1",age,center,facing,front);
                    BmPart(view,1,"bm-bloody-3",age,center,facing,front);
                    BmPart(view,2,"bm-bloody-4",age,center,facing,front+1);
                    BmPart(view,3,"bm-bloody-5",age,center,facing,front+1);
                    BmPart(view,4,"bm-bloody-6",age,center,facing,front+2);
                    BmPart(view,5,"bm-bloody-7",age,center,facing,front+2);return true;
                case "bm-giga-drive":
                    BmPart(view,0,"bm-giga-smoke",age,feet,facing,back,0,.65f,false,.22f);
                    if(age<.75f)DrawBmSkillInk(view,1,BmSkillInk.Drive,age/.75f,feet+Vector2.up*23,facing,front,1.42f);
                    return true;
                case "bm-finishing-slash":case "bm-hypersonic-stab":
                    DrawBmDashInk(view,e,center,facing,front,age);return true;
                case "bm-flame-sword":{
                    if(e.phase==0)DrawBmSkillInk(view,0,BmSkillInk.FlameCut,age/e.lifetime,center,facing,front,.92f);
                    else{
                        // The second event is a stationary ground fire area.
                        float fade=Mathf.Clamp01((e.lifetime-age)/.18f);
                        DrawBmSkillInk(view,0,BmSkillInk.Hearth,Mathf.Repeat(age*2.65f,1),center-Vector2.up*14,facing,front,.97f,0,fade);
                    }
                    return true;
                }
                case "bm-extreme-blade":
                    DrawExtremeBlade(view,e,center,facing,front,age);return true;
                case "bm-cut-tendon":
                    BmPart(view,0,"bm-swing-1",age,torso,facing,front,0,1.1f);BmPart(view,1,"bm-swing-2",age,torso,facing,front+1);return true;
                case "bm-fatal-wound":
                    BmPart(view,0,"bm-fatal-cut",age,center-new Vector2(facing*10,0),facing,front);return true;
                case "bm-armor-crash":
                    BmPart(view,0,"bm-armor-hit",ContactInkAge(age,2),center,facing,front);return true;
                case "bm-maximum-cannon":
                    BmPart(view,0,"bm-maximum-core",age,center,facing,front,0,.42f,true);
                    BmPart(view,1,"bm-maximum-flame",age+.04f,center,facing,front+1,0,.42f,true);
                    BmPart(view,2,"bm-maximum-ring",age,center,facing,front+2,0,.55f,true);return true;
                case "bm-cannon-blade":case "bm-seven-burst":
                    if(e.type=="bm-seven-burst"&&e.phase>0){
                        DrawBmSkillInk(view,0,BmSkillInk.Explosion,age/e.lifetime,center,facing,front+1,.95f,(e.phase*43%90)*facing);return true;
                    }
                    BmPart(view,0,"bm-cannon-smoke",age,center-new Vector2(facing*15,0),facing,back,0,.47f,true,.38f);
                    DrawBmSkillInk(view,1,BmSkillInk.Cannon,Mathf.Repeat(age*2.8f,1),center,facing,front,.99f);return true;
                case "bm-power-assault":
                    BmPart(view,0,"bm-assault-1",age,center,facing,front);
                    BmPart(view,1,"bm-assault-2",age,center,facing,front+1);
                    BmPart(view,2,"bm-assault-3",age,center,facing,front+2);return true;
                case "bm-wolf-fang":
                    if(e.phase==0)return false;
                    BmPart(view,0,e.phase==1?"bm-wolf-right":"bm-wolf-left",ContactInkAge(age,3),center,facing,front);return true;
                case "bm-sonic-slash":
                    if(e.phase<14)return false;
                    BmPart(view,0,"bm-sonic-finish",age,torso,facing,front);return true;
                default:return false;
            }
        }
        void DrawExtremeBlade(EffectView view,Effect e,Vector2 center,int facing,int front,float age){
            float t=Mathf.Clamp01(age/e.lifetime);
            if(e.phase==0){
                DrawBmSkillInk(view,0,BmSkillInk.Ready,t,center,facing,front,1.35f);
                float charge=Mathf.Clamp01((t-.1f)*2)*(1-t);
                MinorPart(view,1,bmRingInk,center,Vector2.one*(1.5f-t),C(0x7dbeff,charge),facing,0,front-3);
                if(t>.7f)DrawBmSkillInk(view,2,BmSkillInk.Rush,(t-.7f)/.3f,center-Vector2.right*facing*38,facing,front,1.45f);
                return;
            }
            if(e.phase==1){
                // A single vortex persists underneath the staggered sword cuts.
                // Sample all trails from one clock, independent of target count.
                EnsureBladeMasterCommandEffects();
                float growth=Mathf.Clamp01(Mathf.Min(age/.12f,(e.lifetime-age)/.14f));
                float size=.27f+.73f*growth;
                var spiral=bmCommandInk[(int)BmCommandInk.Vortex,Mathf.FloorToInt(age*20)%BmInkFrames];
                // Keep the dark core above the scene dimmer but behind damage
                // numbers and impact sparks, including during the cut-in.
                MinorPart(view,0,bmCoreInk,center,Vector2.one*(size*1.55f),C(0x0b0824,.71f*growth),facing,0,40);
                MinorPart(view,1,spiral,center,Vector2.one*(size*2.65f),C(0x97c8ff,.87f*growth),facing,0,41);
                MinorPart(view,2,bmRingInk,center,new Vector2(1.9f,.53f)*size,C(0x6482f3,.78f*growth),facing,(-21+age*103)*facing,42);
                int pulse=Mathf.FloorToInt(age/GameModel.ExtremeBladeInterval);
                for(int i=0;i<3;i++){
                    int n=pulse-i;
                    if(n<0)break;
                    float phase=(age-n*GameModel.ExtremeBladeInterval)/.21f;
                    float angle=((n*71+18)%158-79)*facing;
                    Vector2 pivot=center+new Vector2(((n*17)%27)-13,((n*23)%35)-17);
                    DrawBmSkillInk(view,i+3,i==0?BmSkillInk.HyperCut:BmSkillInk.Cut,phase,pivot,facing,46,1.54f,angle,1-i*.22f);
                }
                return;
            }
            if(e.phase==3){
                // The final wind-up overlaps the last half second of suction.
                float scale=.8f*(1-t)+.12f;
                MinorPart(view,0,bmBurstInk,center,Vector2.one*scale,C(0xc5f2ff,t),facing,45,front+2);
                MinorPart(view,1,bmStreakInk,center,new Vector2(2.3f*t,.4f*t),C(0xddf6ff,t),facing,-63*facing,front+2);
                return;
            }
            DrawBmSkillInk(view,0,BmSkillInk.Finale,t,center,facing,front+1,1.96f,-62*facing);
            DrawBmSkillInk(view,1,BmSkillInk.Cross,t,center,facing,front+2,1.38f,24*facing);
            var foot=center-Vector2.up*58;
            MinorPart(view,2,bmRingInk,foot,new Vector2(.4f+2*t,.1f+.44f*t),C(0x88c7ff,1-t),facing,0,front-1);
        }
    }
}
