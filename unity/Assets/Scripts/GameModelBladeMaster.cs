using System;
using System.Collections.Generic;

namespace ElswordPixel
{
    // BM owns its action data. Terrain, input buffering, damage and reactions are
    // shared with LK; no BM action dispatches through the LK skill switch.
    public sealed partial class GameModel
    {
        // Commands, cast phases and the displayed pose share authored action time.
        // Released projectiles, status effects and dungeon physics use simulation time.
        internal const float BladeMasterActionTempo=1.12f;
        float PlayerMotionTempo {get{return IsBladeMaster&&(actionCommand!=null||player.clip=="walk"||player.clip=="run")?BladeMasterActionTempo:1f;}}
        public string ProfessionId { get; private set; }
        public bool IsBladeMaster { get { return ProfessionId=="bm"; } }
        public string ProfessionName { get { return IsBladeMaster?"BLADE MASTER":"LORD KNIGHT"; } }
        static readonly string[] LkDefaults={"mega-slash","flame-geyser","iron-body","armor-break","sonic-blade","rolling-smash","windmill","kick"};
        static readonly string[] BmDefaults={"bm-berserker-blade","bm-shockwave-cutter","bm-shadow-step","bm-armor-crash","bm-hypersonic-stab","bm-bloody-accel","bm-sonic-slash","bm-wolf-fang"};
        public string[] DefaultSkillIds { get { return (string[])(IsBladeMaster?BmDefaults:LkDefaults).Clone(); } }
        public void RestoreLoadout(string[] ids)
        {
            var used=new HashSet<string>();var restored=new string[SkillSlotCount];
            for(int i=0;i<restored.Length;i++)if(ids!=null&&i<ids.Length&&FindSkill(ids[i])!=null&&used.Add(ids[i]))restored[i]=ids[i];
            var defaults=DefaultSkillIds;
            for(int i=0;i<restored.Length;i++)if(restored[i]==null){
                foreach(var id in defaults)if(used.Add(id)){restored[i]=id;break;}
                if(restored[i]==null)foreach(var skill in skills)if(used.Add(skill.id)){restored[i]=skill.id;break;}
            }
            Array.Copy(restored,equipped,SkillSlotCount);SyncCooldowns();
        }
        static readonly string[] BmGuide={
            "ZZZZ / sword launcher","ZZXX / Nasod launcher","ZZZ ^Z / rising uppercut","ZZZX Z... / crossing slashes",
            "XZZZ / rising blade","XXX / Nasod blast","XXZ ZZ / armored flurry",
            ">> ZZZ / rushing launcher",">> X / two claw strikes","^ Z / aerial slash","^ X / falling claw",
            ">>^ ZZZ / diving blade",">>^ ZZZZ / landing finisher",">>^ XZ / aerial shockwave",">>^ XX / aerial shockwave",
            "Launcher > ^ v X Z / stand reset","SHADOW STEP > Z / thrust"};
        public float BloodyAccelRemaining { get; private set; }
        public float GigaDriveRemaining { get; private set; }
        sealed class BmStrike
        {
            public string id;public int index,facing;public float x,y,width,height,vx,vy,age,life,damage,baseDamage,repeat,nextPulse;
            public bool magic,followTarget,sevenProjectile,dashCut;public HitReaction reaction;public Effect visual;
            public Enemy target;
            public bool sourceCommand;public float sourceBackX,sourceBackY,sourceMp,sourceKnockdown;
            public readonly Dictionary<Enemy,float> next=new Dictionary<Enemy,float>();
        }
        readonly List<BmStrike> bmStrikes=new List<BmStrike>();
        readonly Dictionary<string,float> bmDurations=new Dictionary<string,float>();
        readonly Dictionary<string,float> bmPowerMultipliers=new Dictionary<string,float>();
        const float BmSonicLoopDuration=(7f/15)/1.9f, BmSonicFinishStart=7*BmSonicLoopDuration;
        bool bmCastHit;
        bool bmSpecialDamage;
        float bmCastX,bmCastY,bmExtremeZoneX,bmExtremeZoneY,bmWolfFromX,bmWolfFromY;
        readonly HashSet<Enemy> bmDashTargets=new HashSet<Enemy>();
        readonly HashSet<string> bmCommandEvents=new HashSet<string>();
        float BmPhaseRecoveryTime {get{return BmCurrentSource!=null?BmCurrentSource.recovery:skillPhaseDuration*.9f;}}
        float BmRecoveryTime {get{
            if(actionSkill==null)return 0;
            if(actionSkill.id=="bm-sonic-slash")return BmSonicFinishStart+.65f/1.25f;
            if(actionSkill.id=="bm-wolf-fang"&&(player.clip=="bm-wolf-start"||player.clip=="bm-wolf-hit")||actionSkill.id=="bm-extreme-blade"&&player.clip!="bm-extreme-finish")return float.PositiveInfinity;
            return BmPhaseRecoveryTime;
        }}
        void ApplyBladeMasterTiming(string clip,ClipTiming imported)
        {
            ClipTiming authored;if(!clipTimings.TryGetValue(clip,out authored)||imported.geometry==null||imported.geometry.Count==0)return;
            authored.geometry.Clear();authored.geometry.AddRange(imported.geometry);authored.fps=imported.fps;
            // Artwork contributes geometry only. Source-owned input, reaction and
            // motion clocks must not be replaced by a generic recovery ratio.
        }
        public ClipTiming GetActionTiming(string clip) { return clip!=null&&clipTimings.TryGetValue(clip,out var timing)?timing:null; }
        bool BmSkillActive {get{return IsBladeMaster&&actionSkill!=null;}}
        bool BmSkillInvulnerable {get{var s=BmCurrentSource;return BmSkillActive&&s!=null&&s.invStart>=0&&skillPhaseTime>=s.invStart&&skillPhaseTime<s.invEnd;}}
        bool BmPass {get{return BmSkillActive&&(BmCurrentSource!=null&&BmCurrentSource.pass||actionSkill.id=="bm-hypersonic-stab"||actionSkill.id=="bm-finishing-slash");}}

