using System;

namespace ElswordPixel {
    public sealed partial class GameModel {
        // These four profiles declare DEFENCE_STATE, a five-second cooldown
        // and a 50% reduction. Reserve the stance for frontal light reactions
        // while the actor is free to respond. Existing combos keep their stun.
        static string BethmaGuardState(Enemy e) {
            switch(e.sourceNPC) {
                case "NUI_LIZARDMAN_SPEAR": return "LIZARDMAN_SPEAR_DEFENCE";
                case "NUI_LIZARDMAN_SPEAR_DARK": return "LIZARDMAN_SPEAR_DARK_DEFENCE";
                case "NUI_LIZARDMAN_SPEAR_RED": return "LIZARDMAN_SPEAR_RED_DEFENCE";
                case "NUI_ARMADILLO": return "ARMADILLO_DEFENCE";
                default: return null;
            }
        }

        int GuardBethmaActor(Enemy e,int damage,float fromX,ref HitReaction reaction,ref bool shieldContact) {
            string guard=BethmaGuardState(e);
            if(guard==null||damage<=0||e.state!=CombatState.Normal||e.invincible>0||e.stun>0||
               !e.aiEnabled||!Grounded(e)||reaction==HitReaction.None)return damage;
            var profile=NpcProfile(e);
            if(profile==null)return damage;
            if((fromX-e.x)*e.facing<=0||actionSkill!=null||reaction!=HitReaction.Hurt) {
                if(e.npcState==guard)TryEnterNpcState(e,npcStates[profile.id+"/"+profile.waitState]);
                return damage;
            }
            if(e.npcState!=guard) {
                if(e.npcState!=profile.waitState&&e.npcState!=profile.walkState)return damage;
                NpcStateDefinition state;
                if(!npcStates.TryGetValue(profile.id+"/"+guard,out state)||
                   !npcMechanismRules.ContainsKey(profile.id+"/"+guard)||!TryEnterNpcState(e,state))return damage;
                e.npcDecisionElapsed=0;
            }
            shieldContact=true;
            reaction=HitReaction.None;
            return damage/2+damage%2;
        }

        bool AdvanceBethmaGuard(Enemy e,NpcStateDefinition state,float from,float to,float distance) {
            if(state.id!=BethmaGuardState(e))return false;
            if(to+1e-6f>=state.duration) {
                e.npcDecisionElapsed=0;
                return TryEnterNpcState(e,npcStates[e.sourceNPC+"/"+state.nextState]);
            }
            // Armadillos can roll out of their defensive pose at each
            // decision interval. Spearmen have no follow-up in this state.
            if(state.choices.Length>0&&state.interval>0&&
               (int)((to+1e-6f)/state.interval)>(int)((from+1e-6f)/state.interval)) {
                foreach(var choice in state.choices) {
                    if(distance>choice.near||e.hp*100>=e.maxHp*choice.hpLessPercent||NpcRoll()>=choice.rate)continue;
                    if(TryEnterNpcState(e,npcStates[e.sourceNPC+"/"+choice.nextState]))break;
                }
            }
            return true;
        }
    }
}
