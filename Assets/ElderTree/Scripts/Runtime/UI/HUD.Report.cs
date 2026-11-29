using System.Collections;
using ElderTree.Audio;
using ElderTree.Dev;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ElderTree.UI
{
    public partial class HUD
    {
        // ================================================================== F3 overlay → F4: pause and report a problem
        // F4 freezes the game (debug clock), grabs the screen as it is (hitboxes included), then opens this panel:
        // the shot, a box to type what went wrong, Save / Close. Enter saves (Shift+Enter is a new line), Esc closes
        // the panel but stays paused so you can keep looking, F4 resumes and drops an unsaved report.
        // Saving writes BugReport (screenshot + snapshot text, see Dev/BugReport.cs) and stays paused.
        // Online there is no debug pause: F4 only takes the shot and opens the panel.
        VisualElement rpRoot, rpThumb;
        TextField rpField;
        Label rpWhere;
        Texture2D rpShot;
        bool rpCapturing;
        string rpSavedMsg;
        float rpSavedUntil;

        public bool ReportOpen => rpRoot != null && rpRoot.style.display == DisplayStyle.Flex;

        void BuildReport()
        {
            rpRoot = El("rp", root);
            rpRoot.pickingMode = PickingMode.Position;
            rpRoot.style.display = DisplayStyle.None;

            var head = El("rp__head", rpRoot);
            ApplySerif(Lbl("REPORT A PROBLEM", "rp__title", head));
            Lbl("F4", "rp__tag", head);

            var body = El("rp__body", rpRoot);
            rpThumb = El("rp__thumb", body);
            var col = El("rp__col", body);
            Lbl("What went wrong? The screenshot and the game state are saved with it.", "rp__label", col);
            rpField = new TextField { multiline = true, maxLength = 2000 };
            rpField.AddToClassList("rp__field");
            col.Add(rpField);
            var text = rpField.Q<TextElement>();
            if (text != null) text.style.whiteSpace = WhiteSpace.Normal;
            // Enter saves; Shift+Enter is a new line. Stopped before the field so it never inserts the newline.
            rpField.RegisterCallback<KeyDownEvent>(e =>
            {
                bool enter = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n' || e.character == '\r';
                if (!enter || e.shiftKey) return;
                e.StopImmediatePropagation();
                if (e.keyCode != KeyCode.None) SaveReport();
            }, TrickleDown.TrickleDown);

            var foot = El("rp__foot", rpRoot);
            rpWhere = Lbl("", "rp__hint", foot);
            var buttons = El("rp__buttons", foot);
            var close = new Button(() => CloseReport(false)) { text = "CLOSE  Esc" };
            close.AddToClassList("rp__btn");
            buttons.Add(close);
            var save = new Button(SaveReport) { text = "SAVE REPORT  Enter" };
            save.AddToClassList("rp__btn");
            save.AddToClassList("rp__btn--primary");
            buttons.Add(save);
        }

        /// <summary>F4 with the overlay on.</summary>
        void ReportKey()
        {
            if (ReportOpen) { CloseReport(true); return; }                     // resume, drop the unsaved report
            if (TimeDirector.DebugFrozen) { TimeDirector.DebugTogglePause(); return; }
            if (rpCapturing) return;
            if (TimeDirector.DebugClockAllowed) TimeDirector.DebugTogglePause();
            StartCoroutine(CaptureAndOpenReport());
        }

        IEnumerator CaptureAndOpenReport()
        {
            rpCapturing = true;
            yield return new WaitForEndOfFrame();       // the frame on screen, overlay and all, before the panel shows
            if (rpShot != null) Destroy(rpShot);
            rpShot = ScreenCapture.CaptureScreenshotAsTexture();
            rpCapturing = false;
            if (!HitDebug.On) { Destroy(rpShot); rpShot = null; yield break; }
            OpenReport();
        }

        void OpenReport()
        {
            if (DebugMenuOpen) SetDebugMenu(false);
            if (PauseOpen) SetPause(false);
            if (LevelSelectOpen) SetLevelSelect(false, false);
            rpThumb.style.backgroundImage = rpShot != null ? new StyleBackground(rpShot) : new StyleBackground(StyleKeyword.None);
            rpField.SetValueWithoutNotify("");
            rpWhere.text = $"Saved to {BugReport.Folder}\nShift+Enter  new line      F4  resume without saving";
            rpRoot.style.display = DisplayStyle.Flex;
            rpRoot.BringToFront();
            AudioManager.Play2D(Sfx.UISelect, 0.6f);
            PauseChanged?.Invoke(true);               // cursor free, gameplay input off
            rpField.schedule.Execute(() => { if (ReportOpen) rpField.Focus(); });
        }

        void CloseReport(bool resume)
        {
            if (!ReportOpen) return;
            rpField.Blur();
            rpRoot.style.display = DisplayStyle.None;
            rpThumb.style.backgroundImage = new StyleBackground(StyleKeyword.None);
            if (rpShot != null) { Destroy(rpShot); rpShot = null; }
            PauseChanged?.Invoke(false);
            if (resume && TimeDirector.DebugFrozen) TimeDirector.DebugTogglePause();
            AudioManager.Play2D(Sfx.UIBack, 0.6f);
        }

        void SaveReport()
        {
            if (!ReportOpen) return;
            string path;
            try { path = BugReport.Save(rpField.value, rpShot); }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                rpWhere.text = $"Could not save: {ex.Message}";
                return;
            }
            rpSavedMsg = $"Report saved: {System.IO.Path.GetFileName(path)}";
            rpSavedUntil = Time.unscaledTime + 8f;
            CloseReport(false);                         // stays paused: keep looking, F4 resumes
        }

        /// <summary>Keys while the panel is up (runs from TickOverlay).</summary>
        void TickReport(Keyboard kb)
        {
            if (!ReportOpen) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                input?.ConsumePause();                  // or the pause menu would open on the same press
                CloseReport(false);
            }
        }

        string ReportNote => Time.unscaledTime < rpSavedUntil ? rpSavedMsg : null;
    }
}
