using System;
using System.Collections.Generic;

namespace ElswordPixel {
    public sealed partial class GameModel {
        int bmFlurryPresses,bmFlurryLoops,bmVortexCuts;
        bool bmRiseQueued,bmVortexQueued,bmRiseLifted,bmBranchTransition,bmDiveFinisher;
        float bmUpUntil,bmVortexX,bmVortexY,bmVortexLife,bmVortexNextHit;
        int bmVortexFacing,bmVortexHeldDirection;
        Effect bmVortexVisual;
        readonly HashSet<Enemy> bmVortexVictims=new HashSet<Enemy>();
        public int BladeMasterFlurryLoops {get{return bmFlurryLoops;}}
        public int BladeMasterVortexCuts {get{return bmVortexCuts;}}
        float BladeMasterSourceClock {get{return player.clock*(actionTiming!=null&&actionTiming.command!=null?Math.Max(.01f,actionTiming.command.animationSpeed):1);}}

        string BladeMasterLocomotionPose(Input input){
            if(!Grounded(player))return fastFall==FastFallPhase.Descending?"jump-fall":jumpTakeoff>0?"jump-start":airborneDash?"dash-jump":player.vy>0?"jump-rise":"jump-fall";
            return Finite(input.move)&&Math.Abs(input.move)>.001f?(input.dash?"run":"walk"):"idle";
        }
        float BladeMasterContinuousRoot(CommandCalibration command,float clock,float rawRoot){
            if(!IsBladeMaster||actionCommand==null||actionCommand.clip!="bm-dash-air-z4")return rawRoot;
            // Pixel adaptation of an unblended native root sample: this recovery
            // contains a 70px jump over 33ms. Keep its endpoints and total travel,
            // but distribute that displacement over the non-damaging recovery.
            // Native speed events, hit windows and cancellation times stay intact.
            float start=.233333333f/Math.Max(.01f,command.animationSpeed),end=command.endAt;
            if(clock<=start||end<=start)return rawRoot;
            float from=SampleMotionRoot(command,start),to=SampleMotionRoot(command,end);
            float phase=Clamp((clock-start)/(end-start),0,1);phase=phase*phase*(3-2*phase);
            return from+(to-from)*phase;
        }

        void ConfigureBladeMasterCommandBranches(){
            // These native recovery poses are internal states, not selectable attacks.
            clipTimings["bm-dive-land"]=new ClipTiming{duration=1,fps=60,hitStart=1,hitEnd=1,command=new CommandCalibration{
                sourceState="RSI_SOUL_TAKER_DASH_JUMP_COMBO_ZZZ_Landing",animationSpeed=1,endAt=1,passiveX=0,passiveY=0,walkCancel=.2f,dashCancel=.2f,skillCancel=.01f}};
            clipTimings["bm-wave-land"]=new ClipTiming{duration=.7666667f/1.1f,fps=60,hitStart=1,hitEnd=1,command=new CommandCalibration{
                sourceState="RBM_DASH_JUMP_COMBO_XZ_Landing",animationSpeed=1.1f,endAt=.69f/1.1f,walkCancel=.2f/1.1f,dashCancel=.2f/1.1f,skillCancel=.01f/1.1f}};
            // This callback loops the complete animation, including its second cut.
            clipTimings["bm-xxzz"].command.endAt=clipTimings["bm-xxzz"].duration;
        }
        public float GetBladeMasterCommandEffectTime(string clip){
            if(clip=="bm-dash-air-xz")return BladeMasterAirWaveStart;
            var timing=GetActionTiming(clip);float speed=timing!=null&&timing.command!=null?timing.command.animationSpeed:1;
            float source=clip=="bm-x3"?.25f:clip=="bm-zzzx"?.24f:clip=="bm-dash-air-x1"?.2f:clip=="bm-vortex-end"?.01f:-1;
            return source<0?-1:source/Math.Max(.01f,speed);
        }
        bool BeginBladeMasterLandingBranch(){
            if(!IsBladeMaster)return false;
            string clip=actionCommand!=null?actionCommand.clip:"";
            bool dive=clip=="bm-dash-air-z3"||airLandingClip=="bm-dive-land",wave=clip=="bm-dash-air-xz"||airLandingClip=="bm-wave-land";
            if(!dive&&!wave)return false;
            var next=new CommandDefinition{id="recovery:"+(dive?"dive":"wave"),clip=dive?"bm-dive-land":"bm-wave-land",context=CommandContext.Ground,sequence=dive?"ZZZ landing":"XZ landing"};
            airborneDash=false;airLandingClip="land";landing=0;landingTiming=null;
            BeginCommand(next,new Press());RecordCombat("land",-1,null);return true;
        }