        void BmCommand(CommandContext context,string sequence,string clip,string state,float duration,int damage,int raw)
        {
            var c=new CommandDefinition{id=context+":"+sequence,sequence=sequence,clip=clip,context=context,damage=damage,range=76,reaction=Reaction(raw,HitReaction.Hurt),launchVelocity=330,landBeforeStart=clip=="bm-dash-air-z4"};commands.Add(c);
            if(clipTimings.ContainsKey(clip))return;
            bool air=context==CommandContext.Air||context==CommandContext.DashAir;
            bool multi=clip=="bm-zzzxz"||clip=="bm-xxzz";
            float hit=duration*.25f,end=duration*(multi?.72f:.46f),recovery=duration*.69f;
            // Active windows follow the redrawn weapon's forward swing. Native
            // preparation/recovery poses often carry the blade behind the body.
            switch(clip){
                case "bm-z2":hit=.10f;end=.21f;break;
                case "bm-z3":hit=.10f;end=.24f;break;
                case "bm-zzx":hit=.28f;end=.47f;break;
                case "bm-zzxx":hit=.06f;end=.22f;break;
                case "bm-zzzx":hit=.43f;end=.66f;break;
                case "bm-xzz":hit=.30f;end=.44f;break;
                case "bm-xzzz":hit=.32f;end=.49f;break;
                case "bm-dash-x1":hit=.055f;end=.19f;break;
                case "bm-air-x":hit=.025f;end=.18f;break;
                case "bm-dash-air-z1":hit=.025f;end=.16f;break;
                case "bm-dash-air-x1":hit=.055f;end=.19f;break;
            }
            var t=new ClipTiming(duration,hit,end,0,.035f){fps=60};
            t.hitWindows.Add(new DamageWindow(hit,end){repeatInterval=multi?.11f:0});
            t.command=new CommandCalibration{sourceState=state,evidence="BM profile adapted for the pixel combat controller",endAt=duration,skillCancel=hit+.02f,attackCancel=recovery,walkCancel=recovery,backWalkCancel=recovery,dashCancel=recovery,hasStartX=true,startX=context==CommandContext.Dash?185:air?100:35,forwardAirControl=air,
                motionEvents=new[]{new MotionEvent{time=end,x=0,y=0,mode=air?3:2}},
                damageStages=new[]{new CommandDamageStage{time=hit,physicalMultiplier=damage/20f,rawReaction=raw,backSpeedX=raw==4?95:multi?0:35,backSpeedY=raw==4?330:0,stun=.27f,attackerStop=multi?.012f:.028f,defenderStop=.035f,repeat=multi,repeatInterval=multi?.11f:0,forceDown=multi?1:5}}};
            if(clip=="bm-dash-air-z3"){t.command.waitForLand=true;t.command.motionEvents=new[]{new MotionEvent{time=duration*.30f,x=140,y=-460,mode=2}};}
            for(int i=0;i<=Math.Ceiling(duration*60);i++){
                float phase=Clamp((i/60f-hit)/Math.Max(.05f,end-hit),0,1);
                float angle=(float)(1.0-phase*1.7),reach=clip.Contains("x")?75:65;
                t.geometry.Add(new AttackGeometry{weaponBaseX=9,weaponBaseY=29,weaponStartX=12,weaponStartY=28,weaponEndX=15+(float)Math.Cos(angle)*reach,weaponEndY=30+(float)Math.Sin(angle)*reach*.55f,radius=9});
            }
            clipTimings[clip]=t;
        }
        void LinkBladeMasterCommands()
        {
            foreach(var command in commands){var t=clipTimings[command.clip];var links=new List<CommandTransition>();
                foreach(var next in commands)if(next.context==command.context&&next.sequence.Length==command.sequence.Length+1&&next.sequence.StartsWith(command.sequence,StringComparison.Ordinal))
                    links.Add(new CommandTransition{button=next.sequence.Substring(next.sequence.Length-1),nextClip=next.clip,bufferStart=.04f,bufferEnd=t.duration*.93f,executeAt=t.duration*.64f,onLand=next.landBeforeStart});
                t.command.transitions=links.ToArray();
            }
        }
        void BmSkill(string id,int sourceId,string name,int mp,float cooldown,float duration,bool active,float powerMultiplier=1)
        {
            bmDurations[id]=duration;bmPowerMultipliers[id]=powerMultiplier;
            string job=id=="bm-maximum-cannon"||id=="bm-shadow-step"||id=="bm-cannon-blade"||id=="bm-power-assault"||id=="bm-flame-sword"||id=="bm-seven-burst"?"Base":id=="bm-shockwave-divider"||id=="bm-berserker-blade"||id=="bm-armor-crash"||id=="bm-hypersonic-stab"||id=="bm-bloody-accel"?"Sword Taker":"Blade Master";
            skills.Add(new SkillDefinition{id=id,sourceSkillId=sourceId,name=name,clip=id,mpCost=mp,cooldown=cooldown,category=active?"Active":id=="bm-extreme-blade"?"Hyper Active":"Special Active",job=job,description=BmDescription(id),airborne=id=="bm-shockwave-divider"||id=="bm-shockwave-cutter",damage=100,range=90,reaction=HitReaction.Hurt,appliesBuff=id=="bm-bloody-accel"||id=="bm-giga-drive",costItem=id=="bm-extreme-blade"?1:0,itemName=id=="bm-extreme-blade"?"El Essence":""});
            clipTimings[id]=new ClipTiming(duration,duration*.25f,duration*.65f,0);
        }
        static string BmDescription(string id)
        {
            switch(id){
                case "bm-shadow-step":return "Pass through enemies. Press Z during the step for an armored thrust.";
                case "bm-bloody-accel":return "Heavy blade gust. For 30s: attack +20%; commands and Active skills drain HP and inflict a 5s wound.";
                case "bm-giga-drive":return "Nasod burst. For 20s: attack +20%, Active cooldown 1s, knockdown gain halved.";
                case "bm-armor-crash":return "Close Nasod strike; physical defense -54% for 7s.";
                case "bm-fatal-wound":return "Ground-only cut; bleeding for 9s, up to 3 stacks.";
                case "bm-cut-tendon":return "Heavy cut; 50% chance to inflict a 5s wound that prevents dashing.";
                case "bm-shockwave-divider":return "Launch a diagonal rising shockwave through enemies.";
                case "bm-shockwave-cutter":return "Launch a horizontal cutting wave; remains at the casting height.";
                case "bm-hypersonic-stab":return "Piercing sword rush; awakening adds repeated blade contacts.";
                case "bm-sonic-slash":return "Seven armored sword flurries followed by a finishing slash. Fixed 40 MP cost.";
                case "bm-extreme-blade":return "Rush forward, gather enemies into a rift and cut them down with a final strike. Uses 1 El Essence.";
                case "bm-wolf-fang":return "Leaping snatch followed by two slashes. A miss returns 40 MP.";
                case "bm-seven-burst":return "Seven forward fire explosions with burn.";
                case "bm-finishing-slash":return "Six quick blade contacts while passing through enemies.";
                case "bm-flame-sword":return "Fiery slash followed by smaller burning bursts.";
                case "bm-power-assault":return "Armored forward shoulder rush with repeated contacts.";
                case "bm-berserker-blade":return "Three broad physical sword waves.";
                case "bm-cannon-blade":return "Fire a large Nasod fireball with repeated magic damage.";
                default:return "Fire a compact Nasod fireball with repeated magic damage.";
            }
        }
        void BeginBladeMasterSkill(SkillDefinition s)
        {
            skillAwakened=IsAwakened;skillPower=bmPowerMultipliers[s.id];player.vx=0;bmCastHit=false;bmCastX=bmWolfFromX=player.x;bmCastY=bmWolfFromY=player.y;bmDashTargets.Clear();
            string clip=s.id=="bm-wolf-fang"?"bm-wolf-start":s.id=="bm-extreme-blade"?"bm-extreme-ready":s.id;
            BeginBmPhase("cast",clip);
            if(s.id=="bm-sonic-slash")skillPhaseDuration=bmDurations[s.id];
            if(s.id=="bm-extreme-blade"){
                RequestWorldStop(1.2f/1.5f/BladeMasterActionTempo);
                SkillVisual(s.id,0,.87f/BladeMasterActionTempo,player.x,player.y+28,1,1,true,0,28);
            }else if(s.category!="Active")RequestWorldStop(.12f);
            if(s.id=="bm-shadow-step"){player.vx=player.facing*330*BladeMasterActionTempo;SkillVisual(s.id,0,.45f,player.x,player.y+25,.75f,.55f,true,0,25);}
            if(s.id=="bm-power-assault")player.superArmor=0;
            if(s.id=="bm-sonic-slash")player.superArmor=Math.Max(player.superArmor,.02f);
            if(s.id=="bm-shockwave-divider"||s.id=="bm-shockwave-cutter")player.vy=0;
        }
        void EmitBmStrike(string id,int index,float ox,float oy,float width,float height,float coefficient,float life=.12f,float repeat=0,float vx=0,float vy=0,HitReaction reaction=HitReaction.Hurt,bool magic=false,Enemy target=null,float delay=0)
        {
            var a=new BmStrike{id=id,index=index,facing=player.facing,x=player.x+player.facing*ox,y=player.y+oy,width=width,height=height,damage=coefficient*SkillAttackPower*skillPower,life=life,repeat=repeat,vx=vx*player.facing,vy=vy,reaction=reaction,magic=magic,target=target};
            a.baseDamage=a.damage;a.age=-delay;a.followTarget=target!=null;
            a.dashCut=repeat>0&&(id=="bm-finishing-slash"||id=="bm-hypersonic-stab");
            if(delay<=0)a.visual=SkillVisual(id,index,BmEffectLifetime(id,life),a.x,a.y,width/100f,height/100f);
            bmStrikes.Add(a);if(delay<=0){EvaluateBmStrike(a);a.nextPulse=repeat;}
        }
        void EvaluateBmStrike(BmStrike a)
        {
            var b=new AttackBox{left=a.x-a.width*.5f,right=a.x+a.width*.5f,bottom=a.y-a.height*.5f,top=a.y+a.height*.5f,shape=a.id,windowIndex=a.index};activeHitBoxes.Add(b);
            foreach(var e in enemies){float due;
                if(a.target!=null&&a.target!=e||!e.active||e.dormant||e.hp<=0||e.passive&&!IsRegionHitFixture(e)||a.next.TryGetValue(e,out due)&&a.age<due||!AreaIntersects(e,b.left,b.bottom,b.right,b.top))continue;
                if(a.id=="bm-extreme-blade"){
                    bool final=a.index==2;
                    int damage;
                    bmSpecialDamage=true;
                    try{
                        damage=DealSkillHit(e,a.damage,HitReaction.Launch,0,(final?-2000:500)*NativeToLogical,.2f,
                            false,final?.3f:0,final?1.3f:0,final?25:2.38f);
                    }finally{bmSpecialDamage=false;}
                    if(damage>0){
                        a.next[e]=final?float.PositiveInfinity:a.age+a.repeat;
                        SkillTrace("skill-hit:"+a.id,e,damage);
                    }
                    continue;
                }
                bool diveContact=a.id=="bm-command-dive-contact";
                if(diveContact&&!EnemyCircleIntersects(e,a.x,a.y,a.width*.5f))continue;
                int dealt;var sourceSkill=FindSkill(a.id);bmSpecialDamage=sourceSkill!=null&&sourceSkill.category!="Active";
                bool wave=a.id=="bm-shockwave-cutter"||a.id=="bm-shockwave-divider";
                float bx=wave?(a.id=="bm-shockwave-cutter"?(a.age<.2f?800:1000):(a.age<.2f?400:800))*NativeToLogical:a.sourceCommand?a.sourceBackX:a.repeat>0?0:45;
                float by=wave?(a.id=="bm-shockwave-cutter"?600:700)*NativeToLogical:a.sourceCommand?a.sourceBackY:a.reaction==HitReaction.Launch?280:0;
                if(a.id=="bm-sonic-slash")bx=(a.index==14?1050:150)*NativeToLogical;
                if(a.id=="bm-hypersonic-stab")bx=by=0;
                // A repeating source wave has no STOP_TIME_DEF. A generic
                // .025 pause exceeds its .02 hit gap and pins a launched foe
                // to the floor indefinitely instead of carrying it upward.
                float defenderStop=wave||a.repeat>0?0:a.id=="bm-fatal-wound"||a.id=="bm-cut-tendon"||a.id=="bm-armor-crash"?.1f:.025f;
                bmApplyingDashCut=a.dashCut;
                try{dealt=DealSkillHit(e,a.damage,a.reaction,bx,by,.20f,a.magic,diveContact?.1f:0,defenderStop,a.sourceCommand?a.sourceMp:.15f);}finally{bmSpecialDamage=false;bmApplyingDashCut=false;}
                if(dealt<=0)continue;
                if(a.dashCut)BmDashContactVisual(a,e);
                if(a.sourceCommand&&a.sourceKnockdown!=0)RegisterKnockdownGauge(e,a.sourceKnockdown);
                if(actionSkill!=null&&actionSkill.id==a.id)bmCastHit=true;
                // Retain the emitter's fixed pulse grid. Adding the current
                // quantized age every hit silently loses the sixth .08s cut.
                if(!a.dashCut&&!wave)a.next[e]=a.repeat>0?(a.next.TryGetValue(e,out due)?due+a.repeat:((float)Math.Floor(Math.Max(0,a.age)/a.repeat)+1)*a.repeat):float.PositiveInfinity;
                SkillTrace("skill-hit:"+a.id,e,dealt);
                if(diveContact){var bounds=EnemyBlockingBounds(e);SkillVisual("bm-command-dive-hit",0,.12f,(bounds.left+bounds.right)*.5f,(bounds.top+bounds.bottom)*.5f,.4f,.4f);}
                if(a.id=="bm-armor-crash"){var d=Debuff(e);d.armorBreak=7;d.armorDefenceMultiplier=.46f;}
                if(a.id=="bm-flame-sword"||a.id=="bm-seven-burst")ApplySkillBurn(Debuff(e),5,.5f);
                if(a.id=="bm-fatal-wound"){var d=Debuff(e);if(d.bleed<=0){d.bleedStacks=0;d.bleedTick=1;}d.bleedStacks=Math.Min(3,d.bleedStacks+1);d.bleed=9;}
                if(a.id=="bm-cut-tendon"&&SkillRandom()<.5f)ApplyBladeMasterInjury(e,.3f);
            }
        }
        void TickBladeMasterEffects(float dt)
        {
            if(!IsBladeMaster)return;
            bmDashNumbers.Clear();
            TickBladeMasterVortex(dt);
            if(player.hp<=0){bmStrikes.Clear();bmDashTargets.Clear();BloodyAccelRemaining=GigaDriveRemaining=0;effects.RemoveAll(e=>e.type!=null&&e.type.StartsWith("bm-",StringComparison.Ordinal));return;}
            BloodyAccelRemaining=Math.Max(0,BloodyAccelRemaining-dt);GigaDriveRemaining=Math.Max(0,GigaDriveRemaining-dt);
            for(int i=bmStrikes.Count-1;i>=0;i--){var a=bmStrikes[i];float previousAge=a.age;
                if(previousAge>=a.life){if(a.sevenProjectile)SpawnBmSevenExplosions(a);bmStrikes.RemoveAt(i);continue;}
                a.age=Math.Min(a.life,a.age+dt);if(a.age<0)continue;
                if(a.id=="bm-extreme-blade"&&a.index==1){
                    PullExtremeBladeTargets(a,a.age-previousAge);
                    float now=a.age;
                    while(a.nextPulse<=now+.00001f){
                        a.age=a.nextPulse;
                        EvaluateBmStrike(a);
                        a.nextPulse+=a.repeat;
                    }
                    a.age=now;
                    continue;
                }
                if(a.dashCut){
                    while(a.nextPulse<=a.age+.00001f&&a.nextPulse<=a.life){
                        EvaluateBmStrike(a);a.index++;a.nextPulse=a.index*a.repeat;
                    }
                    continue;
                }
                if(a.id=="bm-command-dive-contact"){
                    // TRACE uses the actor's root. The invisible sphere has its
                    // own global-time damage window even after landing.
                    a.x=player.x;a.y=player.y+24;
                    if(a.age>=.15f)EvaluateBmStrike(a);
                    continue;
                }
                if(a.sourceCommand&&a.id=="bm-command-blast"&&a.age>=.15f){a.sourceBackX=0;a.sourceBackY=300*NativeToLogical;}
                // A 20 ms wave can strike twice in a 30 Hz frame. Sample each
                // pulse at its own position and damage tier, then advance the art.
                if(a.id=="bm-shockwave-cutter"||a.id=="bm-shockwave-divider"){
                    float end=a.age,t=previousAge;
                    while(a.nextPulse<=end+.00001f){
                        a.age=a.nextPulse;
                        a.x+=a.vx*(a.age-t);a.y+=a.vy*(a.age-t);t=a.age;
                        a.damage=a.baseDamage*(t+.00001f>=.4f?1f/3:t+.00001f>=.2f?2f/3:1);
                        EvaluateBmStrike(a);a.nextPulse+=a.repeat;
                    }
                    a.age=end;a.x+=a.vx*(end-t);a.y+=a.vy*(end-t);
                    a.visual.x=a.x;a.visual.y=a.y;
                    continue;
                }
                float travel=a.age-Math.Max(0,previousAge);
                a.x+=a.vx*travel;a.y+=a.vy*travel;
                if(a.followTarget&&a.target!=null){var bounds=EnemyBlockingBounds(a.target);a.x=(bounds.left+bounds.right)*.5f;a.y=(bounds.bottom+bounds.top)*.5f;}
                if(a.visual==null)a.visual=SkillVisual(a.id,a.index,BmEffectLifetime(a.id,a.life),a.x,a.y,a.width/100f,a.height/100f);
                a.visual.x=a.x;a.visual.y=a.y;
                EvaluateBmStrike(a);
            }
        }
        // The pre-lift root stays on the terrain. The invisible actor never
        // switches support lines or moves the camera up with the singularity.
        internal bool ExtremeBladeHidden {get{return BmSkillActive&&player.clip=="bm-extreme-attack"&&skillPhaseTime>=.01f;}}
        internal const float ExtremeBladeInterval=.07f,ExtremeBladeLife=1.5f;
        const float ExtremeBladeLift=350*NativeToLogical,ExtremeBladeSpan=50*10*NativeToLogical;
        void StartExtremeBladeField(string id){
            bmExtremeZoneX=player.x;bmExtremeZoneY=player.y+ExtremeBladeLift;
            var field=new BmStrike{id=id,index=1,facing=player.facing,x=bmExtremeZoneX,y=bmExtremeZoneY,
                width=ExtremeBladeSpan,height=ExtremeBladeSpan,damage=4.43f*SkillAttackPower*skillPower,
                life=ExtremeBladeLife,repeat=ExtremeBladeInterval,nextPulse=ExtremeBladeInterval};
            field.visual=SkillVisual(id,1,field.life,field.x,field.y,1,1);
            bmStrikes.Add(field);
        }
        void PullExtremeBladeTargets(BmStrike field,float dt){
            const float range=1000*NativeToLogical,speed=1000*NativeToLogical;
            foreach(var e in enemies){
                if(!e.active||e.dormant||e.hp<=0||e.passive||e.isGate||e.state==CombatState.Knockdown||
                   e.state==CombatState.GettingUp||EnemyPositionFixedV25(e)||EnemyHasSuperArmor(e)||
                   IsRegionHitFixture(e)||IsPeitaCrossbow(e)||PeitaTowerDragon(e)||e.invincible>0||
                   EnemyInitialHurtboxHiddenV25(e)||EnemyHasNpcInvincibility(e))continue;
                float dx=field.x-e.x,dy=field.y-e.y;
                float d=(float)Math.Sqrt(dx*dx+dy*dy);
                if(d>range)continue;
                float rate=speed*Math.Min(1,1.5f-d/range);
                MoveAlongGround(e,Clamp(e.x+dx*Math.Min(1,rate*dt/Math.Max(d,.001f)),22,RoomWidth-26));
                // The startup helper is a 20x box at the pre-lift root, twice
                // the cutting volume. It lifts without dealing damage.
                bool caught=field.next.ContainsKey(e);
                float startY=field.y-ExtremeBladeLift;
                if(!caught&&!AreaIntersects(e,field.x-ExtremeBladeSpan,startY-ExtremeBladeSpan,field.x+ExtremeBladeSpan,startY+ExtremeBladeSpan))continue;
                if(!caught&&e.y>field.y)continue;
                e.vx=0;
                e.vy=Clamp((dy-21)*10,-rate,caught?rate:2000*NativeToLogical);
                e.state=CombatState.Airborne;e.clip="launched";e.knockdownOnLanding=false;
                e.stun=Math.Max(e.stun,.12f);
            }
        }
        // EffectSet_RST_DashJump_XZ starts at 0.15 s with a -37.5 degree roll.
        public const float BladeMasterAirWaveAngle=-37.5f;
        const float BladeMasterAirWaveStart=.15f;
        float bmNextDiveEcho;
        void SpawnBladeMasterDiveContact(bool finisher){
            // ST_DarkFireBall_Dummy.ATTACK_SPHERE1 spans 100 source units,
            // scaled by 1.25 in RAVEN_RST_DASH_JUMP_ZZZ_ATTACK_BOX.
            float diameter=125*NativeToLogical;
            bmStrikes.Add(new BmStrike{id="bm-command-dive-contact",sourceCommand=true,
                facing=player.facing,width=diameter,height=diameter,life=.35f,
                damage=(finisher?.87f:2.61f)*SkillAttackPower,reaction=Reaction(2,HitReaction.Hurt),
                sourceBackX=150*NativeToLogical,sourceMp=finisher?2.3f:6.89f,sourceKnockdown=finisher?3.88f:11.63f});
        }
        void TickBladeMasterCommandEffects()
        {
            if(!IsBladeMaster||actionCommand==null)return;
            string clip=actionCommand.clip;float sourceClock=BladeMasterSourceClock;
            if(clip=="bm-dash-air-z3"){
                if(sourceClock>=.01f&&bmCommandEvents.Add("dive-ready"))
                    SkillVisual("bm-command-dive-ready",0,.2f,player.x,player.y+24,1,1,true,0,24);
                if(sourceClock>=.3f){
                    if(bmCommandEvents.Add("dive-sphere")){SpawnBladeMasterDiveContact(false);bmNextDiveEcho=player.clock;}
                    if(player.clock>=bmNextDiveEcho){
                        // Emit before movement: a short plunge can land in this very step.
                        FinishBladeMasterEchoSegment();
                        bmDiveTravelEcho=SkillVisual("bm-command-dive-echo",(int)(player.clock*1000),.15f,player.x,player.y,1,1);
                        bmNextDiveEcho=player.clock+1f/30;
                    }
                }
            }
            if(clip=="bm-dash-air-z4"){
                if(sourceClock>=.01f&&bmCommandEvents.Add("finish-sphere"))SpawnBladeMasterDiveContact(true);
                if(sourceClock>=.1f&&bmCommandEvents.Add("finish-slicer"))
                    SkillVisual("bm-command-dive-slicer",0,.20f,player.x+player.facing*150*NativeToLogical,player.y+24,1,1);
                if(sourceClock>=.15f&&bmCommandEvents.Add("finish-cross"))
                    SkillVisual("bm-command-dive-cross",0,.40f,player.x+player.facing*200*NativeToLogical,player.y+31,1,1);
            }
            if(clip=="bm-x3"&&sourceClock>=.25f&&bmCommandEvents.Add("nasod-burst"))
                SpawnBladeMasterCommandArea("bm-command-blast",player.x+player.facing*36,player.y+28,64,54,1.2f,.45f,.15f,HitReaction.Launch,true,-300,750,2.54f,-5.17f);
            if(clip=="bm-zzzx"&&sourceClock>=.24f&&bmCommandEvents.Add("vortex")){
                bmVortexVisual=SkillVisual("bm-command-vortex",0,bmVortexLife,bmVortexX,bmVortexY,.86f,.62f);
                bmVortexNextHit=.01f;
            }
            if(clip=="bm-xxzz"||clip=="bm-xxzzz"){
                bool finish=clip=="bm-xxzzz";
                for(int i=0;i<actionTiming.hitWindows.Count;i++){
                    if(player.clock<actionTiming.hitWindows[i].start||!bmCommandEvents.Add(i==0?"flurry-first":"flurry-second"))continue;
                    SkillVisual("bm-command-flurry",finish?14:i,finish?.24f:.14f,player.x+player.facing*34,player.y+28,.78f,.52f);
                }
            }
            if(clip=="bm-vortex-end"&&sourceClock>=.01f&&bmCommandEvents.Add("vortex-explosion"))
                SpawnBladeMasterCommandArea("bm-command-vortex-end",bmVortexX,bmVortexY,98,68,5.2f,.17f,0,HitReaction.Launch,true,1300,1300,8.4f,-14);
            if(clip=="bm-dash-air-x1"&&sourceClock>=.2f&&bmCommandEvents.Add("air-burst")&&mana>=5){
                mana-=5;SpawnBladeMasterCommandArea("bm-command-air-burst",player.x+player.facing*28,player.y+20,54,48,1.64f,.3f,.5f,HitReaction.Hurt,true,0,750,2.5f,6.94f);
            }
            if(clip=="bm-dash-air-xz"&&player.clock>=BladeMasterAirWaveStart&&bmCommandEvents.Add("air-wave")){
                // Keep the command's horizontal reach over the source dummy's
                // 0.30 second flight and carry its attack box with the crescent.
                var a=SpawnBladeMasterCommandArea("bm-command-air-wave",player.x+player.facing*28,player.y+20,68,44,.86f,.30f,.075f,HitReaction.Hurt,false,750,200,2.92f,4.25f);
                a.vx=player.facing*225;
                a.vy=225*(float)Math.Tan(BladeMasterAirWaveAngle*Math.PI/180);
            }
        }
        void BladeMasterCommandLanding()
        {
            // The physics step can move the entire last segment and enter the
            // landing state before the next command tick checks the Nasod hand.
            if(IsBladeMaster&&actionCommand!=null&&actionCommand.clip=="bm-dash-air-z3"&&player.clock>=actionTiming.hitStart)
                ResolveCalibratedContacts(actionTiming,DamageStage(actionTiming.command,player.clock));
            FinishBladeMasterEchoSegment();
        }
        Effect bmDiveTravelEcho;
        void FinishBladeMasterEchoSegment(){
            if(bmDiveTravelEcho==null)return;
            bmDiveTravelEcho.offsetX=player.x-bmDiveTravelEcho.x;
            bmDiveTravelEcho.offsetY=player.y-bmDiveTravelEcho.y;
            bmDiveTravelEcho=null;
        }
        void TickBladeMasterSkill(float dt,Input input)
        {
            // The hyper's timed middle and finale effects are global-time events.
            bool extremeTimed=actionSkill.id=="bm-extreme-blade"&&player.clip!="bm-extreme-ready";
            skillPreviousTime=skillPhaseTime;skillPhaseTime+=dt*(extremeTimed?1:BladeMasterActionTempo);player.clock=skillPhaseTime;
            if(BmSkillInvulnerable)player.invincible=Math.Max(player.invincible,dt+.01f);
            string id=actionSkill.id;
            if(id!="bm-sonic-slash")ApplyBmSkillMotion(dt);
            if(id=="bm-shadow-step"){
                if(skillPhase=="cast"&&(input.attack||presses.Count>0&&presses.Peek().button=='Z')){
                    if(presses.Count>0&&presses.Peek().button=='Z')presses.Dequeue();
                    BeginBmPhase("thrust","bm-shadow-step-thrust");return;
                }
                if(skillPhase=="thrust"&&SkillEvent("thrust",.01f/1.25f))EmitBmStrike(id,1,40,28,84,50,5.3f,.3f/1.25f);
            }else if(id=="bm-maximum-cannon"||id=="bm-cannon-blade"){
                bool big=id=="bm-cannon-blade";
                if(SkillEvent("fire",big?.5f:.37f/1.25f)){EmitBmStrike(id,0,35,30,big?90:55,big?65:44,big?3.39f:1.97f,1.02f,big?.10f:.20f,big?220:0,0,HitReaction.Hurt,true);}
            }else if(id=="bm-shockwave-divider"||id=="bm-shockwave-cutter"){
                player.vy=0;if(SkillEvent("wave",id=="bm-shockwave-divider"?.65f:.55f))EmitBmStrike(id,0,38,32,85,60,id=="bm-shockwave-divider"?2.54f:2.16f,1.2f,.02f,260,id=="bm-shockwave-divider"?145:0,HitReaction.Launch);
            }else if(id=="bm-sonic-slash"){
                if(skillPhaseTime<BmSonicFinishStart&&!Grounded(player)){FinishSkill();return;}
                player.superArmor=Math.Max(player.superArmor,dt+.01f);
                if(skillPhaseTime<BmSonicFinishStart){
                    int loop=Math.Min(6,(int)(skillPhaseTime/BmSonicLoopDuration));
                    player.vx=player.facing*(SkillEvent("loop-motion"+loop,loop*BmSonicLoopDuration)?700:150)*NativeToLogical*BladeMasterActionTempo;
                }else if(SkillEvent("finish-motion",BmSonicFinishStart))player.vx=player.facing*500*NativeToLogical*BladeMasterActionTempo;
                // Each source LOOP creates a fresh damage effect. Its first
                // contact is .01 + .05s, then it repeats after .15s.
                for(int i=0;i<7;i++)for(int j=0;j<2;j++)if(SkillEvent("hit"+(i*2+j),i*BmSonicLoopDuration+.06f+j*.15f))EmitBmStrike(id,i*2+j,42,28,105,64,.8f,.06f);
                if(SkillEvent("finish",BmSonicFinishStart+.4f/1.25f))EmitBmStrike(id,14,48,28,112,64,.4f,.066f/1.25f);
            }else if(id=="bm-bloody-accel"||id=="bm-giga-drive"){
                bool bloody=id=="bm-bloody-accel";
                if(SkillEvent("burst",bloody?.16f:.95f))EmitBmStrike(id,0,0,28,210,100,bloody?28.75f:20.87f);
                if(SkillEvent("self-buff",bloody?1:1.1f)){if(bloody)BloodyAccelRemaining=30;else GigaDriveRemaining=20;}
            }else if(id=="bm-hypersonic-stab"){
                if(BmSourceTime>=.7f&&BmSourceTime<1)player.vx=player.facing*280*BladeMasterActionTempo;else if(BmSourceTime>=1)player.vx=0;
                // CREATE_DAMAGE_EFFECT opens .001 + .5 global seconds after
                // each real dash contact. It is not .5 animation seconds.
                if(BmSourceTime>=.6f&&BmSourceTime<=.94f)MarkBmDashTargets(id,.501f,skillAwakened?5.54f:28.93f,skillAwakened?10:2,.1f);
                if(SkillEvent("blade-ready",.01f/1.625f))SkillVisual(id,21,.79f/1.625f/BladeMasterActionTempo,player.x,player.y+28,1,1,true,0,28);
                if(SkillEvent("rush-visual",.8f/1.625f))SkillVisual(id,20,.36f,bmCastX+player.facing*48,bmCastY+26,1,1);
            }else if(id=="bm-finishing-slash"){
                if(skillPhaseTime>=.2f&&skillPhaseTime<=.42f)MarkBmDashTargets(id,.2f,1.43f,6,.08f);
                if(SkillEvent("rush-visual",.25f/1.2f))SkillVisual(id,20,.45f,player.x,player.y+24,1,1);
            }else if(id=="bm-extreme-blade"){
                if(player.clip=="bm-extreme-ready"){
                    if(skillPhaseTime>=skillPhaseDuration){BeginBmPhase("space","bm-extreme-attack");return;}
                }else if(player.clip=="bm-extreme-attack"){
                    if(SkillEvent("rift",.01f))StartExtremeBladeField(id);
                    if(skillPhaseTime>=1){
                        BeginBmPhase("finish","bm-extreme-finish");
                        SkillVisual(id,3,.66f,bmExtremeZoneX,bmExtremeZoneY,1,1);
                        return;
                    }
                }else if(SkillEvent("finish",.66f))
                    EmitBmStrike(id,2,(bmExtremeZoneX-player.x)*player.facing,bmExtremeZoneY-player.y-ExtremeBladeLift+62,
                        ExtremeBladeSpan,ExtremeBladeSpan,46.5f,.5f,0,0,0,HitReaction.Launch);
            }else if(id=="bm-wolf-fang"){
                if(player.clip=="bm-wolf-start"){
                    if(skillPhaseTime>=.01f&&!bmCastHit)foreach(var victim in enemies){
                        if(!victim.active||victim.dormant||victim.hp<=0||victim.passive&&!IsRegionHitFixture(victim))continue;
                        bool contact=actionTiming.geometry!=null&&actionTiming.geometry.Count>0?
                            SweptGeometryIntersects(victim,skillPreviousTime,skillPhaseTime,actionTiming,"Lhand1",bmWolfFromX,bmWolfFromY):
                            skillPhaseTime>=.05f&&AreaIntersects(victim,player.x+player.facing*12-16,player.y+6,player.x+player.facing*12+16,player.y+50);
                        if(!contact)continue;var b=EnemyBlockingBounds(victim);
                        EmitBmStrike(id,0,((b.left+b.right)*.5f-player.x)*player.facing,(b.bottom+b.top)*.5f-player.y,Math.Max(30,b.right-b.left),Math.Max(40,b.top-b.bottom),4.58f,.01f,0,0,0,HitReaction.Hurt,false,victim);break;
                    }
                    // Use this leap's last claw sample, even after a previous command
                    // ended elsewhere or the first skill in a room started at spawn.
                    bmWolfFromX=player.x;bmWolfFromY=player.y;
                    if(bmCastHit){BeginBmPhase("caught","bm-wolf-hit");return;}
                    if(skillPhaseTime>=BmPhaseRecoveryTime&&Grounded(player)){BeginBmPhase("miss-land","bm-wolf-miss-land");return;}
                    return;
                }
                if(player.clip=="bm-wolf-hit"){
                    for(int i=0;i<2;i++)if(SkillEvent("fang"+i,(.567f+i*.003f)/.8f))EmitBmStrike(id,i+1,35,28,110,75,6.87f);
                    if(skillPhaseTime>=BmPhaseRecoveryTime&&Grounded(player)){BeginBmPhase("land","bm-wolf-land");return;}
                    return;
                }
                if(player.clip=="bm-wolf-miss-land"&&skillPhaseTime>=BmRecoveryTime){
                    float before=mana;
                    mana=Math.Min(MaxMana,mana+40);
                    SpawnRecoveryNumber(false,mana-before,false);
                    FinishBmSkill(input);return;
                }
            }else if(id=="bm-flame-sword"){
                if(SkillEvent("slash",.245f))EmitBmStrike(id,0,42,28,105,62,6.81f);
                if(SkillEvent("fire",.26f))EmitBmStrike(id,1,60,22,90,52,.99f,2.01f,.25f,0,0,HitReaction.Hurt,true);
            }else if(id=="bm-seven-burst"){
                if(SkillEvent("fire",1f/1.25f)){
                    EmitBmStrike(id,0,35,28,70,55,4.89f,.24f,0,260,0,HitReaction.Hurt,true);
                    bmStrikes[bmStrikes.Count-1].sevenProjectile=true;
                }
            }else{
                int count=id=="bm-finishing-slash"?6:id=="bm-seven-burst"?7:id=="bm-berserker-blade"||id=="bm-power-assault"?3:id=="bm-flame-sword"?4:1;
                float spacing=id=="bm-seven-burst"?.21f:id=="bm-finishing-slash"?.08f:id=="bm-berserker-blade"?.13f/1.15f:.16f;
                float first=id=="bm-fatal-wound"||id=="bm-flame-sword"?.245f:id=="bm-cut-tendon"?.29f:id=="bm-armor-crash"?.36f:id=="bm-berserker-blade"?.6f/1.15f:id=="bm-seven-burst"?.8f:id=="bm-finishing-slash"?.4f:.36f;
                for(int i=0;i<count;i++)if(SkillEvent("hit"+i,first+i*spacing)){
                    float coefficient=id=="bm-finishing-slash"?1.43f:id=="bm-seven-burst"?4.89f:id=="bm-berserker-blade"?7.09f:id=="bm-power-assault"?4.35f:id=="bm-armor-crash"?6.72f:id=="bm-fatal-wound"?5.04f:id=="bm-cut-tendon"?10.89f:i==0?6.81f:.99f;
                    bool fire=id=="bm-seven-burst"||id=="bm-flame-sword";
                    EmitBmStrike(id,i,fire?55+i*12:42,28,id=="bm-seven-burst"?155:105,fire?78:62,coefficient,.12f,0,0,0,HitReaction.Hurt,fire);
                }
            }
            bool intermediate=id=="bm-extreme-blade"&&player.clip!="bm-extreme-finish";
            float end=id=="bm-sonic-slash"?skillPhaseDuration:BmCurrentSource==null?skillPhaseDuration:BmCurrentSource.duration*.9f;
            if(id=="bm-shadow-step"&&skillPhase=="cast")end=.6f;
            if(!intermediate&&(skillPhaseTime>=end||WantsSkillRecovery(input)))FinishBmSkill(input);
        }
        void ApplyBladeMasterInjury(Enemy enemy,float power)
        {
            if(enemy==null||enemy.hp<=0)return;var d=Debuff(enemy);
            d.injuryPower=d.injury>0?Math.Max(d.injuryPower,power):power;
            // Reapplying the source interval buff extends its lifetime without
            // postponing the next tick; otherwise continuous hits suppress DOT.
            if(d.injury<=0)d.injuryTick=1;d.injury=5;
        }
        void ApplyBladeMasterHitReward(Enemy enemy,int damage)
        {
            if(!IsBladeMaster||BloodyAccelRemaining<=0||damage<=0||bmSpecialDamage)return;
            float before=player.hp;
            player.hp=Math.Min(player.maxHp,player.hp+damage*.113f);
            SpawnRecoveryNumber(true,player.hp-before,false);
            ApplyBladeMasterInjury(enemy,.1f);
        }
    }
}
