namespace ElswordPixel {
    public sealed partial class GameModel {
        // These NPCs map INIT_STATE.DOWN_DAMAGE_LAND_FRONT and FLY_DAMAGE_FRONT
        // to a regular hit or Wait. Scripted moves such as Cutty Sark's crossbow
        // fall own their own poses and never enter the ordinary knockdown timer.
        static HitReaction? SourceDownReplacement(Enemy enemy) {
            switch (enemy?.sourceNPC) {
                case "NUI_CUTTYSARK":
                case "NUI_CORAL_SERPENT":
                case "NUI_DARK_NEPHILIM":
                case "NUI_GLITER_VANGUARD":
                    return HitReaction.None;
                case "NUI_PARASITE":
                case "NUI_MAGMANTA":
                case "NUI_AMETHYST":
                case "NUI_AVALANCHE":
                case "NUI_SHADOW_MASTER":
                case "NUI_PLANT_OVERLOAD":
                case "NUI_PLANT_OVERLOAD_QUEST":
                    return HitReaction.Hurt;
                default:
                    return null;
            }
        }
    }
}