        void CaptureBladeMasterCommandInput(Input input){
            if(!IsBladeMaster)return;
            if(input.jump)bmUpUntil=elapsed+InputBufferDuration;
            if(input.drop)bmUpUntil=0;
            // A stick held through ZZZ is not a fresh walk cancel two frames
            // into X. Preserve its world direction across the automatic turns.
            string clip=actionCommand?.clip;
            if(clip=="bm-z3")bmVortexHeldDirection=input.move*player.facing>.01f?player.facing:0;
            else if((clip!="bm-zzzx"&&clip!="bm-zzzxz")||!(input.move*bmVortexHeldDirection>.01f))bmVortexHeldDirection=0;
        }
        bool QueueBladeMasterBranch(char button,Input input){
            if(!IsBladeMaster||actionCommand==null)return false;
            string clip=actionCommand.clip;float clock=BladeMasterSourceClock;
            if((clip=="bm-dash-air-z3"||clip=="bm-dive-land")&&button=='Z'){bmDiveFinisher=true;presses.Clear();return true;}
            if(clip=="bm-z3"&&button=='Z'&&(input.jump||elapsed<bmUpUntil)&&clock<=.59f){bmRiseQueued=true;presses.Clear();jumpBuffered=0;bmUpUntil=0;return true;}
            if(clip=="bm-xxz"&&button=='Z'&&clock<.87f){bmFlurryPresses=Math.Min(2,bmFlurryPresses+1);presses.Clear();return true;}
            if((clip=="bm-zzzx"||clip=="bm-zzzxz")&&button=='Z'){
                if((clip=="bm-zzzx"&&clock<=.94f)||(clip=="bm-zzzxz"&&bmVortexCuts<5)){bmVortexQueued=true;presses.Clear();return true;}
            }
            return false;
        }
        void BeginBladeMasterCommandBranch(string previous){
            if(!IsBladeMaster||actionCommand==null)return;
            string clip=actionCommand.clip;bmRiseLifted=false;
            if(clip=="bm-dash-air-z3"){
                bmDiveFinisher=false;
                // The windup suspends descent until the authored plunge.
                // Carry a connected second cut forward through its pushback.
                if(previous=="bm-dash-air-z2"){
                    player.vy=Math.Max(0,player.vy);
                    foreach(var victim in sourceHitMemory.Keys)
                        if(victim.active&&victim.hp>0&&victim.state==CombatState.Hurt)
                            player.vx=player.facing*Math.Max(player.vx*player.facing,Math.Min(DashAirSpeed,victim.vx*player.facing));
                }
            }
            if(clip=="bm-vortex-end"&&previous!="bm-zzzx"&&previous!="bm-zzzxz"){bmVortexX=player.x+player.facing*35;bmVortexY=player.y+28;}
            if(clip=="bm-xxz"){bmFlurryPresses=0;bmFlurryLoops=0;}
            if(clip=="bm-xxzz"&&previous!="bm-xxzz")bmFlurryLoops=0;
            if(clip=="bm-zzzx"){bmVortexCuts=0;bmVortexQueued=false;bmVortexLife=1.24f;bmVortexX=player.x+player.facing*35;bmVortexY=player.y+28;bmVortexFacing=player.facing;bmVortexNextHit=float.PositiveInfinity;bmVortexVictims.Clear();}
            if(clip=="bm-zzzxz"){bmVortexCuts++;bmVortexQueued=false;bmVortexLife=1.24f;}
            if(clip=="bm-vortex-end"){bmVortexQueued=false;bmVortexLife=0;RemoveBladeMasterVortexVisual();}
            if(clip!="bm-z3")bmRiseQueued=false;
        }
        void CancelBladeMasterCommandBranch(){
            if(bmBranchTransition)return;
            bmRiseQueued=bmVortexQueued=bmDiveFinisher=false;bmFlurryPresses=0;bmUpUntil=0;
            bmVortexLife=0;bmVortexHeldDirection=0;bmVortexVictims.Clear();
            RemoveBladeMasterVortexVisual();
        }
        void RemoveBladeMasterVortexVisual(){
            if(bmVortexVisual==null)return;
            effects.Remove(bmVortexVisual);bmVortexVisual=null;
        }
        bool StartBladeMasterBranch(string clip){
            CommandDefinition next=null;foreach(var command in commands)if(command.clip==clip){next=command;break;}
            if(next==null)return false;
            bmBranchTransition=true;
            try{presses.Clear();BeginCommand(next,new Press{button='Z',forward=true});}
            finally{bmBranchTransition=false;}
            return true;
        }
        bool TickBladeMasterCommandBranch(Input input){
            if(!IsBladeMaster||actionCommand==null||actionTiming.command==null)return false;
            string clip=actionCommand.clip;float sourceClock=BladeMasterSourceClock;
            if(clip=="bm-dive-land"&&bmDiveFinisher&&sourceClock>.01f){bmDiveFinisher=false;return StartBladeMasterBranch("bm-dash-air-z4");}
            if(clip=="bm-z3"&&bmRiseQueued&&sourceClock>.59f)return StartBladeMasterBranch("bm-zzz-up-z");
            if(clip=="bm-zzz-up-z"&&!bmRiseLifted&&sourceClock>=.5f){bmRiseLifted=true;player.vy=1500*NativeToLogical;player.y+=.02f;player.groundLine=-1;player.state=CombatState.Airborne;}
            if(clip=="bm-xxz"&&bmFlurryPresses>=2&&sourceClock>.87f)return StartBladeMasterBranch("bm-xxzz");
            if(clip=="bm-xxzz"&&player.clock>=actionTiming.command.endAt-.0001f){
                bmFlurryLoops++;
                return StartBladeMasterBranch(bmFlurryLoops>=5?"bm-xxzzz":"bm-xxzz");
            }
            if(clip=="bm-zzzx"&&bmVortexQueued&&sourceClock>.94f)return StartBladeMasterBranch("bm-zzzxz");
            if(clip=="bm-zzzx"&&!bmVortexQueued&&player.clock>=actionTiming.command.endAt-.01f)return StartBladeMasterBranch("bm-vortex-end");
            if(clip=="bm-zzzxz"){
                if(bmVortexQueued&&bmVortexCuts<5&&sourceClock>=.69f){player.facing=-player.facing;return StartBladeMasterBranch("bm-zzzxz");}
                if(sourceClock>=.84f&&(bmVortexCuts>=5||!bmVortexQueued)){player.facing=-player.facing;return StartBladeMasterBranch("bm-vortex-end");}
            }
            return false;
        }
        void TickBladeMasterVortex(float dt){
            if(!IsBladeMaster||bmVortexLife<=0)return;
            if(player.hp<=0||actionCommand==null||(actionCommand.clip!="bm-zzzx"&&actionCommand.clip!="bm-zzzxz")){bmVortexLife=0;bmVortexVictims.Clear();RemoveBladeMasterVortexVisual();return;}
            bmVortexLife=Math.Max(0,bmVortexLife-dt);bmVortexNextHit-=dt;
            if(bmVortexLife<=0)RemoveBladeMasterVortexVisual();
            else if(bmVortexVisual!=null)bmVortexVisual.lifetime=bmVortexVisual.age+bmVortexLife+dt;
            if(bmVortexNextHit<=0){
                bmVortexNextHit+=.5f;
                foreach(var e in enemies)if(e.active&&!e.dormant&&e.hp>0&&!e.passive&&Math.Abs(e.y-(bmVortexY-28))<36&&AreaIntersects(e,bmVortexX-43,bmVortexY-31,bmVortexX+43,bmVortexY+31)){
                    int dealt=DealSkillHit(e,2.6f*SkillAttackPower,HitReaction.Launch,0,1300*NativeToLogical,.1f,true,0,0,4.2f);
                    if(dealt>0){bmVortexVictims.Add(e);RegisterKnockdownGauge(e,-7);}
                }
            }
            // Only actors already struck by this finite field may be drawn in.
            // The native 9999 query radius must never pull another platform here.
            foreach(var e in bmVortexVictims)if(e.active&&e.hp>0&&!EnemyPositionFixedV25(e)&&!EnemyHasSuperArmor(e)&&Math.Abs(e.y-(bmVortexY-28))<42&&Math.Abs(e.x-bmVortexX)<86){
                float delta=bmVortexX-e.x,move=Math.Min(Math.Abs(delta),600*NativeToLogical*dt);
                MoveAlongGround(e,e.x+Math.Sign(delta)*move);
                // A full launch clears the small field before the first crossing
                // cut and drops the target into wake-up protection. Keep the
                // reaction inside the vortex until the explosion releases it.
                if(e.state==CombatState.Airborne&&e.knockdownOnLanding){
                    e.vx=0;
                    e.vy=Clamp((bmVortexY-12-e.y)*8,-105,130);
                }
            }
        }
        BmStrike SpawnBladeMasterCommandArea(string id,float x,float y,float width,float height,float coefficient,float life,float repeat,HitReaction reaction,bool magic,float backX,float backY,float mp,float knockdown){
            var area=new BmStrike{id=id,facing=player.facing,x=x,y=y,width=width,height=height,damage=coefficient*SkillAttackPower,life=life,repeat=repeat,reaction=reaction,magic=magic,
                sourceCommand=true,sourceBackX=backX*NativeToLogical,sourceBackY=backY*NativeToLogical,sourceMp=mp,sourceKnockdown=knockdown};
            area.visual=SkillVisual(id,0,Math.Max(.25f,life),x,y,width/100f,height/100f);
            bmStrikes.Add(area);EvaluateBmStrike(area);return area;
        }
    }
}
