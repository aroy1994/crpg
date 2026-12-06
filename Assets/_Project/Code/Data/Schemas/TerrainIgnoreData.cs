using System.Collections.Generic;

namespace Crpg.Data
{
    /// <summary>
    /// A-3: an ability to ignore difficult terrain (a feat, heritage, item or creature). By the Remaster rule, ignoring
    /// difficult terrain also lets you cross greater difficult terrain at the plain difficult-terrain cost; only
    /// <see cref="Greater"/> ignores greater difficult terrain outright.
    /// </summary>
    public sealed class TerrainIgnoreData
    {
        /// <summary>Only terrain with one of these tags ("plants", "fungi", "rubble"...); empty means any terrain.</summary>
        public List<string> Tags { get; set; } = new List<string>();

        /// <summary>Greater difficult terrain is ignored too, not just reduced to difficult.</summary>
        public bool Greater { get; set; }

        /// <summary>Only while Striding or Stepping (Light Step).</summary>
        public bool StrideAndStepOnly { get; set; }

        /// <summary>
        /// A-4: the terrain still costs extra, but you may Step into (ordinary) difficult terrain (Feather Step).
        /// </summary>
        public bool StepIntoOnly { get; set; }
    }
}
