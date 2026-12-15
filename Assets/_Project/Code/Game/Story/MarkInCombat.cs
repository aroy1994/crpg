using System;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;

namespace Crpg.Game.Story
{
    /// <summary>
    /// 4c-2: where the story lets the Mark offer Cold Surge in a fight (from the Breach on, and the Hollow Banners'
    /// hideout in M5), and what accepting costs: a favor's worth of Mark, and a strike for a cleric whose saint forbids
    /// the Mark's bargains.
    /// </summary>
    public static class MarkInCombat
    {
        public const string HideoutEncounter = "encounter.mine-banner-hideout";

        /// <summary>M5 ends with the crack to the Breach; every fight after it is "from the Breach on".</summary>
        public const string BreachOpenFlag = "flag.m5-done";

        /// <summary>What the Mark says when the cold surges into the undead and does nothing.</summary>
        public const string HarmlessLine = "The Mark: They were cold before you were born. You can't take from them what they've already given.";

        public static bool ColdSurgeOffered(PartyState party, string encounterId)
        {
            return party?.MainCharacter != null
                && party.Standing.Get(StandingIds.Mark) > 0
                && (party.Flags.GetBool(BreachOpenFlag) || encounterId == HideoutEncounter);
        }

        /// <summary>
        /// Gives the fight its Cold Surge when the story offers one. <paramref name="ask"/> is the player's prompt;
        /// <paramref name="report"/> gets the Mark's comment and any anathema warning. Returns null when not offered.
        /// </summary>
        public static ColdSurge Attach(Encounter encounter, PartyState party, string encounterId, Func<Combatant, Combatant, bool> ask, Action<string> report)
        {
            encounter.ColdSurge = null;
            if (!ColdSurgeOffered(party, encounterId))
            {
                return null;
            }

            var hero = encounter.Combatants.FirstOrDefault(c => c.HeroPoints != null && c.HeroPoints == party.MainCharacter.HeroPoints);
            if (hero == null)
            {
                return null;
            }

            var api = new DialogueApi(party) { Report = report ?? (_ => { }) };
            var surge = new ColdSurge(hero, (who, target) =>
            {
                // The shared budget with Second Chance (DialogueApi.MarkBoonLimit).
                if (!api.MarkBoonLeft)
                {
                    return false;
                }

                api.MarkBoonOffered();
                var taken = ask(who, target);
                MarkOffers.Record(party.Flags, taken);
                return taken;
            });
            surge.Surged += (_, target, harmless) =>
            {
                party.Standing.ChangeMark("favor", "Cold Surge");
                api.AnathemaStrike();
                if (harmless)
                {
                    report?.Invoke(HarmlessLine);
                }
            };
            encounter.ColdSurge = surge;
            return surge;
        }
    }
}
