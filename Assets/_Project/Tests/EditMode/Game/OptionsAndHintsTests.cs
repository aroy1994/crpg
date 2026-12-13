using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Settings;
using Crpg.Game.Story;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>B-8: the player's options file and the once-only tutorial hints.</summary>
    public class OptionsAndHintsTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [TearDown]
        public void RestoreDefaults() => GameplayOptions.Apply(new GameplayOptionsData());

        [Test]
        public void Options_RoundTripThroughTheirFile()
        {
            var path = Path.Combine(Path.GetTempPath(), "crpg-options-test", PlayerOptions.FileName);
            var options = new PlayerOptions();
            options.Graphics.Width = 1920;
            options.Graphics.Height = 1080;
            options.Graphics.Mode = GraphicsOptionsData.Windowed;
            options.Graphics.VSync = false;
            options.Graphics.FrameCap = 60;
            options.Audio.Music = 0.25f;
            options.BindingOverrides = "{\"bindings\":[]}";
            options.Gameplay.Difficulty = Difficulty.Hard;
            options.Gameplay.EnemyTurnPace = 0.5f;
            options.Gameplay.Autosave = false;
            options.Gameplay.HeroPointRerollOnSuccess = true;
            options.SeenHints.Add("hint.combat");
            options.Save(path);

            var back = PlayerOptions.Load(path);
            Assert.AreEqual(1920, back.Graphics.Width);
            Assert.AreEqual(GraphicsOptionsData.Windowed, back.Graphics.Mode);
            Assert.IsFalse(back.Graphics.VSync);
            Assert.AreEqual(60, back.Graphics.FrameCap);
            Assert.AreEqual(0.25f, back.Audio.Music, 0.0001f);
            Assert.AreEqual(options.BindingOverrides, back.BindingOverrides);
            Assert.AreEqual(Difficulty.Hard, back.Gameplay.Difficulty);
            Assert.AreEqual(0.5f, back.Gameplay.EnemyTurnPace, 0.0001f);
            Assert.IsFalse(back.Gameplay.Autosave);
            CollectionAssert.AreEqual(new[] { "hint.combat" }, back.SeenHints);
            File.Delete(path);
        }

        [Test]
        public void Brightness_DefaultsToZero_RoundTrips_AndIsClamped()
        {
            Assert.AreEqual(0f, PlayerOptions.Parse("{}").Graphics.Brightness, "an old options file without it");
            var options = new PlayerOptions();
            options.Graphics.Brightness = 0.45f;
            Assert.AreEqual(0.45f, PlayerOptions.Parse(options.ToJson()).Graphics.Brightness, 0.0001f);
            Assert.AreEqual(GraphicsOptionsData.MaxBrightness, PlayerOptions.Parse("{\"graphics\":{\"brightness\":9}}").Graphics.Brightness);
            Assert.AreEqual(GraphicsOptionsData.MinBrightness, PlayerOptions.Parse("{\"graphics\":{\"brightness\":-9}}").Graphics.Brightness);
        }

        [Test]
        public void Options_MissingOrDamaged_FallBackToDefaults()
        {
            var missing = PlayerOptions.Load(Path.Combine(Path.GetTempPath(), "no-such-folder-crpg", "options.json"));
            Assert.IsTrue(missing.Gameplay.Hints);
            Assert.AreEqual(1f, missing.Gameplay.EnemyTurnPace);

            var path = Path.Combine(Path.GetTempPath(), "crpg-options-bad.json");
            File.WriteAllText(path, "{ not json");
            Assert.IsTrue(PlayerOptions.Load(path).Gameplay.Autosave);
            File.Delete(path);

            var odd = PlayerOptions.Parse("{\"audio\":{\"master\":7},\"gameplay\":{\"enemyTurnPace\":-2},\"somethingNew\":1}");
            Assert.AreEqual(1f, odd.Audio.Master, "clamped");
            Assert.AreEqual(0f, odd.Gameplay.EnemyTurnPace);
            Assert.IsNotNull(odd.Graphics);
        }

        [Test]
        public void GameplayOptions_ApplyTheirFields()
        {
            GameplayOptions.Apply(new GameplayOptionsData { HeroPointPrompts = false, Hints = false, ShowRollBreakdowns = false, EnemyTurnPace = 0f, Autosave = false, HeroPointRerollOnSuccess = true });
            Assert.IsFalse(GameplayOptions.HeroPointPromptsByDefault);
            Assert.IsFalse(GameplayOptions.Hints);
            Assert.IsFalse(GameplayOptions.ShowRollBreakdowns);
            Assert.IsFalse(GameplayOptions.Autosave);
            Assert.IsTrue(GameplayOptions.HeroPointRerollOnSuccess);
            Assert.AreEqual(0f, GameplayOptions.EnemyTurnPace);
            Assert.IsFalse(new Crpg.Game.Party.HeroPoints().Ask, "new characters follow the default");
        }

        [Test]
        public void EveryTrigger_HasAHint()
        {
            var hints = Registry.OfType<HintData>().ToList();
            CollectionAssert.AreEquivalent(HintData.Triggers, hints.Select(h => h.Trigger).Distinct());
            Assert.IsTrue(hints.All(h => h.Text.Length > 40 && h.Text.Length < 400), "short, plain text");
        }

        [Test]
        public void Hints_FireOnceEach_AndAreListedToReread()
        {
            var options = new PlayerOptions();
            var hints = new TutorialHints(Registry, options);
            HintData shown = null;
            hints.Shown += h => shown = h;

            var first = hints.Fire(HintData.CombatStarted);
            Assert.IsNotNull(first);
            Assert.AreSame(first, shown);
            Assert.IsNull(hints.Fire(HintData.CombatStarted), "once only");
            Assert.IsNotNull(hints.Fire(HintData.TrapFound));
            Assert.AreEqual(2, hints.Seen().Count);
            Assert.AreEqual(first.Id, hints.Seen()[0].Id, "journal order");

            hints.Reset();
            Assert.IsNotNull(hints.Fire(HintData.CombatStarted), "after a reset they show again");
        }

        [Test]
        public void Hints_SwitchedOff_StayUnseen()
        {
            var options = new PlayerOptions();
            var hints = new TutorialHints(Registry, options);
            GameplayOptions.Hints = false;
            Assert.IsNull(hints.Fire(HintData.LevelUp));
            Assert.IsEmpty(options.SeenHints);
            GameplayOptions.Hints = true;
            Assert.IsNotNull(hints.Fire(HintData.LevelUp));
        }

        [Test]
        public void StateHints_ReportLowHp_Quests_LevelUps_AndTheMark()
        {
            var party = new Crpg.Game.Party.PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            var raised = new System.Collections.Generic.List<string>();
            void Listen(string t) => raised.Add(t);
            HintEvents.Raised += Listen;
            try
            {
                HintEvents.CheckState(party);
                Assert.IsEmpty(raised, "nothing to say about a fresh, healthy party");

                var hero = party.MainCharacter.Character;
                hero.TakeDamage(hero.MaxHitPoints - hero.MaxHitPoints / HintEvents.LowHpFraction);
                party.Standing.Change(StandingIds.Mark, 40, "test");
                HintEvents.CheckState(party);
                CollectionAssert.Contains(raised, HintData.LowHp);
                CollectionAssert.Contains(raised, HintData.MarkShows);

                raised.Clear();
                party.RaiseRested();
                CollectionAssert.AreEqual(new[] { HintData.Rested }, raised);
            }
            finally
            {
                HintEvents.Raised -= Listen;
            }
        }
    }
}
