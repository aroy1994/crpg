using System;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.Characters.Looks
{
    /// <summary>
    /// HH-13: Hesketh's mirror. For a small fee the main character's look can be changed after creation, with the
    /// same generator as creation and inside the same ancestry. A dialogue command opens it; a panel (the viewer)
    /// shows the generator and closes it with the new look or without one. The fee is only paid for a change.
    /// The Mark is not part of the look, so nothing here can remove it.
    /// </summary>
    public static class MirrorVisit
    {
        public static event Action<MirrorRequest> Opened;

        /// <summary>The visit on screen, or null.</summary>
        public static MirrorRequest Showing { get; private set; }

        public static bool HasViewer => Opened != null;

        /// <summary>Opens the mirror for the main character; null (nothing opens) without one or without a look to change.</summary>
        public static MirrorRequest Open(PartyState party, LookBook book, int feeCopper)
        {
            var member = party?.MainCharacter;
            var look = member == null ? null : LookResolver.For(book, member.Build);
            if (look == null)
            {
                return null;
            }

            Showing = new MirrorRequest(party, member, look, Math.Max(0, feeCopper));
            Opened?.Invoke(Showing);
            return Showing;
        }

        /// <summary>
        /// Closes the visit. With a new look that differs from the old one, the fee is paid and the hero rebuilt with
        /// it; false when the party couldn't pay (nothing changes, and the visit stays open). Closing without a look is
        /// always free.
        /// </summary>
        public static bool Close(AppearanceLookData newLook)
        {
            var request = Showing;
            Showing = null;
            if (request == null || newLook == null || newLook.Key() == request.Look.Key())
            {
                return true;
            }

            if (!request.Party.Purse.TrySpend(request.FeeCopper))
            {
                Showing = request;
                return false;
            }

            var build = request.Member.Build.Clone();
            build.Appearance = build.Appearance ?? new BuildAppearanceData();
            build.Appearance.Look = newLook.Clone();
            request.Member.Replace(build);
            return true;
        }
    }

    /// <summary>One visit to the mirror: who, the look they came in with and the fee.</summary>
    public sealed class MirrorRequest
    {
        public MirrorRequest(PartyState party, PartyMember member, AppearanceLookData look, int feeCopper)
        {
            Party = party;
            Member = member;
            Look = look;
            FeeCopper = feeCopper;
        }

        public PartyState Party { get; }

        public PartyMember Member { get; }

        /// <summary>The look as it was (a full copy; the panel edits its own copy).</summary>
        public AppearanceLookData Look { get; }

        public int FeeCopper { get; }

        public bool CanAfford => Party.Purse.CanAfford(FeeCopper);
    }
}
