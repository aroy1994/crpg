using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// A tutorial hint (B-8): a short plain-words tip shown once, the first time its trigger happens. The Journal lists
    /// the ones already shown so they can be reread.
    /// </summary>
    public sealed class HintData : ContentItem
    {
        public const string CombatStarted = "combat-started";
        public const string LowHp = "low-hp";
        /// <summary>Still reported after a rest, but no hint uses it since V-4 (the resting hint comes after the first fight won).</summary>
        public const string Rested = "rested";
        public const string LockedDoor = "locked-door";
        public const string TrapFound = "trap-found";
        public const string DialogueCheck = "dialogue-check";
        public const string QuestStarted = "quest-started";
        public const string LevelUp = "level-up";
        public const string MarkShows = "mark-shows";

        // V-4: the first hour's moments.
        public const string Exploring = "exploring";
        public const string PlayerTurn = "player-turn";
        public const string FightWon = "fight-won";
        public const string CompanionJoined = "companion-joined";
        public const string MarkWhisper = "mark-whisper";

        // Z-1: the first time in the dark, and the mine gate with no companion.
        public const string Darkness = "darkness";
        public const string MineAlone = "mine-alone";

        // PT-3 (playtest #8): the first way out and the first door the party comes near (or points at).
        public const string NearExit = "near-exit";
        public const string NearDoor = "near-door";

        public static readonly IReadOnlyCollection<string> Triggers = new[]
        {
            CombatStarted, LowHp, LockedDoor, TrapFound, DialogueCheck, QuestStarted, LevelUp, MarkShows,
            Exploring, PlayerTurn, FightWon, CompanionJoined, MarkWhisper, Darkness, MineAlone, NearExit, NearDoor,
        };

        /// <summary>What sets it off (one of <see cref="Triggers"/>).</summary>
        [JsonProperty(Required = Required.Always)]
        public string Trigger { get; set; }

        /// <summary>The tip itself, in plain words.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Text { get; set; }

        /// <summary>Order in the Journal's Hints list.</summary>
        public int Order { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (!Triggers.Contains(Trigger))
            {
                yield return $"trigger \"{Trigger}\" must be one of {string.Join(", ", Triggers)}";
            }

            if (Checks.IsBlank(Text))
            {
                yield return "text is required";
            }
        }
    }
}
