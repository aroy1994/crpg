using System.Collections.Generic;
using Newtonsoft.Json;

namespace Crpg.Data
{
    public enum FlagType
    {
        Bool,
        Int,
    }

    /// <summary>
    /// A declared story flag (flag.harwick-spared). Declaring each flag lets the validator catch typos in quests and
    /// dialogue. Any pack can read or write any declared flag; a DLC declares its own in its own pack.
    /// </summary>
    public sealed class FlagData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public FlagType Type { get; set; }

        /// <summary>false/true for bool flags, a whole number for int flags.</summary>
        [JsonProperty(Required = Required.Always)]
        public object Default { get; set; }

        /// <summary>One line on what sets it, for writers.</summary>
        [JsonProperty(Required = Required.Always)]
        public string SetBy { get; set; }

        /// <summary>The default as the store keeps it (bools as 0 and 1).</summary>
        [JsonIgnore]
        public int DefaultValue => Default is bool b ? (b ? 1 : 0) : Default is long l ? (int)l : 0;

        public override IEnumerable<string> CheckFields()
        {
            if (Type == FlagType.Bool && !(Default is bool))
            {
                yield return "a bool flag's default must be true or false";
            }

            if (Type == FlagType.Int && !(Default is long l && l >= int.MinValue && l <= int.MaxValue))
            {
                yield return "an int flag's default must be a whole number";
            }

            if (string.IsNullOrWhiteSpace(SetBy))
            {
                yield return "setBy must say what sets the flag";
            }
        }
    }
}
