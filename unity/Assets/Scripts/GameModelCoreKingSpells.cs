using System;

namespace ElswordPixel
{
    public sealed partial class GameModel
    {
        // SelectSpell locks slot 2 at 2.03s. Each subsequent cast uses that same
        // element, even if its extractor breaks before the other three do.
        const string CoreKingSpell = "NASOD_KING_SPELLATTACK";
        const float CoreKingWarningLead = .5f;
        static readonly float[] CoreKingCastTimes = { 4.433f, 5.033f, 5.633f };
        static readonly int[][] CoreKingFireStarts =
        {
            new[] { 1, 9, 23, 44 },
            new[] { 10, 21, 35 },
            new[] { 11, 22, 38, 41 }
        };

        readonly CoreHardLocalLandV21[] coreKingTargets = new CoreHardLocalLandV21[4];
        Enemy coreKingCaster;
        int coreKingTargetCount, coreKingTargetIndex;
        float coreKingRelease;

        public int CoreKingWarningCount
        {
            get
            {
                return coreKingCaster != null && coreKingCaster.hp > 0 &&
                    coreKingCaster.npcState == CoreKingSpell && coreKingCaster.npcTime < coreKingRelease &&
                    CoreHardClosureScopeV21() ? coreKingTargetCount : 0;
            }
        }

        public bool TryGetCoreKingWarning(int index, out float x, out float y, out float seconds)
        {
            x = y = seconds = 0;
            if (index < 0 || index >= CoreKingWarningCount) return false;
            var land = coreKingTargets[index];
            x = land.x;
            y = land.y;
            seconds = coreKingRelease - coreKingCaster.npcTime;
            return true;
        }

        void ClearCoreKingSpell()
        {
            coreKingCaster = null;
            coreKingTargetIndex = coreKingTargetCount = 0;
            coreKingRelease = 0;
        }

        void PrepareCoreKingWave(Enemy king, float from, float to)
        {
            if (!CoreHardClosureScopeV21()) return;
            int element = CoreHardCallbackUserIntV21(king, 2);
            if (element == 0) return;
            foreach (float release in CoreKingCastTimes)
            {
                float warning = release - CoreKingWarningLead;
                if (from >= warning || to < warning) continue;
                coreKingCaster = king;
                coreKingRelease = release;
                coreKingTargetIndex = 0;
                if (element == 1)
                {
                    // FlameEdgeAttack reads a rotating group of fixed platform starts.
                    var starts = CoreKingFireStarts[CoreHardCallbackUserIntV21(king, 3)];
                    coreKingTargetCount = starts.Length;
                    for (int i = 0; i < starts.Length; ++i)
                    {
                        int id = starts[i];
                        var start = Array.Find(coreHardClosureV21.starts, s => s.start == id);
                        coreKingTargets[i] = new CoreHardLocalLandV21
                        {
                            x = start.x, y = start.y, z = start.z, line = start.line
                        };
                    }
                }
                else
                {
                    // Hard uses the inclusive range 0..3 for ice, rocks and lightning.
                    // Roll once per target on the simulation clock. The renderer never
                    // advances the RNG or re-aims a warning when the player moves.
                    coreKingTargetCount = coreKingTargets.Length;
                    for (int i = 0; i < coreKingTargetCount; ++i)
                        coreKingTargets[i] = CoreHardRandomLandForRequestV21(null);
                }
                break;
            }
        }

        CoreHardLocalLandV21 CoreKingSpellLand(Enemy king, CoreHardNativeRequestV21 req, string key)
        {
            if (king == coreKingCaster && req.state == CoreKingSpell &&
                Math.Abs(req.sourceTime - coreKingRelease) < .0001f && coreKingTargetIndex < coreKingTargetCount)
                return coreKingTargets[coreKingTargetIndex++];
            return CoreHardRandomLandForRequestV21(key);
        }

        void MoveCoreKingFallingEffect(NpcEffectInstance fx, CoreHardCasterRuntimeV21 a, float oldX, float dt, float to)
        {
            if (a.settled) return;
            var rule = a.rule;
            float oldY = fx.y;
            fx.y += a.vy * dt + rule.gravity * dt * dt * .5f;
            a.vy += rule.gravity * dt;
            var support = Surface(a.line);
            if (support == null || a.vy > 0) return;
            float floor = (fx.hasSourceLandY ? fx.sourceLandY : support.Y(fx.x)) - rule.landOffset;
            if (oldY < floor || fx.y > floor) return;

            // A diagonal shard can cross the end of a span in the impact step.
            // Check its position at the crossing, not at the end of that step.
            float t = oldY > fx.y ? (oldY - floor) / (oldY - fx.y) : 1;
            float hitX = oldX + (fx.x - oldX) * t;
            if (hitX < support.x1 - .02f || hitX > support.x2 + .02f) return;
            fx.y = floor;
            a.vy *= -.1f;
            // Keep the visible rebound, then rest once the next arc is below
            // a quarter of a world unit. Otherwise gravity causes a new hit every tick.
            if (rule.gravity < 0 && a.vy * a.vy < -rule.gravity * .5f)
            {
                a.vy = 0;
                a.settled = true;
            }
            CoreClosureEventV21("local-actual-source-support-land", fx.owner, fx, a.request, "UseLand", 0,
                true, "Source support=" + a.line + ";sourceBounce.1", fx.bornAt + to);
        }
    }
}
