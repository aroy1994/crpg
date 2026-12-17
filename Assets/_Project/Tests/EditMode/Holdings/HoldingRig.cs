using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Holdings;

namespace Crpg.Tests.EditMode.Holdings
{
    /// <summary>A standing service double: records every write so tests can prove the holding uses it.</summary>
    internal sealed class FakeStanding : IHoldingStanding
    {
        public Dictionary<string, int> Values { get; } = new Dictionary<string, int>();

        public Dictionary<string, string> Words { get; } = new Dictionary<string, string>();

        public List<(string id, int amount, string reason)> Changes { get; } = new List<(string, int, string)>();

        public int Get(string id) => Values.TryGetValue(id, out var v) ? v : 0;

        public void Change(string id, int amount, string reason)
        {
            Changes.Add((id, amount, reason));
            Values[id] = Get(id) + amount;
        }

        public string ApprovalWord(string id) => Words.TryGetValue(id, out var w) ? w : "Neutral";
    }

    /// <summary>A flag service double: every flag reads 0 until written.</summary>
    internal sealed class FakeFlags : IHoldingFlags
    {
        public Dictionary<string, int> Values { get; } = new Dictionary<string, int>();

        public List<(string id, int value)> Writes { get; } = new List<(string, int)>();

        public bool GetBool(string id) => GetInt(id) != 0;

        public int GetInt(string id) => Values.TryGetValue(id, out var v) ? v : 0;

        public bool IsSet(string id) => GetInt(id) != 0;

        public void Set(string id, bool value) => Set(id, value ? 1 : 0);

        public void Set(string id, int value)
        {
            Writes.Add((id, value));
            Values[id] = value;
        }
    }

    /// <summary>Skill modifiers chosen by the test.</summary>
    internal sealed class FakeSkills : IHoldingSkills
    {
        public Dictionary<string, int> People { get; } = new Dictionary<string, int>();

        public int Player { get; set; }

        public int? SkillModifier(string personId, string skillId) => People.TryGetValue(personId, out var v) ? v : (int?)null;

        public int PlayerSkillModifier(string skillId) => Player;
    }

    /// <summary>A holding on sample content with test doubles for standing, flags and skills.</summary>
    internal sealed class HoldingRig
    {
        public const int Gap = 7;

        public HoldingRig(string tenure, int day = 0, HoldingState state = null)
        {
            Catalog = HoldingsContent.Catalog;
            State = state ?? HoldingService.Begin(Catalog, tenure, day);
            Day = day;
            Service = new HoldingService(Catalog, State, Standing, Flags, Skills, () => PartyLevel);
        }

        public HoldingsCatalog Catalog { get; }

        public HoldingState State { get; }

        public HoldingService Service { get; private set; }

        public FakeStanding Standing { get; } = new FakeStanding();

        public FakeFlags Flags { get; } = new FakeFlags();

        public FakeSkills Skills { get; } = new FakeSkills();

        public int PartyLevel { get; set; } = 1;

        public int Day { get; set; }

        /// <summary>A new service over the same state, as after a load.</summary>
        public void Reload(HoldingState state)
        {
            Service = new HoldingService(Catalog, state, Standing, Flags, Skills, () => PartyLevel);
        }

        public Reckoning Open(int seed = 1234) => Service.OpenReckoning(Day, () => seed);

        /// <summary>A week later, one Reckoning: the choices run, then anything heard and still open is ruled safely (or left).</summary>
        public ReckoningSummary Next(Action<Reckoning> choices = null, int seed = 1234, bool advance = true)
        {
            if (advance && State.LastReckoningDay != null)
            {
                Day += Gap;
            }

            var reckoning = Open(seed);
            choices?.Invoke(reckoning);
            DecideTheRest(reckoning, "safe");
            return reckoning.Close();
        }

        /// <summary>Rules every undecided matter with the first ruling carrying the tag (else the first ruling).</summary>
        public void DecideTheRest(Reckoning reckoning, string tag)
        {
            foreach (var id in reckoning.Undecided.ToList())
            {
                var matter = Catalog.Matter(id);
                var ruling = matter.Rulings.FirstOrDefault(r => r.Tags.Contains(tag)) ?? matter.Rulings[0];
                reckoning.Rule(id, ruling.Id);
            }
        }
    }
}
