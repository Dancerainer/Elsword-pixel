using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        const string ReleaseUpdateRepository = "Dancerainer/Elsword-pixel";
        const string ReleaseUpdateApplicationIdentifier = "com.elswordpixel.rubenelder";
        const string ReleaseUpdateEndpoint = "https://api.github.com/repos/" + ReleaseUpdateRepository + "/releases/latest";
        readonly GitHubReleaseUpdatePolicy releaseUpdatePolicy = new GitHubReleaseUpdatePolicy(ReleaseUpdateRepository);
        static bool releaseUpdateCheckedThisSession;
        ReleaseUpdateOffer pendingReleaseUpdate;
        string releaseUpdateInstalledVersion;
        bool releaseUpdateStartupWindowClosed, releaseUpdatePromptHandled;
        Coroutine releaseUpdateRoutine;
        UnityWebRequest releaseUpdateRequest;
        Image releaseUpdateShade;
        Action<string> releasePageOpener = Application.OpenURL;

        bool ReleaseUpdatePromptOpen { get { return releaseUpdateShade && releaseUpdateShade.gameObject.activeSelf; } }
        bool ReleaseUpdateLobby {
            get { return game != null && openMenu == "dungeons" && !adventureStarted && game.paused &&
                !runAutomatedPlaythrough && !calibrationRun && !rubenReview && !feedbackReview; }
        }
        bool CanShowReleaseUpdate {
            get { return ReleaseUpdateLobby && !settingsOpen && !professionMenuOpen &&
                !mobileStartupPending && mobileLoadingWindowCount == 0 && !mobileProductEntryRunning &&
                !belowPlayerLoadingV21 && !forestPreviewLoading && !FactoryProductSessionLoadingR1179 &&
                !Mine2ProductSessionLoadingR1233 && !PlainProductSessionLoadingR1320 &&
                !CargoProductSessionLoadingR1288 && !BattleProductSessionLoadingR1325; }
        }

        static bool ReleaseUpdateBuild(RuntimePlatform platform, string applicationIdentifier) {
            return platform == RuntimePlatform.Android &&
                string.Equals(applicationIdentifier, ReleaseUpdateApplicationIdentifier, StringComparison.Ordinal);
        }

        void TickReleaseUpdates() {
            // Internal previews have a different package/version line from the public APK.
            if (!ReleaseUpdateBuild(Application.platform, Application.identifier)) return;
            if (!AdvanceStartupReleaseUpdateWindow()) return;
            if (TryClaimStartupReleaseCheck()) {
                releaseUpdateRoutine = StartCoroutine(CheckLatestAndroidRelease());
            }
            UpdateReleaseUpdatePrompt();
        }

        bool TryClaimStartupReleaseCheck() {
            if (releaseUpdateCheckedThisSession || !AdvanceStartupReleaseUpdateWindow() || !ReleaseUpdateLobby) return false;
            releaseUpdateCheckedThisSession = true;
            return true;
        }

        bool AdvanceStartupReleaseUpdateWindow() {
            if (releaseUpdateStartupWindowClosed) return false;
            if (game != null && adventureStarted) {
                CloseStartupReleaseUpdateWindow();
                return false;
            }
            return true;
        }

        void CloseStartupReleaseUpdateWindow() {
            releaseUpdateCheckedThisSession = true;
            releaseUpdateStartupWindowClosed = true;
            pendingReleaseUpdate = null;
            CancelReleaseUpdateCheck();
        }

        IEnumerator CheckLatestAndroidRelease() {
            // Return control before creating the request so opening the lobby never waits on HTTP.
            yield return null;
            UnityWebRequest request = null;
            try {
                UnityWebRequestAsyncOperation operation = null;
                try {
                    request = UnityWebRequest.Get(ReleaseUpdateEndpoint);
                    releaseUpdateRequest = request;
                    request.timeout = 8;
                    request.redirectLimit = 2;
                    request.SetRequestHeader("Accept", "application/vnd.github+json");
                    request.SetRequestHeader("User-Agent", "Elsword-Pixel-Android");
                    request.SetRequestHeader("X-GitHub-Api-Version", "2022-11-28");
                    operation = request.SendWebRequest();
                } catch (Exception) {
                    // An unavailable network must not prevent entering a dungeon.
                }
                if (operation == null) yield break;
                yield return operation;
                if (request.result != UnityWebRequest.Result.Success || request.responseCode != 200) yield break;
                var bytes = request.downloadHandler.data;
                if (bytes == null || bytes.Length == 0 || bytes.Length > 1024 * 1024) yield break;
                try {
                    var release = JsonUtility.FromJson<GitHubReleaseData>(request.downloadHandler.text);
                    QueueReleaseUpdate(Application.version, release);
                } catch (Exception) {
                    // Invalid release metadata is ignored, just like a failed check.
                }
            } finally {
                if (ReferenceEquals(releaseUpdateRequest, request)) {
                    releaseUpdateRequest = null;
                    request?.Dispose();
                }
                releaseUpdateRoutine = null;
            }
        }

        bool QueueReleaseUpdate(string installedVersion, GitHubReleaseData release) {
            if (releaseUpdateStartupWindowClosed || releaseUpdatePromptHandled) return false;
            ReleaseUpdateOffer offer;
            if (!releaseUpdatePolicy.TryCreateOffer(installedVersion, release, out offer)) return false;
            pendingReleaseUpdate = offer;
            releaseUpdateInstalledVersion = installedVersion;
            return true;
        }

        void UpdateReleaseUpdatePrompt() {
            if (!AdvanceStartupReleaseUpdateWindow()) return;
            if (!CanShowReleaseUpdate) {
                if (ReleaseUpdatePromptOpen) { releaseUpdateShade.gameObject.SetActive(false); ClearInput(); }
                return;
            }
            if (pendingReleaseUpdate == null || ReleaseUpdatePromptOpen) return;
            if (!releaseUpdateShade) BuildReleaseUpdatePrompt();
            var message = releaseUpdateShade.transform.Find("Release Update Card/Release Update Message").GetComponent<Text>();
            message.text = "VERSION " + pendingReleaseUpdate.version + " IS AVAILABLE\n" +
                "INSTALLED: " + releaseUpdateInstalledVersion + "\n\n" +
                "Open GitHub to download the latest APK?";
            releaseUpdateShade.transform.SetAsLastSibling();
            releaseUpdateShade.gameObject.SetActive(true);
            ClearInput();
        }

        void BuildReleaseUpdatePrompt() {
            releaseUpdateShade = Panel("Release Update Shade", new Rect(0, 0, 960, 540), C(0x07111f, .88f), safeRoot);
            releaseUpdateShade.raycastTarget = true;
            AddMenuBackdrop(releaseUpdateShade.transform, C(0x07111f, .88f));
            var card = Panel("Release Update Card", new Rect(190, 132, 580, 276), C(0x263d54), releaseUpdateShade.transform);
            Panel("Release Update Header", new Rect(6, 218, 568, 52), C(0xc6dced), card.transform);
            HeaderInk(Label("Release Update Title", "UPDATE AVAILABLE", new Rect(24, 224, 532, 40), 23,
                Color.white, TextAnchor.MiddleLeft, card.transform));
            WrappedLabel("Release Update Message", "", new Rect(28, 90, 524, 112), 15,
                C(0xe7edf3), card.transform, TextAnchor.MiddleLeft);
            Button("Release Update Later", "LATER", new Rect(28, 24, 244, 48), "update-later", 16, card.transform);
            Button("Release Update Open", "OPEN GITHUB", new Rect(308, 24, 244, 48), "update-open", 16, card.transform);
            card.transform.Find("Release Update Open").GetComponent<Image>().color = C(0x39746e);
            releaseUpdateShade.gameObject.SetActive(false);
        }

        bool HandleReleaseUpdateAction(string action) {
            bool updateAction = action == "update-later" || action == "update-open";
            if (!ReleaseUpdatePromptOpen) return updateAction;
            if (!updateAction) return true;
            var offer = pendingReleaseUpdate;
            releaseUpdatePromptHandled = true;
            pendingReleaseUpdate = null;
            releaseUpdateShade.gameObject.SetActive(false);
            ClearInput();
            PlayMenuButtonSound();
            if (action == "update-open" && offer != null) {
                // The policy only supplies a canonical HTTPS release page for this repository.
                try { releasePageOpener(offer.releaseUrl); }
                catch (Exception error) { Debug.LogWarning("Could not open the GitHub release page: " + error.Message); }
            }
            return true;
        }

        bool HandleReleaseUpdateKeyboard() {
            if (!ReleaseUpdatePromptOpen) return false;
            if (HardwareDown(KeyCode.Escape)) Action("update-later");
            else NavigateModal(releaseUpdateShade.rectTransform, "update-later");
            return true;
        }

        void CancelReleaseUpdateCheck() {
            var routine = releaseUpdateRoutine;
            releaseUpdateRoutine = null;
            if (routine != null) StopCoroutine(routine);
            if (releaseUpdateRequest != null) {
                releaseUpdateRequest.Abort();
                releaseUpdateRequest.Dispose();
                releaseUpdateRequest = null;
            }
            if (ReleaseUpdatePromptOpen) releaseUpdateShade.gameObject.SetActive(false);
        }
    }
}
