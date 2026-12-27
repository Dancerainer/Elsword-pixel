using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        // These stages share actors but install different effect libraries.
        // Keep just the missing definitions. Never replace a local profile.
        NpcEffectDefinition[] cloneAttacks, coreAttacks;

        void InstallAlteraAttacks(GameModel model, NpcEffectDocument local, bool core) {
            if(cloneAttacks==null) {
                var source=CreateBattleProductIndexR1325();
                var airship=BattleProductTypedJsonR1282.Read<NpcEffectDocument>(
                    source.ResolveOriginalBytes(BattleProductInputBindingsR1282.Effects));
                cloneAttacks=GameModel.CloneDefinitions(airship);
            }
            if(core&&coreAttacks==null) {
                const string resource="Pixel/dungeons/altera-plain/data/dabba8771c47d85575e62adfd4f62b7d607f8a1ee03aaa9c17c483f4d1d3e556";
                var packed=Resources.Load<TextAsset>(resource);
                if(!packed)throw new InvalidOperationException("Missing Altera Plain projectile data");
                coreAttacks=GameModel.ElementDefinitions(FactoryTypedJsonR581.ReadMine2ProductRootR1226<NpcEffectDocument>(packed.bytes));
            }
            model.InstallSharedAlteraAttacks(local,cloneAttacks,core?coreAttacks:null);
        }
    }

    public sealed partial class GameModel {
        const string WatchBall="DamageEffect_NASOD_WATCH_THUNDERBALL_ATTACK";
        const string FireBurst="DamageEffect_NASOD_ELEMENT_FIRE_SOLO_ATTACK_B";
        const string IceShard="NASOD_ELEMENT_ICE_FROZENMISSILE";
        const string CoreAltera="Dungeon_Altera_Core_Hard";
        // The second meteor effect is a ballistic animation helper with no
        // contact spheres. Its damaging sibling owns the explosion. Move that
        // sibling from its 1200-unit release height to the indicated deck.
        static bool TryMoveElementMeteor(NpcEffectInstance fx,float previous,float next) {
            if(fx.id!=PlainMeteor01R1315)return false;
            fx.y-=336f*(next*next-previous*previous)/(fx.lifetime*fx.lifetime);
            return true;
        }

        static NpcEffectDefinition[] RequiredAlteraEffects(NpcEffectDocument library,params string[] ids) {
            return Array.ConvertAll(ids,id=>Array.Find(library.definitions,d=>d.id==id)
                ??throw new InvalidOperationException("Missing Altera effect "+id));
        }
        internal static NpcEffectDefinition[] CloneDefinitions(NpcEffectDocument source) {
            return RequiredAlteraEffects(source,RavenMaximumMainV18,RavenMaximumFlyV18,RavenCannonBladeIdV18);
        }
        internal static NpcEffectDefinition[] ElementDefinitions(NpcEffectDocument source) {
            return RequiredAlteraEffects(source,PlainWatchR1304,WatchBall,FireBurst,PlainHellR1304,PlainHellSideR1315,
                IceShard,"FROZENMISSILE_EXPLOSION_NONDAMAGE",PlainMeteor01R1315,PlainMeteoR1304,
                "DamageEffect_NASOD_ELEMENT_FIRE_SOLO_SPECIAL_ATTACK_EXPLOSION");
        }
        internal void InstallSharedAlteraAttacks(NpcEffectDocument local,NpcEffectDefinition[] raven,NpcEffectDefinition[] extra) {
            var definitions=new List<NpcEffectDefinition>(local.definitions);
            definitions.AddRange(raven);
            if(extra!=null)definitions.AddRange(extra);
            SetNpcEffectDefinitions(new NpcEffectDocument{
                runtimeAdmitted=local.runtimeAdmitted,sourceMechanismsComplete=local.sourceMechanismsComplete,
                definitions=definitions.ToArray(),bindings=local.bindings,reactionBindings=local.reactionBindings});
            if(extra==null)return;
            // Reuse the existing stun, cold, damage-change and gravity consumers.
            foreach(var d in extra) {
                if(d.plainOriginalSourceR1304!=null)plainFxBindingsR1304.Add(d.id,new PlainOriginalFxBindingR1304(d));
                plainElementEffectsR1315.Add(d.id,d);
            }
            plainFxRouteR1304=CoreAltera;
            plainFxProfilesR1304=new List<NpcDefinition>(npcDefinitions.Values).ToArray();
        }
        bool HasCoreAlteraEffects() {
            return plainFxRouteR1304==CoreAltera&&coreHardV21!=null&&RoomCount>0&&CurrentRoom.id.StartsWith(CoreAltera+"-",StringComparison.Ordinal);
        }
        // These clips wait for the foot-on-line event. Without ticking the
        // descending slash, the animation stays on frame zero until landing.
        static bool IsCloneJumpSlash(Enemy e,NpcStateDefinition state) {
            return (state.id=="RAVEN_CLONE_JUMP_ATTACK_Z"||state.id=="RAVEN_CLONE_B_JUMP_ATTACK_Z")&&
                   (CloneCaster(e)||e.sourceNPC=="NUI_RAVEN_CLONE_PROTO");
        }
        static bool CloneCaster(Enemy e) {
            return e.sourceNPC=="NUI_RAVEN_CLONE"||e.sourceNPC=="NUI_RAVEN_CLONE_B";
        }

        bool AlteraCounterProjection(Enemy actor,NpcStateDefinition state,float at) {
            // The rotating ice arm sweeps out of the depth slice for every
            // active rear recovery frame. Project only these two short swings.
            if(state.id!="NASOD_ELEMENT_ICE_SOLO_STAND_UP_ATTACK_BACK"&&
               state.id!="NASOD_ELEMENT_ICE_SOLO_STAND_UP_ATTACK_FRONT")return false;
            float frame=Clamp(NpcLakeNightMotionFrameV19(state,at),0,state.samples.Length-1);
            int index=(int)frame;
            float u=frame-index,scale=actor.visualScale;
            var a=state.samples[index].spheres;
            var b=state.samples[Math.Min(index+1,state.samples.Length-1)].spheres;
            for(int n=0;n<a.Length;n+=4){
                float x=actor.x+actor.facing*(a[n]+(b[n]-a[n])*u)*scale;
                float y=actor.y+NativeHoverLiftV58(actor)+(a[n+1]+(b[n+1]-a[n+1])*u)*scale;
                float r=(a[n+3]+(b[n+3]-a[n+3])*u)*scale;
                float dx=x-Clamp(x,player.x-9.8f,player.x+9.8f);
                float dy=y-Clamp(y,player.y,player.y+42);
                if(dx*dx+dy*dy<=r*r)return true;
            }
            return false;
        }

        void AdvanceAlteraAttacks(Enemy e,NpcStateDefinition state,float from,float to,float packetStart) {
            if(e.hp<=0||to<=from)return;
            bool Cue(float at)=>from<at&&to>=at;
            void Emit(string id,float cue,float dx,float dy,float dz=0,float rotation=0) {
                var emission=new NpcEffectEmission{effect=id,offsetX=dx/e.visualScale,
                    offsetY=dy/e.visualScale,offsetZ=dz/e.visualScale,rotationZ=rotation};
                SpawnNpcEffect(e,npcEffectDefinitions[id],emission,packetStart+cue-from);
            }
            switch(state.id) {
                case "NASOD_WATCH_ATTACK":
                case "NASOD_WATCH_THUNDERBALL_ATTACK":
                    // Same AttackA_Fire eye attachment and cue as the two plains.
                    if(HasCoreAlteraEffects()&&Cue(.001f))
                        Emit(state.id=="NASOD_WATCH_ATTACK"?PlainWatchR1304:WatchBall,.001f,9.213828f,32.69967f,.054886f);
                    break;
                case "RAVEN_CLONE_SPECIAL_ATTACK_A":
                case "RAVEN_CLONE_B_SPECIAL_ATTACK_A":
                    if(!CloneCaster(e)||!npcEffectDefinitions.ContainsKey(RavenMaximumMainV18))return;
                    // Maximum Cannon stays near the palm and ends with a separate launch.
                    if(Cue(.01f))Emit(RavenMaximumMainV18,.01f,21,28);
                    if(Cue(1.3f))Emit(RavenMaximumFlyV18,1.3f,61,32.2f);
                    break;
                case "RAVEN_CLONE_SPECIAL_ATTACK_B":
                case "RAVEN_CLONE_B_SPECIAL_ATTACK_B":
                    if(CloneCaster(e)&&from==0&&npcEffectDefinitions.ContainsKey(RavenCannonBladeIdV18))
                        Emit(RavenCannonBladeIdV18,0,42.7899f,20.2277f);
                    break;
                case "NASOD_ELEMENT_FIRE_ATTACK_B":
                case "NASOD_ELEMENT_FIRE_SOLO_ATTACK_B":
                case "NASOD_ELEMENT_FIRE_SOLO_B_ATTACK_B":
                    if((HasCoreAlteraEffects()||PlainElementCallbackScopeR1315())&&Cue(.01f))
                        Emit(FireBurst,.01f,59,31);
                    break;
                case "NASOD_ELEMENT_ICE_SOLO_B_ATTACK_B":
                    if(!HasCoreAlteraEffects()||!Cue(.01f))return;
                    Emit(PlainHellR1304,.01f,56,0);
                    Emit(PlainHellSideR1315,.01f,126,70);
                    Emit(PlainHellSideR1315,.01f,-14,70);
                    break;
                case "NASOD_ELEMENT_ICE_SOLO_B_SPECIAL_ATTACK":
                case "NASOD_ELEMENT_ICE_SPECIAL_ATTACK":
                case "NASOD_ELEMENT_ICE_SOLO_SPECIAL_ATTACK":
                    if(!HasCoreAlteraEffects()&&!PlainElementCallbackScopeR1315())return;
                    // Three diagonal trajectories. Sample a target on release.
                    // Travel remains ballistic once fired so movement can evade it.
                    for(int i=0;i<3;i++) {
                        float cue=i==0?1.2f:i==1?1.4f:1.5f;
                        if(!Cue(cue))continue;
                        float destination=player.x+(i-1)*52f;
                        Emit(IceShard,cue,(destination-e.x)*e.facing-210,player.y-e.y+210,0,-45*e.facing);
                    }
                    break;
            }
        }
    }
}
