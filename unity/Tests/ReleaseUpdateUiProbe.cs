using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ElswordPixel {
    // Test-only source. The cached player builder calls Attach after InitializeScene.
    public sealed class ReleaseUpdateUiProbeDriver : MonoBehaviour {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Attach() {
            if (!FindObjectOfType<ReleaseUpdateUiProbeDriver>() &&
                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EL_RELEASE_UPDATE_PROOF"))) {
                Application.runInBackground = true;
                new GameObject("Release update UI proof").AddComponent<ReleaseUpdateUiProbeDriver>();
            }
        }

        IEnumerator Start() {
            yield return null;
            string output = Environment.GetEnvironmentVariable("EL_RELEASE_UPDATE_PROOF");
            Directory.CreateDirectory(output);
            var scene = FindObjectOfType<DemoScene>();
            if (!scene) {
                File.WriteAllText(Path.Combine(output, "failed.txt"), "DemoScene was not initialized.");
                Application.Quit(2);
                yield break;
            }
            var flows = new Stack<IEnumerator>();
            flows.Push(scene.RunReleaseUpdateUiProbe(output));
            while (flows.Count > 0) {
                object current = null;
                bool moved = false;
                Exception failure = null;
                try { moved = flows.Peek().MoveNext(); if (moved) current = flows.Peek().Current; }
                catch (Exception error) { failure = error; }
                if (failure != null) {
                    while (flows.Count > 0) {
                        try { (flows.Pop() as IDisposable)?.Dispose(); }
                        catch (Exception cleanup) { Debug.LogException(cleanup); }
                    }
                    File.WriteAllText(Path.Combine(output, "failed.txt"), failure.ToString());
                    Debug.LogException(failure);
                    Application.Quit(2);
                    yield break;
                }
                if (!moved) { (flows.Pop() as IDisposable)?.Dispose(); continue; }
                if (current is IEnumerator nested) { flows.Push(nested); continue; }
                yield return current;
            }
            Application.Quit(0);
        }
    }

    public sealed partial class DemoScene {
        [Serializable]
        sealed class ReleaseUpdateUiProofResult {
            public string scope = "Unity UI with injected release metadata and the real once-per-launch request-claim gate. Independent fresh-launch fixtures explicitly reset the static checked flag and both instance flags; the original static value is restored. No HTTP, APK build, upload, or external browser navigation.";
            public int width, height;
            public string profession;
            public string[] checks, openedUrls;
        }

        static void ReleaseUpdateProofNeed(bool value, string label, List<string> checks) {
            if (!value) throw new Exception(label);
            checks.Add(label);
        }

        static GitHubReleaseData ReleaseUpdateProofRelease(string version) {
            return new GitHubReleaseData {
                tag_name = "v" + version,
                html_url = "https://github.com/Dancerainer/Elsword-pixel/releases/tag/v" + version,
                assets = new[] { new GitHubReleaseAssetData {
                    name = "Elsword-Pixel-" + version + ".apk", state = "uploaded", size = 123456
                } }
            };
        }

        Transform ReleaseUpdateProofShade() {
            var shade = safeRoot.Find("Release Update Shade");
            if (!shade || !shade.gameObject.activeInHierarchy)
                throw new Exception("Release Update Shade is not active in the current safe-area root.");
            return shade;
        }

        List<RaycastResult> ReleaseUpdateProofHits(Vector2 point, out PointerEventData pointer) {
            if (!EventSystem.current) throw new Exception("No current EventSystem.");
            Canvas.ForceUpdateCanvases();
            pointer = new PointerEventData(EventSystem.current) { position = point, pointerId = 946 };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits;
        }

        void ReleaseUpdateProofBackdrop(List<string> checks) {
            var shade = ReleaseUpdateProofShade();
            var points = new[] {
                new Vector2(3, 3), new Vector2(Screen.width - 4, 3),
                new Vector2(3, Screen.height - 4), new Vector2(Screen.width - 4, Screen.height - 4)
            };
            for (int i = 0; i < points.Length; i++) {
                PointerEventData pointer;
                var hits = ReleaseUpdateProofHits(points[i], out pointer);
                bool covered = hits.Count > 0 && (hits[0].gameObject.transform == shade ||
                    hits[0].gameObject.transform.IsChildOf(shade));
                ReleaseUpdateProofNeed(covered, "Modal blocks physical screen corner " + i, checks);
            }
        }

        void ReleaseUpdateProofTap(string name, List<string> checks, Action beforeRelease) {
            var shade = ReleaseUpdateProofShade();
            TouchControl control = null;
            foreach (var item in shade.GetComponentsInChildren<TouchControl>())
                if (item.name == name) { control = item; break; }
            ReleaseUpdateProofNeed(control && control.enabled && control.tapOnRelease,
                name + " is an enabled tap-on-release control", checks);
            var rect = (RectTransform)control.transform;
            Vector2 center = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            PointerEventData pointer;
            var hits = ReleaseUpdateProofHits(center, out pointer);
            bool reachable = hits.Count > 0 && hits[0].gameObject.GetComponentInParent<TouchControl>() == control;
            if (!reachable) {
                var names = new List<string>();
                foreach (var hit in hits) names.Add(hit.gameObject.name);
                throw new Exception(name + " is blocked at " + center + ": " + string.Join(", ", names));
            }
            checks.Add(name + " is the first actual UI raycast target");
            ExecuteEvents.Execute(control.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            beforeRelease?.Invoke();
            ExecuteEvents.Execute(control.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        }

        internal IEnumerator RunReleaseUpdateUiProbe(string output) {
            var checks = new List<string>();
            var openedUrls = new List<string>();
            var originalOpener = releasePageOpener;
            bool originalCheckedThisSession = releaseUpdateCheckedThisSession;
            var activeModel = game;
            string activeProfession = game.ProfessionId;
            string selectedProfession = SelectedProfessionId;
            var originalPortrait = images["Portrait"].sprite;
            string originalName = labels["Name"].text;
            var preferences = new Dictionary<string, string>();
            preferences[ProfessionPreference] = PlayerPrefs.HasKey(ProfessionPreference) ? PlayerPrefs.GetString(ProfessionPreference) : null;
            foreach (string id in new[] { "lk", "bm" }) for (int i = 0; i < GameModel.SkillSlotCount; i++) {
                string key = id + ".skill." + i;
                preferences[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            }
            releasePageOpener = url => openedUrls.Add(url);
            try {
                ReleaseUpdateProofNeed(!runAutomatedPlaythrough && !adventureStarted,
                    "Ordinary startup is idle and does not run an automated dungeon", checks);
                ReleaseUpdateProofNeed(ReleaseUpdateBuild(RuntimePlatform.Android, "com.elswordpixel.rubenelder"),
                    "The public Android package uses the GitHub update feed", checks);
                ReleaseUpdateProofNeed(!ReleaseUpdateBuild(RuntimePlatform.Android, "com.elswordpixel.demo"),
                    "Internal APKs cannot mistake a different package for their update", checks);
                ReleaseUpdateProofNeed(!ReleaseUpdateBuild(RuntimePlatform.WindowsPlayer, "com.elswordpixel.rubenelder") &&
                    !ReleaseUpdateBuild(RuntimePlatform.WindowsEditor, "com.elswordpixel.rubenelder"),
                    "Desktop and editor never enable release requests", checks);
                SetMenu("dungeons");
                yield return new WaitForEndOfFrame();
                ReleaseUpdateProofNeed(TryClaimStartupReleaseCheck() && releaseUpdateCheckedThisSession,
                    "The first idle lobby can claim exactly one release check", checks);
                ReleaseUpdateProofNeed(!TryClaimStartupReleaseCheck(),
                    "Another frame in the same lobby cannot claim a second check", checks);
                CaptureOffscreenFrame(Path.Combine(output, "lobby-before-update.png"));
                ReleaseUpdateProofNeed(!ReleaseUpdatePromptOpen, "No prompt before an eligible release is supplied", checks);

                ReleaseUpdateProofNeed(!QueueReleaseUpdate("1.0.2", null), "Null release is rejected", checks);
                ReleaseUpdateProofNeed(!QueueReleaseUpdate("1.0.2", ReleaseUpdateProofRelease("1.0.1")), "Older release is rejected", checks);
                ReleaseUpdateProofNeed(!QueueReleaseUpdate("1.0.2", ReleaseUpdateProofRelease("1.0.2")), "Equal release is rejected", checks);
                var invalid = ReleaseUpdateProofRelease("2.0.0");
                invalid.html_url = "https://example.invalid/releases/tag/v2.0.0";
                ReleaseUpdateProofNeed(!QueueReleaseUpdate("1.0.2", invalid), "Untrusted release URL is rejected", checks);
                invalid = ReleaseUpdateProofRelease("2.0.0"); invalid.assets = new GitHubReleaseAssetData[0];
                ReleaseUpdateProofNeed(!QueueReleaseUpdate("1.0.2", invalid), "Release without an uploaded APK is rejected", checks);
                UpdateReleaseUpdatePrompt();
                ReleaseUpdateProofNeed(!ReleaseUpdatePromptOpen && openedUrls.Count == 0,
                    "Rejected releases remain silent", checks);

                SetMenu("loadout");
                ReleaseUpdateProofNeed(QueueReleaseUpdate("1.0.2", ReleaseUpdateProofRelease("2.0.0")),
                    "Valid release is accepted while another menu is open", checks);
                UpdateReleaseUpdatePrompt();
                yield return new WaitForEndOfFrame();
                ReleaseUpdateProofNeed(!ReleaseUpdatePromptOpen && openMenu == "loadout",
                    "A pending offer does not interrupt the loadout menu", checks);
                adventureStarted = true; SetMenu("dungeons");
                ReleaseUpdateProofNeed(!AdvanceStartupReleaseUpdateWindow(),
                    "Starting a run permanently closes the startup update window", checks);
                ReleaseUpdateProofNeed(releaseUpdateStartupWindowClosed && pendingReleaseUpdate == null,
                    "Closing the startup window discards the pending offer", checks);
                ReleaseUpdateProofNeed(releaseUpdateCheckedThisSession && !TryClaimStartupReleaseCheck(),
                    "Entering a dungeon permanently consumes the launch check", checks);
                UpdateReleaseUpdatePrompt();
                yield return new WaitForEndOfFrame();
                ReleaseUpdateProofNeed(!ReleaseUpdatePromptOpen,
                    "The discarded offer does not interrupt the map of an active run", checks);
                adventureStarted = false;
                ReleaseUpdateProofNeed(!AdvanceStartupReleaseUpdateWindow(),
                    "Returning to the lobby does not reopen the startup window", checks);
                UpdateReleaseUpdatePrompt();
                yield return new WaitForEndOfFrame();
                ReleaseUpdateProofNeed(!ReleaseUpdatePromptOpen && pendingReleaseUpdate == null,
                    "Returning to the idle lobby never shows a discarded offer", checks);
                ReleaseUpdateProofNeed(!TryClaimStartupReleaseCheck(),
                    "Returning from a dungeon cannot claim another release check", checks);
                ReleaseUpdateProofNeed(!QueueReleaseUpdate("1.0.2", ReleaseUpdateProofRelease("2.0.1")),
                    "A late network result is rejected after dungeon entry", checks);

                // Explicit fixture boundary: emulate a fresh app launch without issuing HTTP.
                releaseUpdateCheckedThisSession = false;
                releaseUpdateStartupWindowClosed = false;
                releaseUpdatePromptHandled = false;
                ReleaseUpdateProofNeed(TryClaimStartupReleaseCheck(),
                    "Fresh-launch Later fixture can claim its one release check", checks);
                ReleaseUpdateProofNeed(QueueReleaseUpdate("1.0.2", ReleaseUpdateProofRelease("2.0.1")),
                    "Fresh-launch Later fixture accepts its first valid release", checks);
                UpdateReleaseUpdatePrompt();
                yield return new WaitForEndOfFrame();
                ReleaseUpdateProofNeed(ReleaseUpdatePromptOpen && openMenu == "dungeons" && game.paused,
                    "The first offer opens in the fresh-launch idle lobby", checks);
                ReleaseUpdateProofBackdrop(checks);

                Action("settings");
                ReleaseUpdateProofNeed(!settingsOpen && ReleaseUpdatePromptOpen,
                    "Modal consumes the settings action", checks);
                Action("profession-open");
                ReleaseUpdateProofNeed(!professionMenuOpen && ReleaseUpdatePromptOpen,
                    "Modal consumes the class-selection action", checks);
                Action("loadout");
                ReleaseUpdateProofNeed(openMenu == "dungeons" && ReleaseUpdatePromptOpen,
                    "Modal consumes the loadout action", checks);
                Action("dungeon-enter");
                ReleaseUpdateProofNeed(ReferenceEquals(game, activeModel) && !adventureStarted &&
                    !mobileProductEntryRunning && openMenu == "dungeons" && ReleaseUpdatePromptOpen,
                    "Modal prevents dungeon entry", checks);
                CaptureOffscreenFrame(Path.Combine(output, "update-offer-" + Screen.width + "x" + Screen.height + ".png"));
                ReleaseUpdateProofTap("Release Update Later", checks, () =>
                    ReleaseUpdateProofNeed(ReleaseUpdatePromptOpen && openedUrls.Count == 0,
                        "Later waits for pointer release", checks));
                ReleaseUpdateProofNeed(!ReleaseUpdatePromptOpen && openedUrls.Count == 0,
                    "Later closes without opening a browser", checks);
                ReleaseUpdateProofNeed(releaseUpdatePromptHandled && pendingReleaseUpdate == null,
                    "Later consumes the single prompt for this app launch", checks);
                ReleaseUpdateProofNeed(!QueueReleaseUpdate("1.0.2", ReleaseUpdateProofRelease("2.0.1")),
                    "Later rejects the same version for the rest of the launch", checks);
                ReleaseUpdateProofNeed(!QueueReleaseUpdate("1.0.2", ReleaseUpdateProofRelease("2.0.2")),
                    "Later also rejects newer versions for the rest of the launch", checks);
                SetMenu("loadout"); SetMenu("dungeons");
                UpdateReleaseUpdatePrompt();
                yield return new WaitForEndOfFrame();
                ReleaseUpdateProofNeed(!ReleaseUpdatePromptOpen,
                    "Returning from another menu after Later cannot show another prompt", checks);
                ReleaseUpdateProofNeed(!TryClaimStartupReleaseCheck(),
                    "Returning to the lobby after Later cannot request another check", checks);

                // Independent fresh-launch UI fixture for the Open button, not a second offer in one launch.
                releaseUpdateCheckedThisSession = false;
                releaseUpdateStartupWindowClosed = false;
                releaseUpdatePromptHandled = false;
                ReleaseUpdateProofNeed(TryClaimStartupReleaseCheck(),
                    "Fresh-launch Open fixture can claim its one release check", checks);
                ReleaseUpdateProofNeed(QueueReleaseUpdate("1.0.2", ReleaseUpdateProofRelease("2.0.2")),
                    "Fresh-launch Open fixture accepts its first valid release", checks);
                UpdateReleaseUpdatePrompt();
                yield return new WaitForEndOfFrame();
                ReleaseUpdateProofNeed(ReleaseUpdatePromptOpen, "Fresh-launch Open fixture has an active prompt", checks);
                ReleaseUpdateProofTap("Release Update Open", checks, () =>
                    ReleaseUpdateProofNeed(ReleaseUpdatePromptOpen && openedUrls.Count == 0,
                        "Open waits for pointer release", checks));
                ReleaseUpdateProofNeed(!ReleaseUpdatePromptOpen && openedUrls.Count == 1 &&
                    openedUrls[0] == "https://github.com/Dancerainer/Elsword-pixel/releases/tag/v2.0.2",
                    "Open requests exactly the validated GitHub release page", checks);
                ReleaseUpdateProofNeed(releaseUpdatePromptHandled && pendingReleaseUpdate == null,
                    "Open consumes the single prompt for this app launch", checks);
                ReleaseUpdateProofNeed(!QueueReleaseUpdate("1.0.2", ReleaseUpdateProofRelease("2.0.3")),
                    "Open rejects any later version during the same launch", checks);
                HandleReleaseUpdateAction("update-open");
                UpdateReleaseUpdatePrompt();
                ReleaseUpdateProofNeed(openedUrls.Count == 1 && !ReleaseUpdatePromptOpen,
                    "A stale Open action cannot navigate a second time", checks);
                ReleaseUpdateProofNeed(!TryClaimStartupReleaseCheck(),
                    "Returning from the release page cannot request another check", checks);
                ReleaseUpdateProofNeed(ReferenceEquals(game, activeModel) && game.ProfessionId == activeProfession &&
                    SelectedProfessionId == selectedProfession && images["Portrait"].sprite == originalPortrait &&
                    labels["Name"].text == originalName,
                    "Update flow preserves the hero model, selected class, portrait, and name", checks);
                foreach (var item in preferences) {
                    string current = PlayerPrefs.HasKey(item.Key) ? PlayerPrefs.GetString(item.Key) : null;
                    ReleaseUpdateProofNeed(current == item.Value, "Preference unchanged: " + item.Key, checks);
                }
                yield return new WaitForEndOfFrame();
                CaptureOffscreenFrame(Path.Combine(output, "lobby-after-update.png"));
                File.WriteAllLines(Path.Combine(output, "passed.txt"), checks);
                File.WriteAllText(Path.Combine(output, "result.json"), JsonUtility.ToJson(new ReleaseUpdateUiProofResult {
                    width = Screen.width, height = Screen.height, profession = activeProfession,
                    checks = checks.ToArray(), openedUrls = openedUrls.ToArray()
                }, true));
            } finally {
                releasePageOpener = originalOpener;
                releaseUpdateCheckedThisSession = originalCheckedThisSession;
            }
        }
    }
}
