using System;
using System.Collections.Generic;
namespace ElswordPixel {
    public sealed partial class GameModel {
        sealed class BmSkillSource {
            public string state;public float speed,duration,recovery,invStart,invEnd,gravityStart,gravityEnd,startX,startY,passiveX;
            public bool armor,pass;
            public float walkCancel,dashCancel,attackCancel,skillCancel;
            public MotionRootSample[] root;public MotionEvent[] motion;
        }
        readonly Dictionary<string,BmSkillSource> bmSkillSources=new Dictionary<string,BmSkillSource>();
        BmSkillSource BmCurrentSource {get{return bmSkillSources.TryGetValue(player.clip,out var s)?s:null;}}
        float bmSkillRoot;
        float BmSourceTime {get{return skillPhaseTime*(BmCurrentSource==null?1:BmCurrentSource.speed);}}
        static float BmEffectLifetime(string id,float collisionLife){
            float visual=id=="bm-giga-drive"?1.5f:id=="bm-bloody-accel"||id=="bm-berserker-blade"||id=="bm-finishing-slash"?.65f:id=="bm-wolf-fang"||id=="bm-sonic-slash"?.5f:.3f;
            return Math.Max(visual,collisionLife);
        }
        SkillExit BmSourceExitWindows(){
            if(float.IsPositiveInfinity(BmRecoveryTime))return 0;
            if(skillPhaseTime>=BmPhaseRecoveryTime)return SkillExit.Recovery;
            var s=BmCurrentSource;if(s==null)return 0;SkillExit exits=0;
            if(s.walkCancel>=0&&skillPhaseTime>s.walkCancel)exits|=SkillExit.Walk;
            if(s.dashCancel>=0&&skillPhaseTime>s.dashCancel)exits|=SkillExit.Dash;
            if(s.attackCancel>=0&&skillPhaseTime>s.attackCancel)exits|=SkillExit.Attack;
            if(s.skillCancel>=0&&skillPhaseTime>s.skillCancel)exits|=SkillExit.Skill;
            return exits;
        }
        void BeginBmPhase(string phase,string clip){
            var s=bmSkillSources[clip];bmSkillRoot=0;
            BeginSkillPhase(phase,clip,s.duration);player.vx=s.startX*player.facing*BladeMasterActionTempo;
            if(s.startY!=0)player.vy=s.startY;
        }
        void ApplyBmSkillMotion(float dt){
            var s=BmCurrentSource;if(s==null)return;
            if(s.armor)player.superArmor=Math.Max(player.superArmor,dt+.001f);
            if(BmSkillInvulnerable)player.invincible=Math.Max(player.invincible,dt+.001f);
            for(int i=0;i<s.motion.Length;i++){var m=s.motion[i];if(!SkillEvent("source-motion-"+i,m.time))continue;
                if(m.mode==1){player.vx+=player.facing*m.x*BladeMasterActionTempo;player.vy+=m.y;}
                else if(m.mode==2){player.vx=player.facing*m.x*BladeMasterActionTempo;player.vy=m.y;}
                if(m.y>0&&Grounded(player)){player.y+=.05f;player.groundLine=-1;player.state=CombatState.Airborne;}
            }
            if(s.passiveX>=0)player.vx=player.facing*s.passiveX*BladeMasterActionTempo;
            if(s.root!=null&&s.root.Length>0){float root=s.root[s.root.Length-1].x;
                for(int i=1;i<s.root.Length;i++)if(skillPhaseTime<s.root[i].time){var a=s.root[i-1];var b=s.root[i];root=a.x+(b.x-a.x)*Clamp((skillPhaseTime-a.time)/Math.Max(.00001f,b.time-a.time),0,1);break;}
                MovePlayerAlongGround(player.x+player.facing*(root-bmSkillRoot));bmSkillRoot=root;
            }
        }
        void FinishBmSkill(Input input){
            FinishSkill();player.clip=BladeMasterLocomotionPose(input);
            if(Grounded(player)&&Math.Abs(input.move)>.001f)player.vx=input.move*(input.dash?DashRunSpeed:GroundWalkSpeed)*SkillMoveMultiplier;
        }
        void MarkBmDashTargets(string id,float delay,float coefficient,int count,float gap){
            float lo=Math.Min(bmCastX,player.x),hi=Math.Max(bmCastX,player.x);
            if(player.facing>0)hi+=18;else lo-=18;
            // Both impact children use DummyAttackBox_50x50x50 at the point of
            // contact: 3.5x for OneFlash, 3x for SonicStab. Each crossed foe
            // plants one independent dungeon burst, even if it dies before release.
            float size=50*NativeToLogical*(id=="bm-finishing-slash"?3.5f:3);
            foreach(var e in enemies){
                if(!e.active||e.dormant||e.hp<=0||e.passive&&!IsRegionHitFixture(e)||bmDashTargets.Contains(e)||!AreaIntersects(e,lo,bmCastY-1,hi,bmCastY+61))continue;
                bmDashTargets.Add(e);var b=EnemyBlockingBounds(e);
                float x=Clamp((b.left+b.right)*.5f,lo,hi),y=Clamp(bmCastY+28,b.bottom,b.top);
                EmitBmStrike(id,0,(x-player.x)*player.facing,y-player.y,size,size,coefficient,(count-1)*gap+.006f,gap,delay:delay);
            }
        }
        // Receipts and reactions stay independent. Neighbouring simultaneous
        // impacts share one rendered cut and one total per normal/critical lane.
        bool bmApplyingDashCut;
        readonly List<Effect> bmDashNumbers=new List<Effect>();
        void BmDashContactVisual(BmStrike a,Enemy e){
            var b=EnemyBlockingBounds(e);
            float x=Clamp(a.x,b.left,b.right),y=Clamp(a.y,b.bottom,b.top);
            for(int i=effects.Count-1;i>=0;i--){
                var fx=effects[i];
                if(fx.type!=a.id||fx.phase>=20||fx.age>.036f||Math.Abs(fx.x-x)>18||Math.Abs(fx.y-y)>16)continue;
                fx.amount++;return;
            }
            var cut=SkillVisual(a.id,a.index%10,.16f,x,y,1,1);
            cut.facing=a.facing;cut.amount=1;
        }
        static readonly float[] BmSevenOffsetX={0,-40,70,65,-60,70,-65,-45},BmSevenOffsetY={0,40,-70,-65,60,70,-65,45};
        void SpawnBmSevenExplosions(BmStrike projectile){
            // The projectile's death emitter owns these global-time children;
            // canceling the character animation cannot delete the fired chain.
            for(int i=0;i<BmSevenOffsetX.Length;i++)bmStrikes.Add(new BmStrike{
                id=projectile.id,index=i+1,facing=projectile.facing,x=projectile.x+projectile.facing*BmSevenOffsetX[i]*NativeToLogical,
                y=projectile.y+BmSevenOffsetY[i]*NativeToLogical,width=105,height=78,damage=projectile.damage,baseDamage=projectile.baseDamage,
                age=-i*.1f,life=.08f,magic=true,reaction=HitReaction.Hurt
            });
        }
        bool BmGravityHeld {get{var s=BmCurrentSource;return BmSkillActive&&(actionSkill.id=="bm-shockwave-divider"||actionSkill.id=="bm-shockwave-cutter"||s!=null&&s.gravityEnd>=0&&skillPhaseTime>=Math.Max(0,s.gravityStart)&&skillPhaseTime<s.gravityEnd);}}
    }
}
