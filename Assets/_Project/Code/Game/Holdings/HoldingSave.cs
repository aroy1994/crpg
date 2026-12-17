using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Newtonsoft.Json.Linq;

namespace Crpg.Game.Holdings
{
    /// <summary>
    /// The save's <c>holdings</c> section (HA-3). It is only written when there is a holding, so release-1 saves are
    /// unchanged and no version bump is needed. A holding whose content isn't loaded (pack.release2 removed) is kept
    /// as raw JSON and written back untouched, like characters and items from a missing pack.
    /// </summary>
    public static class HoldingSave
    {
        public static JObject Export(PartyState party)
        {
            if (party.Holding != null)
            {
                return SaveFormat.ToJson(party.Holding);
            }

            return party.KeptHolding == null ? null : (JObject)party.KeptHolding.DeepClone();
        }

        public static void Import(PartyState party, JObject raw, ISet<string> missing)
        {
            party.Holding = null;
            party.KeptHolding = null;
            if (raw == null)
            {
                return;
            }

            HoldingState state;
            try
            {
                state = SaveFormat.From<HoldingState>(raw);
            }
            catch (Newtonsoft.Json.JsonException)
            {
                party.KeptHolding = (JObject)raw.DeepClone();
                missing.Add("holdings (unreadable)");
                return;
            }

            var unknown = IdsOf(state).Where(id => !party.Registry.TryGet<ContentItem>(id, out _)).ToList();
            if (!party.Registry.TryGet<SettingsData>(HoldingsCatalog.SettingsId, out _))
            {
                unknown.Add(HoldingsCatalog.SettingsId);
            }

            if (unknown.Count > 0)
            {
                party.KeptHolding = (JObject)raw.DeepClone();
                missing.UnionWith(unknown);
                return;
            }

            party.Holding = state;
        }

        /// <summary>Every content ID the holding refers to.</summary>
        public static IEnumerable<string> IdsOf(HoldingState state)
        {
            var ids = new List<string> { state.Holding, state.Tenure, state.ClerkSeat };
            ids.AddRange(state.Plots.Select(p => p.Structure));
            ids.AddRange(state.Seats.SelectMany(s => new[] { s.Seat, s.Holder }));
            ids.AddRange(state.Court.Select(c => c.Matter));
            ids.AddRange(state.Ruled);
            ids.AddRange(state.Works.Select(w => w.Structure));
            ids.AddRange(state.Projects.Select(p => p.Project));
            ids.AddRange(state.Errands.SelectMany(e => new[] { e.Errand, e.Follower }));
            ids.AddRange(state.Resting.Select(r => r.Person));
            ids.AddRange(state.Sites.Select(s => s.Site));
            ids.AddRange(state.SeatWarnings);
            return ids.Where(id => !string.IsNullOrEmpty(id)).Distinct();
        }
    }
}
