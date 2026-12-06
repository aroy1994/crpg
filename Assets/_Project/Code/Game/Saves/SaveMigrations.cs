using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Crpg.Game.Saves
{
    /// <summary>One step that upgrades a save's raw JSON from version <see cref="From"/> to the next.</summary>
    public interface ISaveMigration
    {
        int From { get; }

        void Upgrade(JObject save);
    }

    /// <summary>Raised when a save comes from a newer version of the game than this one.</summary>
    public sealed class SaveTooNewException : Exception
    {
        public SaveTooNewException(int saveVersion, int gameVersion)
            : base($"This save is from a newer version of the game (save format {saveVersion}; this game reads up to {gameVersion}). Update the game to load it.")
        {
        }
    }

    /// <summary>
    /// Save format versions (architecture rule 5). When the format changes, raise <see cref="CurrentVersion"/> and add
    /// a step that upgrades the old JSON; old saves then load through the chain. Steps never get removed.
    /// </summary>
    public static class SaveMigrations
    {
        public const int CurrentVersion = 1;

        /// <summary>Version N to N+1 steps, in order.</summary>
        public static readonly IReadOnlyList<ISaveMigration> Steps = new ISaveMigration[0];

        public static int VersionOf(JObject save) => save.Value<int?>("saveVersion") ?? throw new InvalidOperationException("Not a save file: it has no saveVersion.");

        /// <summary>Upgrades in place to <paramref name="current"/>. Throws <see cref="SaveTooNewException"/> for newer saves.</summary>
        public static JObject Upgrade(JObject save, int current = CurrentVersion, IReadOnlyList<ISaveMigration> steps = null)
        {
            steps = steps ?? Steps;
            var version = VersionOf(save);
            if (version > current)
            {
                throw new SaveTooNewException(version, current);
            }

            while (version < current)
            {
                var step = steps.FirstOrDefault(s => s.From == version) ?? throw new InvalidOperationException($"No migration from save version {version}.");
                step.Upgrade(save);
                version++;
                save["saveVersion"] = version;
            }

            return save;
        }
    }
}
