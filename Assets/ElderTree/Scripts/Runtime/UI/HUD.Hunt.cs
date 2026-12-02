using UnityEngine;
using UnityEngine.UIElements;

namespace ElderTree.UI
{
    /// <summary>
    /// Hunt maps (World/HuntDirector): which numbered area you're in (a small label under the status bars), a title that
    /// rises when you walk into an area, and the hunt's notices ("the fairy fled toward ...").
    /// </summary>
    public partial class HUD
    {
        VisualElement huntBox, areaCard;
        float huntBoxAlpha = 1f;      // dimmed between areas; the cinematic fade multiplies it
        Label areaNum, areaName, areaCardNum, areaCardName, huntNote;
        float areaCardT = -1f, huntNoteT = -1f;

        void BuildHunt()
        {
            // in the status column, after the bars and the special charges, so it always sits below them
            huntBox = El("", statusBox);
            huntBox.style.marginTop = 8;
            huntBox.style.flexDirection = FlexDirection.Row;
            huntBox.style.alignItems = Align.Center;
            areaNum = Lbl("", "", huntBox);
            areaNum.style.fontSize = 13; areaNum.style.color = new Color(0.86f, 0.78f, 0.6f, 0.95f);
            areaNum.style.letterSpacing = 3; areaNum.style.marginRight = 8;
            areaNum.style.unityFontStyleAndWeight = FontStyle.Bold;
            areaName = Lbl("", "", huntBox);
            areaName.style.fontSize = 15; areaName.style.color = new Color(0.9f, 0.88f, 0.94f, 0.85f);
            areaName.style.letterSpacing = 1;
            ApplySerif(areaName);
            huntBox.style.display = DisplayStyle.None;

            areaCard = El("", root);
            areaCard.style.position = Position.Absolute;
            areaCard.style.left = 0; areaCard.style.right = 0; areaCard.style.top = Length.Percent(17);
            areaCard.style.alignItems = Align.Center;
            areaCardNum = Lbl("", "", areaCard);
            areaCardNum.style.fontSize = 16; areaCardNum.style.color = new Color(0.86f, 0.76f, 0.56f);
            areaCardNum.style.letterSpacing = 8; areaCardNum.style.unityFontStyleAndWeight = FontStyle.Bold;
            areaCardName = Lbl("", "", areaCard);
            areaCardName.style.fontSize = 38; areaCardName.style.color = new Color(0.94f, 0.92f, 0.98f);
            areaCardName.style.letterSpacing = 6;
            ApplySerif(areaCardName);
            var rule = El("", areaCard);
            rule.style.width = 320; rule.style.height = 1; rule.style.marginTop = 6;
            rule.style.backgroundColor = new Color(0.86f, 0.76f, 0.56f, 0.6f);
            areaCard.style.opacity = 0f;

            huntNote = Lbl("", "", root);
            huntNote.style.position = Position.Absolute;
            huntNote.style.left = 0; huntNote.style.right = 0; huntNote.style.bottom = Length.Percent(22);
            huntNote.style.unityTextAlign = TextAnchor.MiddleCenter;
            huntNote.style.fontSize = 20; huntNote.style.color = new Color(0.95f, 0.86f, 0.98f);
            huntNote.style.letterSpacing = 2;
            ApplySerif(huntNote);
            huntNote.style.opacity = 0f;
        }

        /// <summary>The current area (0 = in a tunnel: the label keeps the last area, dimmed).</summary>
        public void SetHuntArea(int id, string name, bool announce)
        {
            if (huntBox == null) return;
            huntBox.style.display = DisplayStyle.Flex;
            if (id <= 0) { huntBoxAlpha = 0.45f; return; }
            huntBoxAlpha = 1f;
            areaNum.text = $"AREA {id}";
            areaName.text = name;
            if (!announce) return;
            areaCardNum.text = $"— AREA {id} —";
            areaCardName.text = name.ToUpperInvariant();
            areaCardT = 0f;
        }

        /// <summary>A line about the quarry, low on the screen (it fades by itself).</summary>
        public void ShowHuntNote(string text)
        {
            if (huntNote == null) return;
            huntNote.text = text;
            huntNoteT = 0f;
        }

        void TickHuntArea(float dt)
        {
            if (areaCard == null) return;
            if (areaCardT >= 0f)
            {
                areaCardT += dt;
                const float inT = 0.6f, hold = 2.0f, outT = 1.1f;
                float a = areaCardT < inT ? Ease.OutCubic(areaCardT / inT)
                        : areaCardT < inT + hold ? 1f
                        : areaCardT < inT + hold + outT ? 1f - (areaCardT - inT - hold) / outT : 0f;
                if (areaCardT > inT + hold + outT) areaCardT = -1f;
                areaCard.style.opacity = a;
                areaCardName.style.letterSpacing = Mathf.Lerp(12f, 6f, Mathf.Clamp01(areaCardT / (inT + hold)));
            }
            if (huntNoteT >= 0f)
            {
                huntNoteT += dt;
                const float inT = 0.4f, hold = 3.4f, outT = 1.0f;
                float a = huntNoteT < inT ? huntNoteT / inT
                        : huntNoteT < inT + hold ? 1f
                        : huntNoteT < inT + hold + outT ? 1f - (huntNoteT - inT - hold) / outT : 0f;
                if (huntNoteT > inT + hold + outT) huntNoteT = -1f;
                huntNote.style.opacity = a;
            }
        }
    }
}
