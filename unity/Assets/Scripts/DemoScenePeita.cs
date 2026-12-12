using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        static float CrossbowDragonGroundContact(Enemy actor) {
            if(actor.sourceNPC!="NUI_CUTTYSARK" || actor.peitaAttack?.attack==null)return 0;
            var state=actor.peitaAttack;
            if(state.bossPhase==3 || state.bossPhase==4)return 1;
            if(state.bossPhase!=5)return 0;
            // Blend back to the native flight registration before scripted lift-off.
            float progress=state.elapsed/state.attack.duration;
            return 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.7f,1,progress));
        }
        static bool IsPeitaInteriorWall(NativeWorldPart part) {
            // These shells place the route between two textured walls. Render the
            // inside face so the outside facing the camera cannot bury the lane.
            switch (part.name) {
                case "Peita_Offerings_Stage2_Cloud01.Y":
                case "Peita_Offerings_Stage2_Cloud02.Y":
                    // The outside of the aurora cylinder cuts across the lane
                    // when the camera passes through it on the last bend.
                    return part.texture.EndsWith("/peita_offerings_back_aurora", StringComparison.Ordinal);
                case "Peita_Tower_Heart_s1_Back.Y":
                case "Peita_Tower_Heart_s2_back.Y":
                case "Peita_Tower_Heart_s3_back.Y":
                    return part.texture.EndsWith("/peita_heart_syilinder_wall", StringComparison.Ordinal);
                case "Peita_Chapel_Stage2-1_topL.Y":
                case "Peita_Chapel_Stage2-3top.Y":
                    return part.texture.EndsWith("/peita_chapel_wall_down1", StringComparison.Ordinal)
                        || part.texture.EndsWith("/peita_chapel_wall_easy", StringComparison.Ordinal);
                default:
                    return false;
            }
        }

        [Serializable] sealed class DungeonRegionPack {
            public DungeonArt[] dungeons;
            public StageArt[] stages;
            [NonSerialized] public Dictionary<string, Library> actors;
            [NonSerialized] public PeitaBehaviorRow[] behaviors;
            [NonSerialized] public RegionActorMechanics[] mechanics;
        }

        [Serializable] sealed class RegionalMonsterArt {
            public SpriteLibraryData[] monsters;
        }

        static readonly string[] PackagedRegions = Array.Empty<string>();
        readonly Dictionary<string, DungeonRegionPack> regionPacks = new Dictionary<string, DungeonRegionPack>();
        readonly Dictionary<string, Library> replacedActors = new Dictionary<string, Library>();
        DungeonArt[] mainDungeons, regionalDungeons;
        StageArt[] mainStages, regionalStages;
        string activeDungeonRegion;
        int dungeonBeforeRegion;
        readonly System.Random placementRandom = new System.Random();

        bool ChooseRegionalSpawn(SpawnArt spawn, out string kind, out string sourceNpc) {
            kind = spawn.kind;
            sourceNpc = spawn.sourceNPC;
            // An omitted rate in the original declaration means the placement is guaranteed.
            if (spawn.spawnChance > 0 && spawn.spawnChance < 100 && placementRandom.Next(100) >= spawn.spawnChance)
                return false;
            if (spawn.choices == null || spawn.choices.Length == 0) return true;
            int sum = 0;
            foreach (var choice in spawn.choices) {
                if (choice.weight < 0) throw new InvalidOperationException("Negative NPC choice weight");
                sum = checked(sum + choice.weight);
            }
            if (sum == 0) throw new InvalidOperationException("Empty NPC choice distribution");
            int draw = placementRandom.Next(sum);
            foreach (var choice in spawn.choices) {
                draw -= choice.weight;
                if (draw >= 0) continue;
                kind = choice.kind;
                sourceNpc = choice.sourceNPC;
                break;
            }
            return true;
        }
        bool regionalSession { get { return activeDungeonRegion != null; } }
        bool peitaSession { get { return activeDungeonRegion == "peita"; } }

        static void AlignRegionalTrapMarkers(StageArt stage) {
            if (stage.spawns == null) return;
            // The temple's third room repeats marker 24 in slots 4 and 6 of
            // the same group. Both have an unconditional, simultaneous start.
            if (stage.id == "hamel-frozen-water-temple-3") {
                SpawnArt first = null;
                for (int i = 0; i < stage.spawns.Length; ++i) {
                    var s = stage.spawns[i];
                    if (s.sourceNPC != "NUI_CHILLING_SPINE_TRAP" || s.sourceSpawnIndex != 24 ||
                        s.encounterIndex != 0 || s.groundLine != 12 || !s.passive || s.countsForClear ||
                        s.spawnDelay != 0 || !string.IsNullOrEmpty(s.spawnAfterDeath) || s.spawnChance != 0 ||
                        s.sourceKeyCode != 0 || s.positions?.Length > 0 || s.choices?.Length > 0) continue;
                    if (first == null) { first = s; continue; }
                    if (s.x != first.x || s.y != first.y || s.nativeDepth != first.nativeDepth || s.facing != first.facing) continue;
                    var unique = new List<SpawnArt>(stage.spawns);
                    unique.RemoveAt(i);
                    stage.spawns = unique.ToArray();
                    break;
                }
                return;
            }

            // Burning Hope Bridge uses distant archer rails. The nearest road
            // projection clamped several different markers to the same bend.
            // These station/depth pairs invert NativePathPoint + NativeNormal
            // (35-unit tangent) at the original XZ starts, on the same deck.
            switch (stage.id) {
                case "velder-bridge-burning-2":
                    AlignBridgeArcher(stage, 142, 32, 4919.12f, 4218.0153f, -8092f);
                    break;
                case "velder-bridge-burning-3":
                    AlignBridgeArcher(stage, 114, 34, 32f, 718.1736f, -7978f);
                    AlignBridgeArcher(stage, 131, 34, 2252.07f, 2704.2993f, -7978f);
                    AlignBridgeArcher(stage, 133, 34, 2252.07f, 2989.9448f, -7978.7295f);
                    break;
                case "velder-bridge-burning-4":
                    AlignBridgeArcher(stage, 91, 29, 2653.64f, 2628.1302f, -7543.575f);
                    AlignBridgeArcher(stage, 93, 29, 2653.64f, 2989.2158f, -7838f);
                    AlignBridgeArcher(stage, 95, 29, 2653.64f, 3203.9282f, -7838f);
                    break;
            }
        }

        static void AlignBridgeArcher(StageArt stage, int marker, int line, float oldX, float x, float depth) {
            var actor = Array.Find(stage.spawns, s => s.sourceNPC == "NUI_GLITER_ARCHER_GREAT_TRAP" &&
                s.sourceSpawnIndex == marker && s.groundLine == line && s.passive && Math.Abs(s.x - oldX) < .05f);
            if (actor == null || stage.surfaces == null) return;
            var rail = Array.Find(stage.surfaces, s => s.id == line && s.npcOnly);
            if (rail == null) return;
            if (line == 34 && x > rail.x2) {
                // Lines 34 and 45 share the native endpoint (2783, 1803, 6318).
                // Only reconnect the background rail, never the walkable bridge.
                var next = Array.Find(stage.surfaces, s => s.id == 45 && s.npcOnly && s.y1 == rail.y2);
                if (next != null) rail.x2 = next.x1;
            }
            if (x < rail.x1 || x > rail.x2) return;
            actor.x = x;
            actor.nativeDepth = depth;
        }

        void AddRegionalMapRoutes() {
            if (regionalStages == null) {
                mainDungeons = catalog.dungeons;
                mainStages = catalog.stages;
                var routes = new List<DungeonArt>(mainDungeons);
                var stages = new List<StageArt>(mainStages);
                foreach (string region in PackagedRegions) {
                    var asset = Resources.Load<TextAsset>("Pixel/" + region + "/catalog");
                    if (!asset) throw new InvalidOperationException("Missing dungeon catalog for " + region);
                    var pack = JsonUtility.FromJson<DungeonRegionPack>(asset.text);
                    foreach (var stage in pack.stages) AlignRegionalTrapMarkers(stage);
                    int offset = stages.Count;
                    foreach (var route in pack.dungeons) {
                        if (route.region != region || route.start < 0 || route.count < 1 ||
                            route.start + route.count > pack.stages.Length)
                            throw new InvalidOperationException("Invalid room range for " + route.id);
                        route.start += offset;
                        routes.Add(route);
                    }
                    stages.AddRange(pack.stages);
                    regionPacks.Add(region, pack);
                }
                regionalStages = stages.ToArray();
                regionalDungeons = routes.ToArray();
                if (musicInitialized) RegisterRegionalMusic();
            }

            for (int index = mainDungeons.Length; index < regionalDungeons.Length; index++) {
                var route = regionalDungeons[index];
                var rooms = new CandidateRoomArt[route.count];
                int zones = 0;
                for (int room = 0; room < rooms.Length; room++) {
                    var stage = regionalStages[route.start + room];
                    int count = Math.Max(1, stage.encounters?.Length ?? 0);
                    zones += count;
                    rooms[room] = new CandidateRoomArt {
                        id = stage.sourceWorldId, width = stage.width, zones = count,
                        spawnCount = stage.spawns?.Length ?? 0, bgm = stage.bgm,
                        bgmAvailable = !string.IsNullOrEmpty(stage.bgm)
                    };
                }
                mapDungeons.Add(new CandidateDungeonArt {
                    id = route.id, region = route.region, title = route.title, sourceGraph = route.sourceGraph,
                    description = route.description, count = rooms.Length, combatZones = zones,
                    runtimeIndex = index, rooms = rooms
                });
            }
        }

        void RegisterRegionalMusic() {
            foreach (var entry in regionPacks)
                foreach (var stage in entry.Value.stages) {
                    string track = stage.bgm;
                    if (!string.IsNullOrEmpty(track) && !sceneMusicAssets.ContainsKey(track))
                        sceneMusicAssets.Add(track, new SceneMusicAsset { id = track, resource = "Pixel/" + entry.Key + "/music/" + track });
                }
        }

        void AddRegionalPostcards() {
            foreach (var entry in regionPacks)
                foreach (var route in entry.Value.dungeons) {
                    var sprite = Picture("Pixel/" + entry.Key + "/postcards/" + route.id);
                    if (!sprite) sprite = Picture(regionalStages[route.start].background);
                    dungeonPostcards[route.id] = new DungeonPostcard { id = route.id, boss = route.boss, sprite = sprite };
                }
        }

        void BindRegionalActors(string region, DungeonRegionPack pack) {
            // Region variants may use the same kind as a mainline or neighboring monster.
            // Keep atlas frames lazy and restore original owners when returning to selection.
            if (pack.actors == null) {
                var index = Resources.Load<TextAsset>("Pixel/" + region + "/monsters");
                var behavior = Resources.Load<TextAsset>("Pixel/" + region + "/behavior");
                if (!index || !behavior) throw new InvalidOperationException("Missing monster definitions for " + region);
                pack.behaviors = JsonUtility.FromJson<PeitaBehaviorDocument>(behavior.text).rows;
                if (region != "peita") {
                    var mechanisms = Resources.Load<TextAsset>("Pixel/" + region + "/mechanics");
                    if (!mechanisms) throw new InvalidOperationException("Missing monster mechanisms for " + region);
                    pack.mechanics = JsonUtility.FromJson<RegionMechanicsDocument>(mechanisms.text).rows;
                }
                var actors = new Dictionary<string, Library>();
                foreach (var actor in JsonUtility.FromJson<RegionalMonsterArt>(index.text).monsters) {
                    libraries.TryGetValue(actor.id, out var original);
                    libraries.Remove(actor.id);
                    try {
                        MakeLibrary(actor, true);
                        actors.Add(actor.id, libraries[actor.id]);
                    } finally {
                        if (original != null) libraries[actor.id] = original;
                        else libraries.Remove(actor.id);
                    }
                }
                pack.actors = actors;
            }
            foreach (var actor in pack.actors) {
                libraries.TryGetValue(actor.Key, out var original);
                replacedActors.Add(actor.Key, original);
                libraries[actor.Key] = actor.Value;
            }
            game.SetPeitaEnemyBehaviors(pack.behaviors);
            if (pack.mechanics != null) game.SetRegionNpcMechanics(pack.mechanics);
            LoadRegionalEffects(region);
        }

        bool TryEnterRegionalDungeon() {
            if (!regionPacks.TryGetValue(mapRegion, out var pack) || mapSelected < 0 || mapSelected >= mapDungeons.Count) return false;
            var row = mapDungeons[mapSelected];
            if (row.region != mapRegion || row.runtimeIndex < mainDungeons.Length ||
                row.runtimeIndex >= regionalDungeons.Length || regionalDungeons[row.runtimeIndex].id != row.id) return false;

            dungeonBeforeRegion = selectedDungeon;
            activeDungeonRegion = row.region;
            catalog.dungeons = regionalDungeons;
            catalog.stages = regionalStages;
            try {
#if UNITY_EDITOR
                // The postcard camera draws the native scenery alone and has no monster layer.
                if (!capturingRegionalScenery)
#endif
                    BindRegionalActors(row.region, pack);
                while (stagesRoot.childCount < catalog.stages.Length)
                    CreateStageLayers(stagesRoot.childCount, false);
                StartSelectedCatalogDungeon();
            } catch {
                EndRegionalDungeon();
                throw;
            }
            return true;
        }

        void EndRegionalDungeon() {
            CancelMobileRoomWarmup();
            activeDungeonRegion = null;
            game.RegionalVisualCue=null;
            game.RegionSpellContactArt=null;
            regionCasts.Clear();
            regionalFx.Clear();
            foreach (var actor in replacedActors) {
                if (actor.Value == null) libraries.Remove(actor.Key);
                else libraries[actor.Key] = actor.Value;
            }
            replacedActors.Clear();
            catalog.dungeons = mainDungeons;
            catalog.stages = mainStages;
            game.SetPeitaEnemyBehaviors(null);
            selectedDungeon = previewDungeon = dungeonBeforeRegion;
            adventureStarted = false;
            shownRoom = previousRoom = cameraFollowRoom = -1;
            accumulator = 0;
            ConfigureRooms();
            RebuildRoom();
            ResetAudioTracking();
        }
    }
}
