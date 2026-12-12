using System;
using System.Collections.Generic;

namespace ElswordPixel {
    [Serializable] public sealed class HamelTriggerEvent {
        public float at,shake;
        public int line;
        public bool enable;
        public string sound;
    }
    [Serializable] public sealed class HamelLineTrigger {
        public int id;
        public bool onLeave;
        public HamelTriggerEvent[] events;
    }
    public sealed partial class GameModel {
        // A room marker can be deliberately above or below a walkable platform.
        // Keep it attached before the first state is entered as well as during
        // wind-up. Both summoned and placed ice release when the attack begins.
        bool RegionFixtureAnchored(Enemy e) {
            if(e==null)return false;
            if(e.kind=="gear_trap"&&CurrentRoom.id=="hamel-waterway-core-2")return true;
            if(e.kind=="ice_rock"&&regionActors.ContainsKey(e.kind))
                return e.regionActor?.node==null || e.regionActor.node.fixedPos;
            if(e.recoverySpawn==null||regionActors.Count==0)return false;
            switch(e.kind) {
                case "black_flower_front": case "black_flower_trap":
                case "gear_respawn_a": case "gear_respawn_b":
                case "waterway_core_respawner":
                case "velder_market_wall_break1": case "velder_market_wall_break2":
                case "velder_market_wall_break3": return true;
                case "gliter_archer_great_trap": return e.passive;
                default: return false;
            }
        }

        // Source spawn markers 40..43 recur in three parallel galleries.
        // The unfolded route places each set of four shafts over a distinct
        // section. A clamp to the encounter boundary would stack all four.
        static readonly int[,] WaterwayGearLines = {
            {11,18,25,32}, {39,45,51,57}, {63,68,73,78}
        };
        static void BindHamelFixtures(RoomDefinition room) {
            if(room.id=="hamel-waterway-core-4") {
                foreach(var spawn in room.enemies)
                    if(spawn.kind=="waterway_core_respawner")spawn.countsForClear=false;
                return;
            }
            if(room.id!="hamel-waterway-core-2")return;
            foreach(var rail in room.surfaces)
                if(rail.id>=11&&rail.id<=82&&Math.Abs(rail.x2-rail.x1)<.01f)rail.npcOnly=true;
            foreach(var spawn in room.enemies) {
                if(spawn.kind!="gear_respawn_a"&&spawn.kind!="gear_respawn_b")continue;
                int lane=spawn.encounterIndex;
                if(lane<0||lane>=WaterwayGearLines.GetLength(0))continue;
                for(int shaft=0;shaft<WaterwayGearLines.GetLength(1);shaft++) {
                    int line=WaterwayGearLines[lane,shaft];
                    if(spawn.groundLine!=WaterwayGearLines[0,shaft]&&spawn.groundLine!=line)continue;
                    var mount=Array.Find(room.surfaces,s=>s.id==line);
                    if(mount==null)break;
                    spawn.groundLine=line;
                    spawn.x=mount.x1;
                    spawn.y=mount.y1;
                    break;
                }
            }
        }

        void MoveWaterwayGear(Enemy gear,RegionActorState actor,float dt) {
            // The gear rail points across the gallery, perpendicular to the
            // player route. Project the drop onto the same deck as its hitbox.
            gear.nativeDepth=0;
            if(actor.node.id!="GEAR_TRAP_DASH")return;
            var deck=SurfaceBelow(gear.x,gear.y+.05f);
            if(deck==null){actor.request="GEAR_TRAP_BROKEN_READY";return;}
            float floor=deck.Y(gear.x);
            gear.y=Math.Max(floor,gear.y-Math.Abs(actor.passiveX)*dt);
            if(gear.y>floor){gear.groundLine=-1;return;}
            gear.groundLine=deck.id;
            actor.request="GEAR_TRAP_BROKEN_READY";
        }

        // Two invisible directors populate the timed survival room in the Ancient Waterway.
        static bool IsHamelSurvivalSpawner(Enemy e) { return e.kind == "waterway_core_respawner"; }

        void PrepareHamelSurvivalSpawner(Enemy e) {
            if(CurrentEncounter == null) return;
            // Each native summon spends 1,000 HP with a five-second minimum wait.
            // A regular monster's starting HP would exhaust the director on its first summon.
            foreach(var clause in CurrentEncounter.clauses) {
                if(clause.mode != EncounterClearMode.SurviveTime) continue;
                e.hp = e.maxHp = Math.Max(e.maxHp, 1000f * (float)Math.Ceiling(clause.seconds / 5f));
            }
        }

        // The director passes GetRandVal() % 4 + 687 instead of a named NPC_UNIT_ID.
        static string HamelSurvivalNpc(int sourceId) {
            switch(sourceId) {
                case 687: return "NUI_SHADOW_WALKER";
                case 688: return "NUI_SHADOW_CHARGER";
                case 689: return "NUI_SHADOW_SNIPER";
                case 690: return "NUI_SHADOW_DEFENDER";
                default: return "";
            }
        }

        sealed class HamelTriggerInstance {
            public HamelLineTrigger source;
            public float age;
            public int cursor;
        }
        readonly List<HamelTriggerInstance> hamelTriggers = new List<HamelTriggerInstance>();
        GroundSurface lastHamelFoot;
        bool hamelHasTriggers;

        public float HamelTriggerAge(int id) {
            foreach (var timer in hamelTriggers) if (timer.source.id == id) return timer.age;
            return -1;
        }
        void ResetHamelTriggers() {
            hamelTriggers.Clear();
            lastHamelFoot = null;
            hamelHasTriggers = false;
            if (CurrentRoom.surfaces == null) return;
            foreach (var s in CurrentRoom.surfaces) {
                s.hamelDisabled = s.initiallyDisabled;
                if (s.hamelTrigger?.events != null && s.hamelTrigger.events.Length > 0) hamelHasTriggers = true;
            }
        }
        void StartHamelTrigger(HamelLineTrigger trigger) {
            if (trigger.events != null && trigger.events.Length > 0 && HamelTriggerAge(trigger.id) < 0) hamelTriggers.Add(new HamelTriggerInstance { source=trigger });
        }
        void TickHamelTriggers(float dt) {
            if (!hamelHasTriggers) return;
            var foot = NativeGrounded(player) ? SurfaceBelow(player.x, player.y + .06f) : null;
            if (foot != lastHamelFoot) {
                if (lastHamelFoot?.hamelTrigger?.onLeave == true) StartHamelTrigger(lastHamelFoot.hamelTrigger);
                if (foot?.hamelTrigger != null && !foot.hamelTrigger.onLeave) StartHamelTrigger(foot.hamelTrigger);
                lastHamelFoot = foot;
            }
            foreach (var timer in hamelTriggers) {
                timer.age += dt;
                var events = timer.source.events;
                while (timer.cursor < events.Length && events[timer.cursor].at <= timer.age) {
                    var action = events[timer.cursor++];
                    if (action.line >= 0) {
                        var floor = Surface(action.line);
                        if (floor != null && floor.hamelDisabled == action.enable) {
                            floor.hamelDisabled = !action.enable;
                            nativeNavigationDestination = -1;
                        }
                    } else if (!string.IsNullOrEmpty(action.sound)) {
                        var sound = new NpcTimedSound {id=action.sound,sound="Pixel/hamel/sounds/"+action.sound};
                        QueueNpcSound(sound,null,++npcSoundEntrySerial,0,elapsed,"terrain-trigger");
                    } else if (action.shake > 0) shake = Math.Max(shake,action.shake);
                }
            }
        }
    }
}
