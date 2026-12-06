using System.IO;

namespace Crpg.Game.Saves
{
    /// <summary>
    /// A-2: the company name changed from Unity's "DefaultCompany" to "Roy Games", which moves Unity's per-user data
    /// folder (AppData/LocalLow/&lt;company&gt;/CRPG: the options file and logs). On the first launch after the change
    /// this copies the old folder's files across so nothing is lost. It copies rather than moves (the old folder stays
    /// as a backup) and never overwrites a file the new folder already has. Save games live in Documents/CRPG/Saves
    /// and don't move.
    /// </summary>
    public static class DataFolderMigration
    {
        public const string OldCompany = "DefaultCompany";

        /// <summary>Left in the new folder once the copy is done, so it only happens once.</summary>
        public const string MarkerFile = "copied-from-DefaultCompany.txt";

        /// <summary>
        /// The old folder for a data folder of the form ".../&lt;company&gt;/&lt;product&gt;": the same path with
        /// "DefaultCompany" as the company. Null when the company already is "DefaultCompany" or the path is too short.
        /// </summary>
        public static string OldFolderFor(string dataFolder)
        {
            var product = Path.GetFileName(dataFolder.TrimEnd('/', '\\'));
            var company = Path.GetDirectoryName(dataFolder.TrimEnd('/', '\\'));
            var root = company == null ? null : Path.GetDirectoryName(company);
            if (string.IsNullOrEmpty(product) || root == null || Path.GetFileName(company) == OldCompany)
            {
                return null;
            }

            return Path.Combine(root, OldCompany, product);
        }

        /// <summary>
        /// Copies every file under <paramref name="oldFolder"/> into <paramref name="newFolder"/> (keeping sub-folders)
        /// unless the new folder already has it. Returns how many files were copied; 0 when there's nothing to do or
        /// it was done before.
        /// </summary>
        public static int CopyAcross(string oldFolder, string newFolder)
        {
            if (oldFolder == null || !Directory.Exists(oldFolder) || File.Exists(Path.Combine(newFolder, MarkerFile)))
            {
                return 0;
            }

            var copied = 0;
            foreach (var file in Directory.GetFiles(oldFolder, "*", SearchOption.AllDirectories))
            {
                var relative = file.Substring(oldFolder.TrimEnd('/', '\\').Length + 1);
                var target = Path.Combine(newFolder, relative);
                if (File.Exists(target))
                {
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
                copied++;
            }

            Directory.CreateDirectory(newFolder);
            File.WriteAllText(Path.Combine(newFolder, MarkerFile), $"Files copied from {oldFolder} when the company name changed ({copied} files). The old folder was left as it was.\n");
            return copied;
        }
    }
}
