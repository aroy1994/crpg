using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Holdings
{
    /// <summary>
    /// The holdings content in a registry, typed and checked. Asking for an ID that isn't loaded, or one with the wrong
    /// prefix for what's asked, throws: the holding never guesses. Engine code never assumes the release-2 pack is
    /// there: <see cref="IsAvailable"/> says whether holdings can run with the loaded packs at all.
    /// </summary>
    public sealed class HoldingsCatalog
    {
        public const string SettingsId = "settings.holdings";

        public HoldingsCatalog(ContentRegistry registry)
        {
            Registry = registry ?? throw new ArgumentNullException(nameof(registry));
            if (!registry.TryGet<SettingsData>(SettingsId, out var settings) || settings.Holdings == null)
            {
                throw new InvalidOperationException($"{SettingsId} isn't loaded: holdings need the pack that provides it.");
            }

            Settings = settings.Holdings;
        }

        public ContentRegistry Registry { get; }

        public HoldingsSettingsData Settings { get; }

        /// <summary>True when the loaded packs provide settings.holdings (release 1 alone doesn't).</summary>
        public static bool IsAvailable(ContentRegistry registry) => registry != null && registry.TryGet<SettingsData>(SettingsId, out var s) && s.Holdings != null;

        public HoldingData Holding(string id) => Get<HoldingData>(id, "holding");

        public TenureData Tenure(string id) => Get<TenureData>(id, "tenure");

        public SeatData Seat(string id) => Get<SeatData>(id, "seat");

        public StructureData Structure(string id) => Get<StructureData>(id, "structure");

        public SiteData Site(string id) => Get<SiteData>(id, "site");

        public MatterData Matter(string id) => Get<MatterData>(id, "matter");

        public ProjectData Project(string id) => Get<ProjectData>(id, "project");

        public ErrandData Errand(string id) => Get<ErrandData>(id, "errand");

        public IEnumerable<SeatData> Seats => Registry.OfType<SeatData>();

        public IEnumerable<MatterData> Matters => Registry.OfType<MatterData>();

        /// <summary>A named step on the level-based DC.</summary>
        public int DcStep(string name)
        {
            if (name == null || !Settings.DcSteps.TryGetValue(name, out var step))
            {
                throw new ArgumentException($"\"{name}\" isn't a DC step in {SettingsId}.", nameof(name));
            }

            return step;
        }

        /// <summary>A companion or individual: the only people who sit on a council or run errands.</summary>
        public void CheckPerson(string id)
        {
            if (!Registry.TryGet<CompanionData>(id, out _) && !Registry.TryGet<IndividualData>(id, out _))
            {
                throw new ArgumentException($"\"{id}\" isn't a companion or individual.", nameof(id));
            }
        }

        public SeatCandidateData CandidateData(string personId)
        {
            if (Registry.TryGet<CompanionData>(personId, out var companion))
            {
                return companion.SeatCandidate;
            }

            return Registry.TryGet<IndividualData>(personId, out var individual) ? individual.SeatCandidate : null;
        }

        /// <summary>Checks across items that the per-file validator can't see. Empty when all is well.</summary>
        public IReadOnlyList<string> Validate()
        {
            var problems = new List<string>();
            foreach (var tenure in Registry.OfType<TenureData>())
            {
                if (!Registry.TryGet<IndividualData>(tenure.Patron, out _) && !Registry.TryGet<FactionData>(tenure.Patron, out _))
                {
                    problems.Add($"{tenure.Id}: patron {tenure.Patron} must be an individual or a faction");
                }

                var holding = Holding(tenure.Holding);
                foreach (var s in tenure.StartingStructures.Where(s => s.Plot >= holding.PlotsAt(HoldingTier.Manor)))
                {
                    problems.Add($"{tenure.Id}: starting structure on plot {s.Plot}, past the manor's {holding.PlotsAt(HoldingTier.Manor)} plots");
                }
            }

            foreach (var matter in Matters.Where(m => m.Check != null && !Settings.DcSteps.ContainsKey(m.Check.DcStep)))
            {
                problems.Add($"{matter.Id}: DC step \"{matter.Check.DcStep}\" isn't in {SettingsId}");
            }

            foreach (var errand in Registry.OfType<ErrandData>().Where(e => !Settings.DcSteps.ContainsKey(e.DcStep)))
            {
                problems.Add($"{errand.Id}: DC step \"{errand.DcStep}\" isn't in {SettingsId}");
            }

            var baronySeats = Seats.Count();
            if (baronySeats != Settings.BaronySeats)
            {
                problems.Add($"{SettingsId} says the barony has {Settings.BaronySeats} seats, but {baronySeats} are loaded");
            }

            return problems;
        }

        private T Get<T>(string id, string prefix)
            where T : ContentItem
        {
            if (id == null || !id.StartsWith(prefix + ".", StringComparison.Ordinal))
            {
                throw new ArgumentException($"\"{id}\" isn't a {prefix} ID (it must start with \"{prefix}.\").", nameof(id));
            }

            if (!Registry.TryGet<T>(id, out var item))
            {
                throw new ArgumentException($"No {prefix} \"{id}\" is loaded.", nameof(id));
            }

            return item;
        }
    }
}
