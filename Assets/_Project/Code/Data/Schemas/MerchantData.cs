using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// A shop (B-7): its name and the items it sells (endless stock). A merchant in a scene names its data by ID, so
    /// a content pack can add or restock shops without touching scenes or code.
    /// </summary>
    public sealed class MerchantData : ContentItem
    {
        /// <summary>Item IDs for sale, in the order the shop lists them. A scroll or wand names its spell (U-1):
        /// "item.1st-rank-scroll@spell.heal".</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Stock { get; set; } = new List<string>();

        /// <summary>DD-3: buys things the Touch has warped (to burn them). Every other merchant refuses them.</summary>
        public bool BuysTouched { get; set; }

        /// <summary>GG-6: the keeper's level, for the haggling DC (GM Core level-based DCs).</summary>
        public int Level { get; set; } = 1;

        /// <summary>GG-6: the goods (economy goods IDs) the keeper buys from the party; empty: the kinds of things the shop sells.</summary>
        public List<string> Buys { get; set; } = new List<string>();

        /// <summary>GG-5: the person who keeps the shop (person.*), whose opinion moves prices.</summary>
        public string Keeper { get; set; }

        public override IEnumerable<ContentReference> References()
        {
            return base.References()
                .Concat(Stock.Select(spec => new ContentReference("stock", ItemSpec.ItemId(spec), typeof(ItemData))))
                .Concat(Stock.Where(spec => ItemSpec.SpellId(spec) != null).Select(spec => new ContentReference("stock spell", ItemSpec.SpellId(spec), typeof(SpellData))));
        }

        public override IEnumerable<string> CheckFields()
        {
            if (Stock.Count == 0)
            {
                yield return "a merchant needs at least one item in stock";
            }

            foreach (var duplicate in Stock.GroupBy(s => s).Where(g => g.Count() > 1))
            {
                yield return $"\"{duplicate.Key}\" is stocked twice";
            }
        }
    }
}
