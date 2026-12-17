using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Holdings;

namespace Crpg.Tests.EditMode.Holdings
{
    /// <summary>The base game plus the release-2 pack (the holdings sample), loaded once.</summary>
    internal static class HoldingsContent
    {
        public const string Thorne = "tenure.sample-thorne";
        public const string Bishop = "tenure.sample-bishop";
        public const string Bank = "tenure.sample-bank";
        public const string Blackwood = "tenure.sample-blackwood";

        public static readonly string[] Tenures = { Thorne, Bishop, Bank, Blackwood };

        private static ContentLoadResult _loaded;

        /// <summary>Assets/_Project/Packs/Release2/Data, found from the base data folder.</summary>
        public static string Release2Root => Path.GetFullPath(Path.Combine(TestContent.DataRoot, "..", "Packs", "Release2", "Data"));

        public static ContentLoadResult Loaded => _loaded ?? (_loaded = ContentLoader.LoadPacks(new[] { PackSource.FromFolder(TestContent.DataRoot), PackSource.FromFolder(Release2Root) }));

        public static ContentRegistry Registry => Loaded.Registry;

        public static HoldingsCatalog Catalog => new HoldingsCatalog(Registry);
    }
}
