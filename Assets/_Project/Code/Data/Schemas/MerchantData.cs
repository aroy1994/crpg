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
        /// <summary>Item IDs for sale, in the order the shop lists them.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Stock { get; set; } = new List<string>();

        public override IEnumerable<ContentReference> References()
        {
            return base.References().Concat(Stock.Select(id => new ContentReference("stock", id, typeof(ItemData))));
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
