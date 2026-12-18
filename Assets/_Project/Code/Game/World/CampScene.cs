using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Rules.Dice;
using Crpg.Game.Story;

namespace Crpg.Game.World
{
    /// <summary>
    /// FF-12: the camp scene before a rest. The scene's choices are kept here until the party sleeps: whether it cooks
    /// (the meal is eaten on waking, so the well-fed effect the rest would clear lasts the next day), who keeps the
    /// first watch, whether wounds are tended first. Plain C#; the Yarn commands and the camp director drive it.
    /// </summary>
    public sealed class CampNight
    {
        public string Kind { get; set; } = "outdoors";

        public bool Cook { get; set; }

        /// <summary>The companion on first watch, or null for the player's own character.</summary>
        public string Watch { get; set; }

        public bool Tended { get; set; }

        /// <summary>The camp conversation picked for tonight (a banter's Yarn node), or null.</summary>
        public string Talk { get; set; }

        /// <summary>The scene ended with the party going to sleep (not walking away).</summary>
        public bool Sleep { get; set; }
    }

    public static class CampScene
    {
        public static CampSettingsData Settings(ContentRegistry registry) =>
            registry?.OfType<SettingsData>().Select(s => s.Camp).FirstOrDefault(s => s != null) ?? new CampSettingsData();

        /// <summary>Tonight's camp (null outside a camp scene).</summary>
        public static CampNight Current { get; private set; }

        public static CampNight Begin(PartyState party, string areaId)
        {
            Current = new CampNight { Kind = Settings(party.Registry).PlaceFor(areaId).Kind };
            var talk = Banter.Pick(party, BanterData.CampTrigger);
            Current.Talk = talk?.YarnNode;
            return Current;
        }

        public static void End() => Current = null;

        /// <summary>The first watch: trusting a companion with it pleases them a little.</summary>
        public static string SetWatch(PartyState party, string companionId)
        {
            if (Current == null)
            {
                return null;
            }

            Current.Watch = string.IsNullOrEmpty(companionId) || companionId == "you" ? null : companionId;
            if (Current.Watch != null)
            {
                party.Standing.Change(Current.Watch, Settings(party.Registry).WatchApproval, "trusted with the first watch");
                return $"{party.FindCompanion(Current.Watch)?.Name ?? "A companion"} takes the first watch.";
            }

            return "You take the first watch yourself.";
        }

        /// <summary>Tends wounds before sleeping: the party's best healer treats the injured (the usual Treat Wounds).</summary>
        public static IReadOnlyList<string> Tend(PartyState party, IDiceRoller roller)
        {
            if (Current != null)
            {
                Current.Tended = true;
            }

            var healer = PartyCare.BestHealer(party);
            if (healer == null || !party.Members.Any(PartyCare.IsInjured))
            {
                return new[] { "No one needs tending." };
            }

            return PartyCare.TreatWounds(party, healer, roller);
        }

        /// <summary>The camp conversation for tonight is played (it's marked heard, as banter is).</summary>
        public static void TalkPlayed(PartyState party)
        {
            var talk = party.Registry.OfType<BanterData>().FirstOrDefault(b => b.Trigger == BanterData.CampTrigger && b.YarnNode == Current?.Talk);
            if (talk != null)
            {
                Banter.Played(talk, party);
            }
        }

        /// <summary>After the night's sleep: breakfast from the pot if the party chose to cook. Returns how many ate.</summary>
        public static int Woke(PartyState party)
        {
            var night = Current;
            End();
            return night != null && night.Cook ? Comfort.Cook(party) : 0;
        }
    }
}
