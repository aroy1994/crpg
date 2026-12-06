using Crpg.Game.Party;
using Crpg.UI.Common;
using UnityEngine.UIElements;

namespace Crpg.UI.Story
{
    /// <summary>
    /// The camp (M5): the active party on one side, the companions waiting at camp on the other. Choose one of each
    /// to swap them, or just one to send to camp or bring in (when there's room).
    /// </summary>
    public sealed class CampView
    {
        private readonly VisualElement _body;
        private PartyMember _active;
        private PartyMember _waiting;
        private string _message;

        public CampView(VisualElement body)
        {
            _body = body;
        }

        public void Reset()
        {
            _active = null;
            _waiting = null;
            _message = null;
        }

        public void ChooseActive(PartyMember member) => _active = _active == member ? null : member;

        public void ChooseWaiting(PartyMember member) => _waiting = _waiting == member ? null : member;

        /// <summary>Swaps the chosen pair (or moves the one chosen). Returns the result line.</summary>
        public string Confirm(PartyState party)
        {
            _message = party.Swap(_active, _waiting, true);
            _active = null;
            _waiting = null;
            return _message;
        }

        public void Refresh(PartyState party)
        {
            _body.Clear();
            _body.Add(UiKit.Label("Choose a companion in the party and one waiting at camp to swap them.", "camp-hint"));
            var columns = UiKit.Box("journal-columns");
            var left = UiKit.Box("camp-column");
            var right = UiKit.Box("camp-column");
            columns.Add(left);
            columns.Add(right);
            _body.Add(columns);

            left.Add(UiKit.Section($"In the party ({party.Members.Count}/{PartyState.MaxMembers})"));
            foreach (var member in party.Members)
            {
                var m = member;
                var label = member.IsCompanion ? $"{member.Name}  (level {member.Level})" : $"{member.Name}  (you)";
                var button = UiKit.Button(label, () => { ChooseActive(m); Refresh(party); }, "camp-member");
                button.SetEnabled(member.IsCompanion);
                button.EnableInClassList("camp-member--selected", member == _active);
                left.Add(button);
            }

            right.Add(UiKit.Section("Waiting at camp"));
            if (party.Camp.Count == 0)
            {
                right.Add(UiKit.Label("No one is waiting at camp.", "journal-empty"));
            }

            foreach (var member in party.Camp)
            {
                var m = member;
                var button = UiKit.Button($"{member.Name}  (level {member.Level})", () => { ChooseWaiting(m); Refresh(party); }, "camp-member");
                button.EnableInClassList("camp-member--selected", member == _waiting);
                right.Add(button);
            }

            var why = _active == null && _waiting == null ? "Choose someone first." : party.WhyCantSwap(_active, _waiting, true);
            var verb = _active != null && _waiting != null ? "Swap" : _active != null ? "Send to camp" : "Bring into the party";
            var confirm = UiKit.Button(verb, () => { Confirm(party); Refresh(party); });
            confirm.SetEnabled(why == null);
            _body.Add(confirm);
            if (!string.IsNullOrEmpty(_message))
            {
                _body.Add(UiKit.Label(_message, "camp-hint"));
            }
        }
    }
}
