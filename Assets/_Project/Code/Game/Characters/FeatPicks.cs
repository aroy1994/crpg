using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Characters
{
    /// <summary>
    /// What the player picked for the feats in a set of slots (character creation or one level-up): the feat's own
    /// choice, and, when the feat grants another feat (General Training), that feat's choice too.
    /// </summary>
    public sealed class FeatPicks
    {
        private readonly ContentRegistry _registry;
        private readonly Dictionary<int, List<string>> _picks = new Dictionary<int, List<string>>();
        private readonly Dictionary<int, List<string>> _granted = new Dictionary<int, List<string>>();

        public FeatPicks(ContentRegistry registry)
        {
            _registry = registry;
        }

        /// <summary>Values picked for the slot's feat (for a feat-granting feat: the granted feat's ID).</summary>
        public List<string> For(int slot) => Get(_picks, slot);

        /// <summary>Values picked for the feat that the slot's feat grants.</summary>
        public List<string> ForGranted(int slot) => Get(_granted, slot);

        /// <summary>Forget the picks when the slot's feat changes.</summary>
        public void Clear(int slot)
        {
            _picks.Remove(slot);
            _granted.Remove(slot);
        }

        public void ClearAll()
        {
            _picks.Clear();
            _granted.Clear();
        }

        /// <summary>The feat a slot's feat grants (General Training's general feat), or null.</summary>
        public FeatData GrantedFeat(int slot, string featId)
        {
            if (featId == null || !_registry.TryGet<FeatData>(featId, out var feat) || feat.Choice?.Kind != FeatChoiceKind.Feat)
            {
                return null;
            }

            var id = For(slot).FirstOrDefault();
            return id != null && _registry.TryGet<FeatData>(id, out var granted) ? granted : null;
        }

        /// <summary>Granted feats for every slot except one (they count as taken, and their prerequisites follow).</summary>
        public IEnumerable<string> GrantedFeatIds(IReadOnlyList<string> feats, int exceptSlot = -1)
        {
            for (var i = 0; i < feats.Count; i++)
            {
                var granted = i == exceptSlot ? null : GrantedFeat(i, feats[i]);
                if (granted != null)
                {
                    yield return granted.Id;
                }
            }
        }

        /// <summary>The picks as build data, in slot order (granted feats' picks right after their granter's).</summary>
        public List<BuildFeatChoiceData> ToChoices(IReadOnlyList<string> feats, int exceptSlot = -1)
        {
            var choices = new List<BuildFeatChoiceData>();
            for (var i = 0; i < feats.Count; i++)
            {
                if (i == exceptSlot || feats[i] == null || !_registry.TryGet<FeatData>(feats[i], out var feat) || feat.Choice == null || For(i).Count == 0)
                {
                    continue;
                }

                choices.Add(new BuildFeatChoiceData { Feat = feat.Id, Values = For(i).ToList() });
                var granted = GrantedFeat(i, feat.Id);
                if (granted?.Choice != null && ForGranted(i).Count > 0)
                {
                    choices.Add(new BuildFeatChoiceData { Feat = granted.Id, Values = ForGranted(i).ToList() });
                }
            }

            return choices;
        }

        /// <summary>Problems with a slot's picks: its own choice, then the granted feat's prerequisites and choice.</summary>
        public IEnumerable<string> Problems(int slot, FeatData feat, FeatContext context, IEnumerable<string> takenElsewhere = null)
        {
            var taken = (takenElsewhere ?? Enumerable.Empty<string>()).ToList();
            foreach (var problem in FeatChoiceRules.Problems(feat, For(slot), context, _registry, taken))
            {
                yield return problem;
            }

            var granted = GrantedFeat(slot, feat.Id);
            if (granted != null)
            {
                foreach (var problem in FeatChoiceRules.Problems(granted, ForGranted(slot), context, _registry, taken))
                {
                    yield return problem;
                }
            }
        }

        /// <summary>Reads picks back from build data for the feats in these slots.</summary>
        public void Load(IReadOnlyList<string> feats, IEnumerable<BuildFeatChoiceData> choices)
        {
            ClearAll();
            var unused = (choices ?? Enumerable.Empty<BuildFeatChoiceData>()).ToList();
            for (var i = 0; i < feats.Count; i++)
            {
                var pick = feats[i] == null ? null : unused.FirstOrDefault(c => c.Feat == feats[i]);
                if (pick == null)
                {
                    continue;
                }

                unused.Remove(pick);
                For(i).AddRange(pick.Values);
                var granted = GrantedFeat(i, feats[i]);
                var grantedPick = granted == null ? null : unused.FirstOrDefault(c => c.Feat == granted.Id);
                if (grantedPick != null)
                {
                    unused.Remove(grantedPick);
                    ForGranted(i).AddRange(grantedPick.Values);
                }
            }
        }

        private static List<string> Get(Dictionary<int, List<string>> map, int slot)
        {
            if (!map.TryGetValue(slot, out var list))
            {
                list = new List<string>();
                map[slot] = list;
            }

            return list;
        }
    }
}
