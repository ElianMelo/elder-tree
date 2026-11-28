using UnityEngine;
using UnityEngine.UIElements;

namespace ElderTree.Net
{
    /// <summary>
    /// The two name fields on the CO-OP and PVP pages: YOUR NAME (everyone, anywhere: the browser, a party, a lobby) and
    /// LOBBY NAME (in the browser, the name your next lobby gets; inside one, only the host can rename it). Select a row
    /// to type; Enter (or leaving the field) keeps it, Esc puts the old name back. Empty means the default name.
    /// </summary>
    public partial class CoopMenu
    {
        TextField nameField, lobbyField;

        void BuildNameFields()
        {
            nameField = NameField(CoopSession.MaxNameLength, v => S.SetPlayerName(v), () => S.PlayerName);
            lobbyField = NameField(CoopSession.MaxLobbyNameLength, v => S.SetLobbyName(v), LobbyShown);
            lobbyField.AddToClassList("co-field--wide");
        }

        /// <summary>What the lobby field shows: the running lobby's name inside one, otherwise the name your next lobby gets.</summary>
        string LobbyShown()
        {
            var s = CoopSession.Instance;
            if (s != null && Coop.Active) return s.SessionName;
            return CoopSession.CustomLobbyName.Length > 0 ? CoopSession.CustomLobbyName : S.DefaultLobbyName(pvp);
        }

        TextField NameField(int max, System.Action<string> commit, System.Func<string> current)
        {
            var f = new TextField { maxLength = max, isDelayed = false };
            f.AddToClassList("co-field");
            f.AddToClassList("co-field--name");
            bool cancelled = false;
            f.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) f.Blur();
                else if (e.keyCode == KeyCode.Escape) { cancelled = true; f.SetValueWithoutNotify(current()); f.Blur(); }
            }, TrickleDown.TrickleDown);
            f.RegisterCallback<FocusOutEvent>(_ =>
            {
                if (!cancelled && f.value != current()) commit(f.value);
                cancelled = false;
                dirty = true;
            });
            return f;
        }

        bool Focused(TextField f) => f != null && f.focusController != null && f.focusController.focusedElement == f;

        /// <summary>A text field has the keyboard: nothing may rebuild the list under it, and the arrows belong to it.</summary>
        bool Typing => Focused(codeField) || Focused(nameField) || Focused(lobbyField);

        void BlurFields()
        {
            codeField.Blur();
            nameField?.Blur();
            lobbyField?.Blur();
        }

        /// <summary>YOUR NAME, and (<paramref name="lobby"/>) LOBBY NAME.</summary>
        void AddNameRows(bool lobby)
        {
            if (!Focused(nameField)) nameField.SetValueWithoutNotify(S.PlayerName);
            var you = AddRow("YOUR NAME", "What the others see you as.", () => FocusField(nameField), "co-row--name");
            you.el.Add(nameField);
            if (!lobby) return;
            if (!Focused(lobbyField)) lobbyField.SetValueWithoutNotify(LobbyShown());
            string help = Coop.Active ? "Rename this lobby."
                                      : "How your lobby is listed.";
            var row = AddRow("LOBBY NAME", help, () => FocusField(lobbyField), "co-row--name");
            row.el.Add(lobbyField);
        }

        static void FocusField(TextField f)
        {
            f.Focus();
            f.SelectAll();
        }
    }
}
