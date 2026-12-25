using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
namespace ElswordPixel {
 [Serializable] public sealed class CoreHardIrProgramV21 {public string name,instructionsSha256;public int prototype,parameters;public int[] words;public double[] numbers;public string[] strings;}
 [Serializable] public sealed class CoreHardIrBindingV21 {public string state,callback;}
 [Serializable] public sealed class CoreHardChoiceV21 {public string state,kind,target,condition;public int order;public float rate,sourceNear;}
 [Serializable] public sealed class CoreHardCallbackMeleeV21 {public CoreHardBattlePlaneStateV21 source;public bool sourcePress;public float sourcePressDuration;public bool sourceScaleNumericBound;}
 [Serializable] public sealed class CoreHardCallbackStartV21 {public int index;public float[] xyz;}
 [Serializable] public sealed class CoreHardCallbackBoneV21 {public string state,bone,branchScope;public float at;public int frame;public float[] sourceModelXYZ,projectedLocalXYZ;}
 [Serializable] public sealed class CoreHardCallbackDocumentV21 {public string schema,sourceDifficulty,dungeonId,sourceRulesSha256,sourceIrSha256,battlePlaneSha256,clockPolicy,rngPolicy,servicePolicy,schedulerPolicy,pressPolicy;public int npcLevel,difficultyValue;public bool enabled,runtimeAdmitted,nativeExecuted,nativeEquivalent,productionBalanceApproved;public CoreHardIrProgramV21[] programs;public CoreHardIrBindingV21[] frames,ends;public CoreHardChoiceV21[] choices;public NpcMechanismStateRule[] cooldowns;public CoreHardCallbackMeleeV21[] melee;public CoreHardCallbackStartV21[] starts;public CoreHardCallbackBoneV21[] bones;}
 [Serializable] public sealed class CoreHardCallbackEventV21 {public int sequence,room,actorSerial,instruction;public string kind,callback,state,target,arguments,hold;public float sourceTime,time,value;public bool accepted;}
 public sealed partial class GameModel {
  CoreHardCallbackDocumentV21 coreHardCallbacksV21;int coreHardCallbackSequenceV21;float coreHardPressUntilV21;readonly Dictionary<Enemy,CoreHardCallbackActorV21> coreHardCallbackActorsV21=new Dictionary<Enemy,CoreHardCallbackActorV21>();
  sealed class CoreHardCallbackActorV21 {internal readonly int[] ints=new int[16];internal readonly bool[] flags=new bool[16];internal readonly HashSet<int> damageIssued=new HashSet<int>();internal float decision;}
  public readonly List<CoreHardCallbackEventV21> coreHardCallbackEventsV21=new List<CoreHardCallbackEventV21>();public Func<int> CoreHardCallbackRandomOverrideV21;public int CoreHardCallbackRandomDrawsV21{get;private set;}
  public bool CoreHardCallbacksConfiguredV21{get{return coreHardCallbacksV21!=null;}}public float CoreHardPressRemainingV21{get{return coreHardCallbacksV21==null?0:Math.Max(0,coreHardPressUntilV21-elapsed);}}public bool CoreHardPressScaleHeldV21{get{return CoreHardPressRemainingV21>0;}}
  CoreHardCallbackActorV21 CoreHardCallbackActorDataV21(Enemy e){CoreHardCallbackActorV21 a;if(!coreHardCallbackActorsV21.TryGetValue(e,out a)){a=new CoreHardCallbackActorV21();coreHardCallbackActorsV21[e]=a;}return a;}
  public int CoreHardCallbackUserIntV21(Enemy e,int index){return coreHardCallbacksV21==null||e==null||index<0||index>=16?0:CoreHardCallbackActorDataV21(e).ints[index];}public bool CoreHardCallbackUserFlagV21(Enemy e,int index){return coreHardCallbacksV21!=null&&e!=null&&index>=0&&index<16&&CoreHardCallbackActorDataV21(e).flags[index];}
  const string CoreHardCallbacksReceiptExpectedV21="59c6c9e787932a56862d39ae89039d6bd50c50d0f2288e76ed76be27179b0f04";
  static string CoreHardCallbackDoubleV21(double v){return BitConverter.DoubleToInt64Bits(v).ToString("X16");}
  static string CoreHardCallbacksReceiptV21(CoreHardCallbackDocumentV21 d){var r=new List<string>{d.schema,d.sourceDifficulty,d.dungeonId,d.sourceRulesSha256,d.sourceIrSha256,d.battlePlaneSha256,d.clockPolicy,d.rngPolicy,d.servicePolicy,d.schedulerPolicy,d.pressPolicy,d.npcLevel.ToString(),d.difficultyValue.ToString()};
   foreach(var p in d.programs){r.AddRange(new[]{p.name,p.instructionsSha256,p.prototype.ToString(),p.parameters.ToString()});foreach(int w in p.words)r.Add(unchecked((uint)w).ToString("X8"));foreach(double n in p.numbers)r.Add(CoreHardCallbackDoubleV21(n));r.AddRange(p.strings);}
   foreach(var b in d.frames)r.AddRange(new[]{b.state,b.callback});foreach(var b in d.ends)r.AddRange(new[]{b.state,b.callback});foreach(var c in d.choices)r.AddRange(new[]{c.state,c.kind,c.target,c.condition,c.order.ToString(),CoreHardBitsV21(c.rate),CoreHardBitsV21(c.sourceNear)});
   foreach(var c in d.cooldowns)r.AddRange(new[]{c.npc,c.state,c.sourceAnimation,c.sourceIndex.ToString(),CoreHardBitsV21(c.duration),CoreHardBoolV21(c.loop),CoreHardBitsV21(c.cooldown),CoreHardBoolV21(c.cooldownExplicit),CoreHardBitsV21(c.initialElapsed),CoreHardBoolV21(c.initialElapsedExplicit)});
   foreach(var m in d.melee){var s=m.source;r.AddRange(new[]{s.sourceHelperReceipt,CoreHardBoolV21(m.sourcePress),CoreHardBitsV21(m.sourcePressDuration),CoreHardBoolV21(m.sourceScaleNumericBound)});CoreHardBattlePlaneStateFieldsV21(r,s.state,s.sourceAnimation,s.duration,s.sourceAnimSpeed,s.sourceHitWindows,s.sourceDamageChanges);}
   foreach(var s in d.starts){r.Add(s.index.ToString());foreach(float q in s.xyz)r.Add(CoreHardBitsV21(q));}foreach(var b in d.bones){r.AddRange(new[]{b.state,b.bone,b.branchScope,CoreHardBitsV21(b.at),b.frame.ToString()});foreach(float q in b.sourceModelXYZ)r.Add(CoreHardBitsV21(q));foreach(float q in b.projectedLocalXYZ)r.Add(CoreHardBitsV21(q));}return CoreHardBattlePlaneHashV21(r);
  }
  bool CoreHardCallbackCooldownsReadyV21(){if(coreHardCallbacksV21==null)return false;foreach(var c in coreHardCallbacksV21.cooldowns){NpcMechanismStateRule q;if(!npcMechanismRules.TryGetValue(c.npc+"/"+c.state,out q)||q.sourceIndex!=c.sourceIndex||q.sourceAnimation!=c.sourceAnimation||q.duration!=c.duration||q.loop!=c.loop||q.cooldown!=c.cooldown||q.cooldownExplicit!=c.cooldownExplicit||q.initialElapsed!=c.initialElapsed||q.initialElapsedExplicit!=c.initialElapsedExplicit)return false;}return true;}
  public void SetCoreHardCallbacksV21(CoreHardCallbackDocumentV21 d){if(d!=null){if(coreHardV21==null||!CoreHardProtectionConfiguredV21||!CoreHardBattlePlaneConfiguredV21||d.schema!="core-hard-source-callbacks-v21"||d.sourceDifficulty!="Hard"||d.dungeonId!="DI_ALTERA_CORE_HARD"||d.npcLevel!=37||d.difficultyValue!=1||d.runtimeAdmitted||d.nativeExecuted||d.nativeEquivalent||d.productionBalanceApproved||!d.enabled||d.programs==null||d.programs.Length!=25||d.melee==null||d.melee.Length!=6||CoreHardCallbacksReceiptV21(d)!=CoreHardCallbacksReceiptExpectedV21)throw new ArgumentException("Changed exact Core Hard callback/IR/adapter contract");foreach(var m in d.melee){NpcStateDefinition state;if(!npcStates.TryGetValue("NUI_NASOD_KING/"+m.source.state,out state)||CoreHardBattlePlaneHelperReceiptV21(state)!=m.source.sourceHelperReceipt||m.sourceScaleNumericBound||m.source.nativeParity)throw new ArgumentException("Changed source additional melee helpers/unproven PRESS scale");var a=new List<string>();var b=new List<string>();var s=m.source;CoreHardBattlePlaneStateFieldsV21(a,s.state,s.sourceAnimation,s.duration,s.sourceAnimSpeed,s.sourceHitWindows,s.sourceDamageChanges);CoreHardBattlePlaneStateFieldsV21(b,state.id,state.sourceAnimation,state.duration,state.sourceAnimSpeed,state.hits,state.damageChanges);if(CoreHardBattlePlaneHashV21(a)!=CoreHardBattlePlaneHashV21(b))throw new ArgumentException("Changed source extra melee clock/window");}}
   coreHardCallbacksV21=d;ClearCoreHardCallbackRoomV21();coreHardCallbackEventsV21.Clear();ResetCoreHardIrRequestsV21();coreHardCallbackSequenceV21=0;CoreHardCallbackRandomDrawsV21=0;if(d!=null&&!CoreHardCallbackCooldownsReadyV21()){coreHardCallbacksV21=null;throw new ArgumentException("Missing exact original25King cooldown states");}}
  void ClearCoreHardCallbacksV21(){coreHardCallbacksV21=null;ClearCoreHardCallbackRoomV21();coreHardCallbackEventsV21.Clear();ResetCoreHardIrRequestsV21();coreHardCallbackSequenceV21=0;CoreHardCallbackRandomDrawsV21=0;}
  void ClearCoreHardCallbackRoomV21(){ClearCoreKingSpell();coreHardCallbackActorsV21.Clear();coreHardPressUntilV21=0;ClearCoreHardIrGlobalsV21();}
  void OnCoreHardCallbackEnteredV21(Enemy e,NpcStateDefinition s){if(coreHardCallbacksV21==null||e.sourceNPC!="NUI_NASOD_KING")return;var a=CoreHardCallbackActorDataV21(e);a.damageIssued.Clear();a.decision=0;
   // The last extractor can force KNOCKDOWN before SPELLATTACK_STATE_END.
   // Never carry a selected element or a partial volley into a new phase.
   a.ints[2]=a.ints[3]=0;
   ClearCoreKingSpell();
  }
  bool CoreHardCallbackScopeV21(Enemy e){if(coreHardCallbacksV21==null||!CoreHardBattlePlaneActorV21(e))return false;if(CoreHardCallbackCooldownsReadyV21())return true;if(CoreHardOnceV21(e,"callback-cooldown-binding-HOLD"))CoreHardCallbackEventV21("HOLD-missing-exact25cooldowns",e,"source-state-queue",e.npcTime,null,null,"Removed/changed source cooldown sidecar: callback controller stays inactive; no fallback direct state entry");return false;}
  public bool TryGetCoreHardCallbackBattlePlaneV21(Enemy e,out float rx,out float ry,out float ux,out float uy,out float depth){if(TryGetCoreHardBattlePlaneV21(e,out rx,out ry,out ux,out uy,out depth))return true;return CoreHardCallbackScopeV21(e)&&(Array.Find(coreHardCallbacksV21.melee,m=>m.source.state==e.npcState)!=null||Array.Find(coreHardCallbacksV21.frames,b=>b.state==e.npcState)!=null||e.npcState=="NASOD_KING_COMBOREADY");}
  void CoreHardCallbackEventV21(string kind,Enemy e,string callback,float at,string target=null,string args=null,string hold=null,int pc=-1,float value=0,bool accepted=false){if(coreHardCallbackEventsV21.Count>=4096)coreHardCallbackEventsV21.RemoveAt(0);coreHardCallbackEventsV21.Add(new CoreHardCallbackEventV21{sequence=++coreHardCallbackSequenceV21,room=room,actorSerial=NpcSoundActorId(e),state=e.npcState,kind=kind,callback=callback,sourceTime=at,time=elapsed,target=target,arguments=args,hold=hold,instruction=pc,value=value,accepted=accepted});}
  bool CoreHardCallbackEnterV21(Enemy e,string target){NpcStateDefinition s;if(!CoreHardCallbackScopeV21(e)||!npcStates.TryGetValue(e.sourceNPC+"/"+target,out s))return false;return TryEnterNpcState(e,s);}
  int CoreHardCallbackRandomV21(){int value;if(CoreHardCallbackRandomOverrideV21!=null)value=CoreHardCallbackRandomOverrideV21();else{NpcRoll();value=(int)(npcRandom&0x7fffffffu);}if(value<0)throw new InvalidOperationException("Explicit2D GetRandVal adapter requires nonnegative int31");CoreHardCallbackRandomDrawsV21++;return value;}
  void AdvanceCoreHardCallbacksV21(Enemy e,NpcStateDefinition s,float from,float to,float packetStart){if(!CoreHardCallbackScopeV21(e)||e.hp<=0)return;
   if(s.id==CoreKingSpell)PrepareCoreKingWave(e,from,to);
   var binding=Array.Find(coreHardCallbacksV21.frames,b=>b.state==s.id);if(binding!=null)RunCoreHardIrV21(binding.callback,e,from,to);AdvanceCoreHardAdditionalMeleeV21(e,s,from,to,packetStart);}
  bool CoreHardCallbackTransitionV21(Enemy e,NpcStateDefinition s,float from,float to){if(!CoreHardCallbackScopeV21(e)||e.hp<=0)return false;
   if(!s.loop&&from<s.duration&&to>=s.duration){var b=Array.Find(coreHardCallbacksV21.ends,q=>q.state==s.id);if(b!=null){RunCoreHardIrV21(b.callback,e,from,to);if(e.npcState!=s.id)return true;}}
   if(!CoreHardActorShownV21(e)||player.hp<=0)return false;var actor=CoreHardCallbackActorDataV21(e);actor.decision+=Math.Max(0,to-from);if(actor.decision+1e-7f<s.interval)return false;actor.decision%=s.interval;foreach(var c in coreHardCallbacksV21.choices){if(c.state!=s.id||c.kind=="SCT_MOTION_END")continue;bool condition;if(c.kind=="SCT_CONDITION_FUNCTION")condition=Convert.ToBoolean(RunCoreHardIrV21(c.condition,e,from,to));else{float dx=(player.x-e.x)/.28f,dy=(player.y-e.y)/.28f;condition=dx*dx+dy*dy<=c.sourceNear*c.sourceNear&&(c.rate>=100||NpcRoll()<c.rate);}if(!condition)continue;bool accepted=CoreHardCallbackEnterV21(e,c.target);CoreHardCallbackEventV21("source-choice-request",e,c.condition,to,c.target,null,null,-1,0,accepted);if(accepted)return true;}return false;
  }
  void CoreHardApplyPressV21(Enemy e,float duration,float at){coreHardPressUntilV21=Math.Max(coreHardPressUntilV21,elapsed+duration);CoreHardCallbackEventV21("source-PRESS-attack-lock",e,"DAMAGE_DATA.BUFF_FACTOR",at,"BTI_DEBUFF_PRESS","RATE=1;BFT_TIME=4;BBT_ATTACK_IMPOSSIBLE;BBT_CHANGE_UNIT_SCALE={} remains unknown numerical scale","Native scale defaults/registration resistance/material remain unproven; explicit2D new-input attack lock only",-1,duration,true);}
  Input CoreHardFilterPressInputV21(Input input){if(CoreHardPressRemainingV21<=0)return input;presses.Clear();skillBuffered=-1;skillBufferTime=0;return new Input{move=input.move,drop=input.drop,dash=input.dash,dashPressed=input.dashPressed,jump=input.jump,potion=input.potion,potionPressedMask=input.potionPressedMask,awaken=input.awaken};}
  void AdvanceCoreHardAdditionalMeleeV21(Enemy e,NpcStateDefinition s,float from,float to,float packetStart){
   var rule=Array.Find(coreHardCallbacksV21.melee,m=>m.source.state==s.id);
   if(rule==null||s.hits.Length==0||to<s.hits[0].start||from>s.hits[s.hits.Length-1].end)return;
   // Only the double slam changes from HT_NASOD_KING to HT_GROUND_HIT.
   // The single-hand sweeps and the pressing combo keep their local hit volumes.
   int quake=s.id=="NASOD_KING_ATTACK2"?Array.FindIndex(s.hits,h=>h.damageProfile=="DAMAGE_DATA_LAST"):-1;
   var issued=CoreHardCallbackActorDataV21(e).damageIssued;
   var points=new SortedSet<float>{from,to};
   foreach(var c in s.damageChanges)if(c.time>=from&&c.time<=to)points.Add(c.time);
   foreach(var h in s.hits){
    if(h.start>=from&&h.start<=to)points.Add(h.start);
    if(h.end>=from&&h.end<=to)points.Add(h.end);
   }
   var times=new List<float>(points);
   var profile=NpcProfile(e);
   void Strike(int index,float at,float x,float y,float z){
    var hit=s.hits[index];
    int damage=(int)Math.Round(profile.physicalAttack*hit.physical+profile.magicAttack*hit.magic);
    int dealt=ApplyEnemyAttackToPlayer(damage,e.x,hit.reaction,hit.launch);
    if(dealt<=0)return;
    float next=hit.repeat?at+hit.repeatGap:float.PositiveInfinity;
    for(int j=0;j<e.npcNextHits.Length;j++)e.npcNextHits[j]=next;
    if(!PlayerHasSuperArmor&&player.state!=CombatState.Knockdown&&player.state!=CombatState.GettingUp)player.vx=hit.push;
    e.hitPause=Math.Max(e.hitPause,hit.stopAttacker);
    hitstop=Math.Max(hitstop,hit.stopDefender);
    RecordCoreHardBattlePlaneV21("source-melee-hit",e,hit,index,packetStart+at-from,at,dealt,x,y,z);
    if(rule.sourcePress)CoreHardApplyPressV21(e,rule.sourcePressDuration,at);
   }
   for(int segment=0;segment<times.Count;segment++){
    float lo=times[segment],hi=segment+1<times.Count?times[segment+1]:lo;
    for(int i=0;i<s.damageChanges.Length;i++){
     var c=s.damageChanges[i];
     if(c.time!=lo||!(from<c.time&&c.time<=to)||!issued.Add(i))continue;
     // A successful non-repeating fist hit already consumed this slam, even
     // under super armor. Read the hit list before the source callback clears it.
     bool struckByFist=quake>=0&&float.IsPositiveInfinity(e.npcNextHits[0]);
     if(c.clearHitList){
      for(int j=0;j<e.npcNextHits.Length;j++)e.npcNextHits[j]=float.NegativeInfinity;
      RecordCoreHardBattlePlaneV21("source-clear-hit-list",e,null,-1,packetStart+c.time-from,c.time,0,0,0,0,c.damageProfile);
     }
     RecordCoreHardBattlePlaneV21("source-damage-phase",e,null,-1,packetStart+c.time-from,c.time,0,0,0,0,c.damageProfile);
     // Test footing once at the 3.0s impact. Landing or losing immunity in
     // the remaining 0.1s of the animation cannot cause a delayed quake hit.
     if(quake>=0&&c.damageProfile==s.hits[quake].damageProfile&&!struckByFist&&Grounded(player))
      Strike(quake,c.time,player.x,player.y,0);
    }
    float at=lo;
    while(true){
     for(int i=0;i<s.hits.Length;i++){
      var h=s.hits[i];
      if(i==quake||h.nextDamageCallbackPending||at<h.start||at>h.end||at<e.npcNextHits[i])continue;
      if(CoreHardBattlePlaneContactV21(e,s,at,out float x,out float y,out float z))Strike(i,at,x,y,z);
     }
     if(at>=hi)break;
     at=Math.Min(hi,at+1f/120);
    }
   }
  }
 }
}
