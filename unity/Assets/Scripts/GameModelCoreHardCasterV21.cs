using System;
using System.Collections.Generic;
using System.Globalization;
namespace ElswordPixel {
 public sealed partial class GameModel {
  sealed class CoreHardCasterRuntimeV21 {internal CoreHardClosureRuleV21 rule;internal int request,line,successes;internal float vy,lastContact,planarSpeed=1;internal bool locked,touching,blockedLogged,settled;}
  readonly Dictionary<NpcEffectInstance,CoreHardCasterRuntimeV21> coreHardCastersV21=new Dictionary<NpcEffectInstance,CoreHardCasterRuntimeV21>();readonly Dictionary<int,NpcEffectInstance> coreHardCasterRequestsV21=new Dictionary<int,NpcEffectInstance>();readonly Dictionary<string,CoreHardLocalLandV21> coreHardRandomLandCacheV21=new Dictionary<string,CoreHardLocalLandV21>();
  public bool IsCoreHardCasterV21(NpcEffectInstance fx){return fx!=null&&coreHardCastersV21.ContainsKey(fx);}
  // The throne fires through the lane from far behind it. Its bright trail
  // is in the background. Only the broad section crossing the lane can hit.
  internal readonly struct KingLaserSection {
   internal const float Radius=66;
   internal readonly float topX,topY,bottomX,bottomY;
   internal KingLaserSection(float x0,float y0,float x1,float y1){
    topX=x0;topY=y0;bottomX=x1;bottomY=y1;
   }
   internal float X(float y){return bottomX+(topX-bottomX)*Clamp((y-bottomY)/(topY-bottomY),0,1);}
   internal bool Contact(float px,float py,out float x,out float y){
    // Clip a standing hurt box against the beam's two sides and round caps.
    float low=Math.Max(bottomY,py),high=Math.Min(topY,py+42);
    float center=low>high?Clamp(py, bottomY,topY):low;
    if(low<=high&&Math.Abs(topX-bottomX)>.001f)
     center=Clamp(bottomY+(px-bottomX)*(topY-bottomY)/(topX-bottomX),low,high);
    float cx=X(center);
    x=Clamp(cx,px-9.8f,px+9.8f);y=Clamp(center,py,py+42);
    float dx=cx-x,dy=center-y;
    return dx*dx+dy*dy<=Radius*Radius;
   }
  }
  internal KingLaserSection KingLaserSweep(NpcEffectInstance fx,float age){
   // The mesh expands over its first two frames, then carries out the
   // left-to-right swing over 1.75 s. Sampling during charge used to skip
   // the leftmost part of that swing before the damage window even opened.
   var sample=CoreHardCasterSampleV21(fx,1f/30+Math.Max(0,age-fx.definition.damageFrom));
   float reach=sample.lines[3]*sample.x*fx.ownerScale;
   float bottom=fx.y+sample.lines[4]*sample.y*fx.ownerScale;
   // Project the far end onto the actual arena. Leave a refuge beyond the
   // beam at both walls, and room to jump above it from the top platform.
   float left=float.PositiveInfinity,right=float.NegativeInfinity;
   foreach(var s in CurrentRoom.surfaces)if(!s.npcOnly&&!s.hamelDisabled){
    left=Math.Min(left,s.x1);right=Math.Max(right,s.x2);
   }
   float half=(right-left)*.5f;
   float target=left+half+(half-126)*Clamp(reach/1092f,-1,1);
   return new KingLaserSection(target+(fx.x-target)*.12f,fx.y,target,bottom);
  }
  public int CoreHardCasterLiveCountV21{get{int n=0;foreach(var p in coreHardCastersV21)if(!p.Key.ended)n++;return n;}}
  void ClearCoreHardCasterWorldV21(){foreach(var p in coreHardCastersV21){var fx=p.Key;if(!fx.ended){if(npcEffects.Contains(fx))npcEffectLiveCount--;fx.ended=true;EndNpcEffectSounds(fx);TraceNpcEffect("owner-world-end",fx);}}coreHardCastersV21.Clear();coreHardCasterRequestsV21.Clear();coreHardRandomLandCacheV21.Clear();}
  void RemoveCoreHardCasterV21(NpcEffectInstance fx){coreHardCastersV21.Remove(fx);}
  static float CoreHardSourceAngleV21(CoreHardIrArgumentV21 arg,int axis){if(arg==null||arg.kind!="vector"||arg.values==null||arg.values.Length<3)return 0;var v=arg.values[axis];if(v.kind=="number")return(float)v.number;string s=v.text??"";s=s.Replace(axis==1?"GetRotateDegree(nil).y":"GetRotateDegree(nil).z","").Trim('(',')');if(s.Length==0)return 0;float n;if(!float.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out n))throw new InvalidOperationException("Unbound exact Core source planar angle expression "+v.text);return n;}
  void ConsumeCoreHardLocalRequestV21(Enemy owner,CoreHardNativeRequestV21 req,float bornAt){
   if(!CoreHardClosureScopeV21()||owner==null||owner.sourceNPC!="NUI_NASOD_KING"||owner.encounterIndex!=0)return;
   if(req.method=="SetLockOn"){if(req.arguments.Length!=3)return;string handle=req.arguments[1].text??"";int marker=handle.IndexOf('#'),end=handle.IndexOf('/');int id;if(marker<0||end<=marker||!int.TryParse(handle.Substring(marker+1,end-marker-1),out id))return;NpcEffectInstance fx;CoreHardCasterRuntimeV21 a;if(coreHardCasterRequestsV21.TryGetValue(id,out fx)&&coreHardCastersV21.TryGetValue(fx,out a)&&!fx.ended){a.locked=true;CoreClosureEventV21("local-real-effect-lock",owner,fx,req.id,"SetLockOn",0,true,"Single liveplayer adapter; source selector="+req.arguments[2].number,bornAt);}return;}
   if(req.method=="CreateNPCReq_LUA"){QueueCoreHardAttack2BirthV21(owner,req,bornAt);return;}
   if(req.method!="CreateInstance_LUA"&&req.method!="CreateInstance_LUA2")return;var rule=Array.Find(coreHardClosureV21.rules,r=>r.id==req.template);if(rule==null)return;if(req.arguments==null||req.arguments.Length<5||req.arguments[3].kind!="vector")throw new InvalidOperationException("Changed exact Core source effect request shape");var vector=req.arguments[3];CoreHardLocalLandV21 land=null;float x=0,y=0,z=0;
   if(vector.text.StartsWith("original-GetStartPosition#",StringComparison.Ordinal)){int index=int.Parse(vector.text.Substring(vector.text.IndexOf('#')+1),CultureInfo.InvariantCulture);var start=Array.Find(coreHardClosureV21.starts,s=>s.start==index);if(start==null)throw new InvalidOperationException("Unknown exact original Core start");x=start.x;y=start.y;z=start.z;land=new CoreHardLocalLandV21{x=x,y=y,z=z,line=start.line,sourceXYZ=(float[])start.xyz.Clone()};}
   else if(vector.text.StartsWith("NativeWorldBone(",StringComparison.Ordinal)){var b=Array.Find(coreHardCallbacksV21.bones,q=>q.state==req.state&&Math.Abs(q.at-req.sourceTime)<.0001f&&vector.text.IndexOf("("+q.bone+"@",StringComparison.Ordinal)>=0);if(b==null)throw new InvalidOperationException("Missing exact original callback bone in local caster binding");x=owner.x+b.projectedLocalXYZ[0]*owner.visualScale;y=owner.y+b.projectedLocalXYZ[1]*owner.visualScale;z=owner.nativeDepth*.28f+b.projectedLocalXYZ[2]*owner.visualScale;if(rule.id=="NASOD_KING_LASER")z-=150*.28f;var floor=Surface(player.groundLine)??SurfaceBelow(player.x,player.y+.05f);if(floor!=null)land=new CoreHardLocalLandV21{x=player.x,y=floor.Y(player.x),z=0,line=floor.id};}
   else if(vector.text.StartsWith("GetRandomPosition_LUA#",StringComparison.Ordinal)){land=CoreKingSpellLand(owner,req,vector.text);x=land.x;y=land.y;z=land.z;if(rule.id=="NASOD_KING_FROZENMISSILE"){x+=750*.28f;y+=750*.28f;}else if(rule.id=="NASOD_MINER_FAT_SPECIAL_ATTACK1")y+=1200*.28f;else if(rule.id=="NASOD_MINER_FAT_SPECIAL_ATTACK2")y+=2000*.28f;}
   else throw new InvalidOperationException("Unbound Core local caster origin "+vector.text);
   var rotation=req.method=="CreateInstance_LUA2"&&req.arguments.Length>5?req.arguments[5]:null;
   float heading=CoreHardSourceAngleV21(rotation,2);
   float planarSpeed=rule.guided?ProjectKingLaunch(CoreHardSourceAngleV21(rotation,1),ref heading):1;
   var created=SpawnCoreHardCasterV21(owner,rule,x,y,z,bornAt,heading,land==null?-1:land.line,req.id,land);
   if(created!=null)coreHardCastersV21[created].planarSpeed=planarSpeed;
   if(created!=null)CoreClosureEventV21("local-source-request-consumed",owner,created,req.id,"CreateInstance",0,true,"Original request remains nativeSpawned=false; local source consumer created real instance",bornAt,land==null?null:land.sourceXYZ);
  }
  NpcEffectDefinition MakeCoreHardEffectDefinitionV21(CoreHardClosureRuleV21 r){var samples=new NpcEffectSample[r.samples.Length];var geometry=new NpcEffectGeometrySample[r.samples.Length];for(int i=0;i<samples.Length;i++){var q=r.samples[i];samples[i]=new NpcEffectSample{time=q.at,scaleX=q.x,scaleY=q.y,scaleZ=q.z,alpha=q.alpha};geometry[i]=new NpcEffectGeometrySample{time=q.at,spheres=q.spheres,attackLines=q.lines};}return new NpcEffectDefinition{id=r.id,visualId=string.Empty,visualFromMesh=r.drawCount!=0,lifetime=r.life,physical=r.physical,magic=r.magic,reaction=(HitReaction)r.reaction,launch=r.launch,push=r.push,stopAttacker=r.stopAttacker,stopDefender=r.stopDefender,repeat=r.repeat,repeatGap=r.repeatGap,damageFrom=r.damageFrom,damageUntil=r.damageUntil,baseSpheres=r.samples[0].spheres,samples=samples,geometrySamples=geometry};}
  NpcEffectInstance SpawnCoreHardCasterV21(Enemy owner,CoreHardClosureRuleV21 r,float x,float y,float z,float at,float angle,int line,int request,CoreHardLocalLandV21 target=null){if(!CoreHardClosureScopeV21())return null;if(npcEffectLiveCount>=4096)throw new InvalidOperationException("Core source effects exceeded bounded local safety capacity");var profile=NpcProfile(owner);float rad=angle*(float)Math.PI/180;var fx=new NpcEffectInstance{id=r.id,serial=++npcEffectSerial,owner=owner,definition=MakeCoreHardEffectDefinitionV21(r),x=x,y=y,z=z,bornAt=at,updatedAt=at,lifetime=r.life,dirX=(float)Math.Cos(rad),dirY=(float)Math.Sin(rad),facing=1,ownerScale=owner.visualScale,physicalAttack=profile.physicalAttack,magicAttack=profile.magicAttack};npcEffects.Add(fx);npcEffectLiveCount++;coreHardCastersV21.Add(fx,new CoreHardCasterRuntimeV21{rule=r,request=request,line=line,vy=fx.dirY*r.speed0});if(request>0)coreHardCasterRequestsV21[request]=fx;
   // Ice starts 210 world units above and to the right of its marked floor.
   // Sampling below that origin can label a different tier as the impact.
   if(target!=null&&r.useLand){fx.hasSourceLandY=true;fx.sourceLandY=target.y;}
   else{
    var support=Surface(line);
    if(support==null||x<support.x1||x>support.x2)support=SurfaceBelow(x,y+.05f);
    if(support!=null){fx.hasSourceLandY=true;fx.sourceLandY=support.Y(x);}
   }
   BeginNpcEffectSounds(fx);TraceNpcEffect("spawn",fx,0,at);CoreClosureEventV21("local-caster-spawn",owner,fx,request,"source-main-mesh",0,true,r.mesh,at);return fx;}
  CoreHardClosureSampleV21 CoreHardCasterSampleV21(NpcEffectInstance fx,float at){var r=coreHardCastersV21[fx].rule;int lo=0,hi=r.samples.Length;while(lo<hi){int mid=(lo+hi)/2;if(r.samples[mid].at<=at)lo=mid+1;else hi=mid;}int a=Math.Max(0,lo-1),b=Math.Min(a+1,r.samples.Length-1);var p=r.samples[a];var q=r.samples[b];float u=q.at<=p.at?0:Clamp((at-p.at)/(q.at-p.at),0,1);var v=new CoreHardClosureSampleV21{at=at,x=p.x+(q.x-p.x)*u,y=p.y+(q.y-p.y)*u,z=p.z+(q.z-p.z)*u,alpha=p.alpha+(q.alpha-p.alpha)*u,spheres=new float[p.spheres.Length],lines=new float[p.lines.Length]};for(int i=0;i<v.spheres.Length;i++)v.spheres[i]=p.spheres[i]+(q.spheres[i]-p.spheres[i])*u;for(int i=0;i<v.lines.Length;i++)v.lines[i]=p.lines[i]+(q.lines[i]-p.lines[i])*u;return v;}
  public bool TryGetCoreHardCasterGeometryV21(NpcEffectInstance fx,out float[] spheres,out float[] lines){spheres=lines=null;if(!IsCoreHardCasterV21(fx))return false;
   if(fx.id=="NASOD_KING_LASER"&&SimpleDangerIntroductions){
    var sweep=KingLaserSweep(fx,fx.age);
    spheres=Array.Empty<float>();
    lines=new[]{sweep.topX,sweep.topY,fx.z,sweep.bottomX,sweep.bottomY,fx.z};
    return true;
   }
   var p=CoreHardCasterSampleV21(fx,fx.age);float cs=fx.dirX,sn=fx.dirY,scale=fx.ownerScale;spheres=new float[p.spheres.Length];lines=new float[p.lines.Length];for(int i=0;i<spheres.Length;i+=4){float x=p.spheres[i]*p.x*scale,y=p.spheres[i+1]*p.y*scale;spheres[i]=fx.x+x*cs-y*sn;spheres[i+1]=fx.y+x*sn+y*cs;spheres[i+2]=fx.z+p.spheres[i+2]*p.z*scale;spheres[i+3]=p.spheres[i+3]*Math.Max(Math.Abs(p.x),Math.Max(Math.Abs(p.y),Math.Abs(p.z)))*scale;}for(int i=0;i<lines.Length;i+=3){float x=p.lines[i]*p.x*scale,y=p.lines[i+1]*p.y*scale;lines[i]=fx.x+x*cs-y*sn;lines[i+1]=fx.y+x*sn+y*cs;lines[i+2]=fx.z+p.lines[i+2]*p.z*scale;}return true;}
  bool CoreHardCasterContactV21(NpcEffectInstance fx,out float x,out float y,out float z){x=y=z=0;
   if(fx.id=="NASOD_KING_LASER"&&SimpleDangerIntroductions){
    z=fx.z;
    return KingLaserSweep(fx,fx.age).Contact(player.x,player.y,out x,out y);
   }
   float[] spheres,lines;if(!TryGetCoreHardCasterGeometryV21(fx,out spheres,out lines))return false;for(int i=0;i<spheres.Length;i+=4){float px=Clamp(spheres[i],player.x-9.8f,player.x+9.8f),py=Clamp(spheres[i+1],player.y,player.y+42),dx=px-spheres[i],dy=py-spheres[i+1];if(dx*dx+dy*dy<=spheres[i+3]*spheres[i+3]){x=px;y=py;z=spheres[i+2];return true;}}for(int i=0;i<lines.Length;i+=6){float lo=0,hi=1;if(!ClipNpcLineAxis(lines[i],lines[i+3],player.x-9.8f,player.x+9.8f,ref lo,ref hi)||!ClipNpcLineAxis(lines[i+1],lines[i+4],player.y,player.y+42,ref lo,ref hi))continue;x=lines[i]+(lines[i+3]-lines[i])*lo;y=lines[i+1]+(lines[i+4]-lines[i+1])*lo;z=lines[i+2]+(lines[i+5]-lines[i+2])*lo;return true;}return false;}
  void SpawnCoreHardChildV21(NpcEffectInstance parent,CoreHardCasterRuntimeV21 a,string effect,string field,float at,float x,float y,float z,HashSet<string> terminal){
   if(string.IsNullOrEmpty(effect))return;
   string key=effect+"/"+CoreHardBitsV21(x)+"/"+CoreHardBitsV21(y)+"/"+CoreHardBitsV21(z);
   if(terminal!=null&&!terminal.Add(key)){
    CoreClosureEventV21("local-identical-terminal-child-dedup",parent.owner,parent,a.request,field,0,false,key,at);
    return;
   }
   var rule=Array.Find(coreHardClosureV21.rules,r=>r.id==effect);
   if(rule==null)throw new InvalidOperationException("Missing exact Core source child "+effect);
   float heading=(float)(Math.Atan2(parent.dirY,parent.dirX)*180/Math.PI);
   var child=SpawnCoreHardCasterV21(parent.owner,rule,x,y,z,at,heading,a.line,0);
   // A blocked missile still bursts. Its short-lived explosion cannot
   // turn that rejected contact into a hit as invincibility wears off.
   if(a.rule.guided&&a.blockedLogged)child.nextPlayerHit=float.PositiveInfinity;
   CoreClosureEventV21("local-source-child",parent.owner,child,a.request,field,0,true,"Parent="+parent.serial,at);
  }
  void EndCoreHardCasterV21(NpcEffectInstance fx,CoreHardCasterRuntimeV21 a,string reason,float at,HashSet<string> terminal=null){
   if(fx.ended)return;
   if(a.rule.guided)fx.z=0;
   fx.ended=true;npcEffectLiveCount--;EndNpcEffectSounds(fx);TraceNpcEffect(reason,fx,0,at);
   CoreClosureEventV21("local-caster-"+reason,fx.owner,fx,a.request,null,0,true,null,at);
   SpawnCoreHardChildV21(fx,a,a.rule.deathChild,a.rule.deathField,at,fx.x,fx.y,fx.z,terminal);
  }
  void TryCoreHardCasterDamageV21(NpcEffectInstance fx,CoreHardCasterRuntimeV21 a,float at){
   var r=a.rule;
   if(fx.age<r.damageFrom||fx.age>r.damageUntil||r.physical<=0&&r.magic<=0||at<fx.nextPlayerHit)return;
   if(!CoreHardCasterContactV21(fx,out float x,out float y,out float z)){
    a.touching=false;a.blockedLogged=false;return;
   }
   if(!a.touching){
    CoreClosureEventV21("local-geometry-contact",fx.owner,fx,a.request,null,0,false,"Contact only,not HPdamage/status",at);
    a.touching=true;
   }
   int raw=(int)Math.Round(fx.physicalAttack*r.physical+fx.magicAttack*r.magic);
   int dealt=ApplyEnemyAttackToPlayer(CoreHardOutgoingAttackDamageR1417(fx.owner,raw),fx.x-fx.dirX,(HitReaction)r.reaction,r.launch);
   // HIT and DIE request the same explosion. Keep both callbacks at
   // the contact site so the terminal child filter emits it exactly once.
   bool stopMissile=r.guided&&r.sourceDamageCount==1;
   if(stopMissile){fx.x=x;fx.y=y;fx.z=z=0;}
   if(dealt<=0){
    if(!a.blockedLogged)CoreClosureEventV21("local-contact-damage-rejected",fx.owner,fx,a.request,null,0,false,"Existinginvincibility/protection unchanged; successcount/status/HIT not published",at);
    a.blockedLogged=true;
    if(stopMissile)EndCoreHardCasterV21(fx,a,"blocked-contact",at);
    return;
   }
   a.successes++;a.blockedLogged=false;
   fx.nextPlayerHit=r.repeat?at+r.repeatGap:float.PositiveInfinity;
   if(!PlayerHasSuperArmor&&player.state!=CombatState.Knockdown&&player.state!=CombatState.GettingUp)player.vx=fx.dirX*r.push;
   hitstop=Math.Max(hitstop,r.stopDefender);
   if(fx.owner.hp>0)fx.owner.hitPause=Math.Max(fx.owner.hitPause,r.stopAttacker);
   TraceNpcEffect("hit-player",fx,dealt,at);
   RecordNpcPresentationHit(fx,at,x,y,z);
   CoreClosureEventV21("local-real-root-damage",fx.owner,fx,a.request,"DAMAGE_DATA",dealt,true,"Successfulcount="+a.successes+";sourceDAMAGE_TIME="+r.sourceDamageCount,at);
   ApplyCoreHardCasterStatusV21(fx,r,at);
   bool terminal=r.sourceDamageCount>0&&a.successes>=r.sourceDamageCount;
   var dedup=terminal?new HashSet<string>():null;
   SpawnCoreHardChildV21(fx,a,r.hitChild,r.hitField,at,x,y,z,dedup);
   if(terminal)EndCoreHardCasterV21(fx,a,"successful-count-terminal",at,dedup);
  }
  void MoveCoreHardCasterV21(NpcEffectInstance fx,CoreHardCasterRuntimeV21 a,float from,float to){float dt=to-from;var r=a.rule;
   if(a.locked&&player.hp>0)SteerKingMissile(fx,a,dt);
   float speed=(r.speedSwitch>=0&&from>=r.speedSwitch?r.speed1:r.speed0)*a.planarSpeed;
   float oldX=fx.x;
   fx.x+=fx.dirX*speed*dt;
   if(r.useLand)MoveCoreKingFallingEffect(fx,a,oldX,dt,to);
   else fx.y+=fx.dirY*speed*dt;
   if(r.followLine){var line=Array.Find(coreHardClosureV21.lands,s=>s.line==a.line);for(int guard=0;line!=null&&guard<4;guard++){float lo=Math.Min(line.x1,line.x2),hi=Math.Max(line.x1,line.x2);if(fx.x>=lo&&fx.x<=hi){var support=Surface(line.line);if(support!=null)fx.y=support.Y(fx.x);break;}bool positive=fx.x>hi,forward=line.x2>=line.x1;int next=positive==forward?line.linkNext:line.linkBefore;var linked=Array.Find(coreHardClosureV21.lands,s=>s.line==next);if(linked==null){fx.x=Clamp(fx.x,lo,hi);var support=Surface(line.line);if(support!=null)fx.y=support.Y(fx.x);break;}a.line=next;line=linked;}}
  }
  bool TickCoreHardLocalCasterV21(NpcEffectInstance fx){CoreHardCasterRuntimeV21 a;if(!coreHardCastersV21.TryGetValue(fx,out a))return false;if(!CoreHardClosureScopeV21()){fx.ended=true;npcEffectLiveCount--;EndNpcEffectSounds(fx);TraceNpcEffect("owner-world-end",fx);return true;}float target=Math.Min(fx.lifetime,Math.Max(0,elapsed-fx.bornAt));if(fx.age==0&&fx.updatedAt==fx.bornAt)TryCoreHardCasterDamageV21(fx,a,fx.bornAt);while(!fx.ended&&fx.age<target-1e-7f){float next=Math.Min(target,fx.age+1f/120);if(a.rule.speedSwitch>fx.age&&a.rule.speedSwitch<next)next=a.rule.speedSwitch;if(a.rule.damageFrom>fx.age&&a.rule.damageFrom<next)next=a.rule.damageFrom;if(a.rule.damageUntil>fx.age&&a.rule.damageUntil<next)next=a.rule.damageUntil;float from=fx.age;MoveCoreHardCasterV21(fx,a,from,next);fx.age=next;fx.alpha=CoreHardCasterSampleV21(fx,next).alpha;AdvanceNpcEffectSounds(fx,from,next);TryCoreHardCasterDamageV21(fx,a,fx.bornAt+next);}fx.updatedAt=elapsed;if(!fx.ended&&fx.age>=fx.lifetime-1e-6f)EndCoreHardCasterV21(fx,a,"expire",fx.bornAt+fx.lifetime);return true;}
 }
}
