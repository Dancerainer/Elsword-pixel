using System;
using UnityEngine;
using UnityEngine.UI;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        const string ProfessionPreference = "player.profession";
        string selectedProfessionId = "lk";
        GameModel professionPreview;
        bool professionInitialized, professionMenuOpen;
        int professionFocus;
        RectTransform professionSheet;

        string SelectedProfessionId { get { EnsureProfessionSelection(); return selectedProfessionId; } }
        Sprite ProfessionPortrait(string id) { return id == "bm" ? BladeMasterPortrait() : Picture("Pixel/ui/portrait"); }
        bool UsesMenuProfession { get { return !adventureStarted || openMenu == "dungeons" ||
            (menuOrigin == "dungeons" && (openMenu == "loadout" || openMenu == "guide")); } }
        GameModel MenuGame {
            get {
                if (!UsesMenuProfession) return game;
                EnsureProfessionSelection();
                if (professionPreview == null || professionPreview.ProfessionId != selectedProfessionId) {
                    professionPreview = new GameModel(selectedProfessionId);
                    LoadProfessionLoadout(professionPreview);
                }
                return professionPreview;
            }
        }

        void EnsureProfessionSelection() {
            if (professionInitialized) return;
            professionInitialized = true;
            string saved = runAutomatedPlaythrough || calibrationRun || rubenReview ? "lk" : PlayerPrefs.GetString(ProfessionPreference,"lk");
            selectedProfessionId = saved == "bm" ? "bm" : "lk";
        }

        static string ProfessionLoadoutKey(GameModel model, int slot) {
            return (model.IsBladeMaster ? "bm.skill." : "lk.skill.") + slot;
        }

        void LoadProfessionLoadout(GameModel model) {
            var saved = new string[GameModel.SkillSlotCount];
            for (int i = 0; i < saved.Length; i++) saved[i] = PlayerPrefs.GetString(ProfessionLoadoutKey(model,i),"");
            model.RestoreLoadout(saved);
        }

        void SaveProfessionLoadout(GameModel model) {
            for (int i = 0; i < GameModel.SkillSlotCount; i++)
                PlayerPrefs.SetString(ProfessionLoadoutKey(model,i),model.GetEquippedSkill(i).id);
            PlayerPrefs.Save();
            if (ReferenceEquals(model,game) && professionPreview != null && professionPreview.ProfessionId == model.ProfessionId)
                professionPreview = null;
        }

        void CommitSelectedProfession() {
            EnsureProfessionSelection();
            var selected = MenuGame;
            var loadout = new string[GameModel.SkillSlotCount];
            for (int i = 0; i < loadout.Length; i++) loadout[i] = selected.GetEquippedSkill(i).id;
            if (selected.IsBladeMaster) { EnsureBladeMasterArt(); EnsureBladeMasterCommandEffects(); }
            bool changed = game.ProfessionId != selectedProfessionId;
            if (changed) {
                bool paused = game.paused;
                ClearInput();
                heroWarmGeneration++;
                heroWarmSkill = null;
                game = new GameModel(selectedProfessionId);
                game.ConfigureAwakening(1);
                game.paused = paused;
            }
            game.RestoreLoadout(loadout);
            professionMenuOpen = false;
            if (professionSheet) professionSheet.gameObject.SetActive(false);
            if (changed) {
                RestoreSceneArt();
                ConfigureCombatHud();
                ResetAudioTracking();
            }
        }

        void PrepareProfessionMenu() {
            var map = safeRoot.Find("Dungeon Root");
            if (!map) return;
            professionSheet = safeRoot.Find("Profession Sheet") as RectTransform;
            if (map.Find("Dungeon Profession") && professionSheet) {
                professionSheet.gameObject.SetActive(false);
                return;
            }
            var guide = safeRoot.Find("Menu Root/Guide Content");
            foreach (string group in new[]{"GROUND","AIR"}) {
                var card = guide ? guide.Find("Commands "+group) : null;
                if (!card) continue;
                if (!card.Find(group+" input 5")) Label(group+" input 5","",new Rect(14,5,176,24),14,C(0xeef5f5),TextAnchor.MiddleLeft,card);
                if (!card.Find(group+" move 5")) Label(group+" move 5","",new Rect(192,5,234,24),13,C(0xaec8d0),TextAnchor.MiddleLeft,card);
            }
            if(!map.Find("Dungeon Profession")) Button("Dungeon Profession","CLASS / LORD KNIGHT",new Rect(224,14,286,41),"profession-open",12,map);
            professionSheet = Panel("Profession Sheet",new Rect(0,0,960,540),C(0x08121e,.98f),safeRoot).rectTransform;
            professionSheet.GetComponent<Image>().raycastTarget = true;
            AddMenuBackdrop(professionSheet,C(0x08121e,.98f));
            Label("Profession Heading","CHOOSE YOUR CLASS",new Rect(60,438,840,45),28,C(0xffe3a3),TextAnchor.MiddleCenter,professionSheet);
            Label("Profession Subtitle","Your choice and skill loadout are saved for the next dungeon.",new Rect(60,400,840,30),14,C(0xb4ccd9),TextAnchor.MiddleCenter,professionSheet);
            for (int i = 0; i < 2; i++) {
                string id = i == 0 ? "lk" : "bm";
                float x = 138 + i * 352;
                Button("Profession Card "+id,"",new Rect(x,125,332,252),"profession-select:"+id,14,professionSheet);
                var card = professionSheet.Find("Profession Card "+id);
                var portrait = Panel("Profession Portrait "+id,new Rect(108,137,116,96),Color.white,card);
                portrait.preserveAspect = true;
                Label("Profession Name "+id,i == 0 ? "LORD KNIGHT" : "BLADE MASTER",new Rect(12,96,308,35),23,C(0xffdf98),TextAnchor.MiddleCenter,card);
                WrappedLabel("Profession Description "+id,i == 0 ? "ELSWORD\nHeavy sword combos and sweeping power." : "RAVEN\nFast sword chains and Nasod-arm attacks.",new Rect(20,40,292,52),13,C(0xcce0e8),card,TextAnchor.MiddleCenter);
                Label("Profession Status "+id,"",new Rect(16,10,300,25),12,C(0x9ee5d3),TextAnchor.MiddleCenter,card);
            }
            Button("Profession Back","BACK",new Rect(360,53,240,46),"profession-close",14,professionSheet);
            professionSheet.gameObject.SetActive(false);
        }

        bool ProfessionAction(string action) {
            if (action == "profession-open") {
                if (openMenu != "dungeons" || mobileProductEntryRunning) return true;
                EnsureProfessionSelection();
                professionFocus = selectedProfessionId == "bm" ? 1 : 0;
                professionMenuOpen = true;
                ClearInput();
                RenderProfessionMenu();
                return true;
            }
            if (action == "profession-close") {
                professionMenuOpen = false;
                ClearInput();
                RenderProfessionMenu();
                return true;
            }
            if (action.StartsWith("profession-select:",StringComparison.Ordinal)) {
                if (openMenu != "dungeons" || mobileProductEntryRunning) return true;
                string id = action.Substring("profession-select:".Length);
                if (id != "lk" && id != "bm") return true;
                selectedProfessionId = id;
                professionInitialized = true;
                professionPreview = null;
                skillFilter = "All"; skillPage = 0; selectedSlot = 0;
                selectedSkillId = MenuGame.GetEquippedSkill(0).id;
                if (!runAutomatedPlaythrough && !calibrationRun) {
                    PlayerPrefs.SetString(ProfessionPreference,id);
                    PlayerPrefs.Save();
                }
                professionMenuOpen = false;
                ClearInput();
                RenderMenus();
                return true;
            }
            return professionMenuOpen;
        }

        bool HandleProfessionKeyboard() {
            if (settingsOpen) return false;
            if (professionMenuOpen) {
                if (HardwareDown(KeyCode.Escape) || HardwareDown(KeyCode.C)) Action("profession-close");
                else if (HardwareDown(KeyCode.LeftArrow) || HardwareDown(KeyCode.RightArrow) || HardwareDown(KeyCode.Tab)) {
                    professionFocus = 1 - professionFocus;
                    RenderProfessionMenu();
                } else if (ConfirmDown()) Action("profession-select:"+(professionFocus == 0 ? "lk" : "bm"));
                return true;
            }
            if (openMenu == "dungeons" && HardwareDown(KeyCode.C)) { Action("profession-open"); return true; }
            return false;
        }

        void RenderProfessionMenu() {
            EnsureProfessionSelection();
            if (professionSheet) professionSheet.gameObject.SetActive(professionMenuOpen && openMenu == "dungeons");
            TextValue("Dungeon Profession Text",(KeyboardMode ? "CLASS [C] / " : "CLASS / ")+(selectedProfessionId == "bm" ? "BLADE MASTER" : "LORD KNIGHT"));
            if (!professionMenuOpen) return;
            professionSheet.SetAsLastSibling();
            for (int i = 0; i < 2; i++) {
                string id = i == 0 ? "lk" : "bm";
                images["Profession Card "+id].color = C(professionFocus == i ? 0x426271u : 0x203746u);
                images["Profession Portrait "+id].sprite = ProfessionPortrait(id);
                TextValue("Profession Status "+id,selectedProfessionId == id ? "SELECTED" : "SELECT CLASS");
            }
        }

        void RenderProfessionLoadout() {
            var model = MenuGame;
            string[] filters = model.IsBladeMaster ? new[]{"All","Base","Sword Taker","Blade Master"} : new[]{"All","Base","Sword Knight","Lord Knight"};
            for (int i = 0; i < filters.Length; i++) {
                string key = "Skill Filter "+i;
                if (!images.TryGetValue(key,out var filter)) continue;
                filter.GetComponent<TouchControl>().action = "filter:"+filters[i];
                filter.color = C(skillFilter == filters[i] ? 0x35646cu : 0x152d3cu);
                TextValue(key+" Text",i == 0 ? "ALL SKILLS" : filters[i].ToUpperInvariant());
            }
            if (openMenu == "loadout") TextValue("Menu Title",model.ProfessionName.ToUpperInvariant()+" / SKILLS");
            if (openMenu == "guide") {
                TextValue("Menu Title",model.ProfessionName.ToUpperInvariant()+" / COMMANDS");
                TextValue("Guide Note",CommandGuideNote(model.IsBladeMaster));
            }
            RenderProfessionCommandGroups(model);
        }

        string CommandGuideNote(bool bladeMaster) {
            if (KeyboardMode) return bladeMaster ?
                ">> DASH  /  ^ JUMP  /  Z SWORD  /  X NASOD ARM\nLink sword strikes, launchers and aerial attacks. CTRL awakens. DOWN fast-falls." :
                "Follow the green LINK cue. >>^ZZZ spins until landing. Release direction to stop after landing.\n>>XXX: briefly hold the second X. ^X: strike on descent. CTRL: awaken. F3: collision bounds.";
            const string button = "Tap JUMP on the right for ^. Pull down to fall faster. Push to the outer ring to sprint.\n";
            const string stick = "Push up to jump (^), down to fall faster, or out to the ring to sprint.\n";
            const string bm = "Z uses the sword. X uses the Nasod arm. Link ground and aerial attacks.";
            const string lk = "Z is light, X is heavy. Follow the green LINK cue. For >>XXX, briefly hold the second X.";
            if (useTouchJumpButton) return bladeMaster ? button + bm : button + lk;
            return bladeMaster ? stick + bm : stick + lk;
        }

        void RenderProfessionCommandGroups(GameModel model) {
            var commands = model.CommandGuide;
            string[] groups = {"GROUND","DASH","AIR","HOLD & RELEASE"};
            TextValue("HOLD & RELEASE heading",model.IsBladeMaster?"FOLLOW-UPS":"HOLD & RELEASE");
            int[] starts = model.IsBladeMaster ? new[]{0,6,8,14} : new[]{0,5,9,14};
            int[] counts = model.IsBladeMaster ? new[]{6,2,6,2} : new[]{5,4,5,2};
            int[] capacities = {6,4,6,2};
            for (int group = 0; group < groups.Length; group++)
                for (int i = 0; i < capacities[group]; i++) {
                    string inputKey=groups[group]+" input "+i, moveKey=groups[group]+" move "+i;
                    bool present=i<counts[group];
                    if(labels.TryGetValue(inputKey,out var input)) {
                        input.gameObject.SetActive(present);
                        PlaceMenuItem(input.transform,new Rect(14,115-i*(counts[group]>5?22:26),176,24));
                    }
                    if(labels.TryGetValue(moveKey,out var move)) {
                        move.gameObject.SetActive(present);
                        PlaceMenuItem(move.transform,new Rect(192,115-i*(counts[group]>5?22:26),234,24));
                    }
                    if(!present)continue;
                    int index = starts[group]+i;
                    var parts = index < commands.Length ? commands[index].Split(new[]{" / "},StringSplitOptions.None) : new[]{""};
                    bool launchFollowup=model.IsBladeMaster&&group==3&&i==0;
                    TextValue(inputKey,launchFollowup?"^ v X Z":parts[0].Trim());
                    TextValue(moveKey,launchFollowup?"LAUNCHER STAND RESET":parts.Length > 1 ? parts[1].Trim() : "");
                }
        }
    }
}
