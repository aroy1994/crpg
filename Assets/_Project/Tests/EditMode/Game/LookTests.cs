using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Characters.Looks;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// HH-9 to HH-14: generated looks, without UMA. Every pickable ancestry has two body types and builds a recipe
    /// (underclothes always first); sliders, colors and pieces stay inside the ancestry's data; looks survive the
    /// build's JSON (what saves hold) and older saves get a default look; Undo, presets and the mirror.
    /// </summary>
    public class LookTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static LookBook Book => new LookBook(Registry);

        private static IEnumerable<AncestryData> Pickable =>
            Registry.OfType<AncestryData>().Where(a => GameRelease.IsSelectable(a.PlayerSelectableFrom)).OrderBy(a => a.Id, StringComparer.Ordinal);

        [Test]
        public void EveryPickableAncestry_HasAProfile_WithTwoBodyTypes()
        {
            var book = Book;
            foreach (var ancestry in Pickable)
            {
                var profile = book.ProfileFor(ancestry.Id);
                Assert.IsNotNull(profile, ancestry.Id);
                Assert.AreEqual(2, profile.BodyTypes.Count, ancestry.Id);
                Assert.IsNotEmpty(profile.SkinTones, ancestry.Id);
                Assert.IsNotEmpty(profile.EyeColors, ancestry.Id);
            }
        }

        [Test]
        public void EveryPickableAncestry_AndBodyType_BuildsARecipe_WithUnderclothesFirst()
        {
            var book = Book;
            foreach (var ancestry in Pickable)
            {
                foreach (var body in book.ProfileFor(ancestry.Id).BodyTypes)
                {
                    var name = $"{ancestry.Id} {body.Id}";
                    var look = LookGenerator.Default(book, ancestry.Id, 7, body.Id);
                    var recipe = LookRecipe.For(book, look);
                    Assert.IsNotNull(recipe, name);
                    Assert.AreEqual(body.UmaRace, recipe.Race, name);
                    Assert.IsNotEmpty(recipe.Underclothes, name + ": teen rating, always underclothes");
                    CollectionAssert.AreEqual(recipe.Underclothes, recipe.Wardrobe.Take(recipe.Underclothes.Count).ToList(), name);
                    Assert.That(recipe.Height, Is.InRange(body.HeightMin, body.HeightMax), name);
                    Assert.IsTrue(recipe.Colors.ContainsKey(LookRecipe.SkinColor), name);
                    Assert.IsEmpty(LookGenerator.Problems(book, look, ancestry.Id), name);
                }
            }
        }

        [Test]
        public void EveryArmorCategory_HasAnOutfit_ForEveryBodyType_OverTheUnderclothes()
        {
            var book = Book;
            foreach (var category in new[] { "none", "unarmored", "light", "medium", "heavy" })
            {
                foreach (var body in new[] { "type-1", "type-2" })
                {
                    Assert.IsNotNull(book.OutfitFor(category, body), $"{category} {body}");
                    var recipe = LookRecipe.For(book, LookGenerator.Default(book, "ancestry.human", 3, body), category);
                    Assert.Greater(recipe.Wardrobe.Count, recipe.Underclothes.Count, $"{category} {body}: clothes on top");
                }
            }
        }

        [Test]
        public void ProfileRanges_StayInsideTheSlidersOwnRanges()
        {
            var book = Book;
            foreach (var profile in Registry.OfType<AppearanceProfileData>())
            {
                foreach (var slider in book.Sliders)
                {
                    Assert.IsTrue(profile.Sliders.ContainsKey(slider.Id), $"{profile.Id} {slider.Id}");
                    var own = profile.Sliders[slider.Id];
                    Assert.That(own.Min, Is.GreaterThanOrEqualTo(slider.Min - 0.0001f), $"{profile.Id} {slider.Id}");
                    Assert.That(own.Max, Is.LessThanOrEqualTo(slider.Max + 0.0001f), $"{profile.Id} {slider.Id}");
                }
            }
        }

        [Test]
        public void ThereAreAboutThirtyFaceSliders_AndNineBodySliders_InTheGroups()
        {
            // Body sliders stay neutral (teen rating): height, build, shoulders, waist and limbs; no chest slider.
            var book = Book;
            Assert.That(book.Sliders.Count(s => s.Group != "body"), Is.GreaterThanOrEqualTo(30));
            Assert.That(book.Sliders.Count(s => s.Group == "body"), Is.GreaterThanOrEqualTo(9));
            Assert.IsNull(book.Look("look.slider.chest"));
            foreach (var group in LookData.SliderGroups)
            {
                Assert.IsNotEmpty(book.SlidersIn(group), group);
            }
        }

        [Test]
        public void TheCatalog_HasTwelveHairstyles_EightBeards_AndThreeAges()
        {
            var looks = Registry.OfType<LookData>().ToList();
            Assert.That(looks.Count(l => l.Kind == LookData.Hair), Is.GreaterThanOrEqualTo(12));
            Assert.That(looks.Count(l => l.Kind == LookData.Beard), Is.GreaterThanOrEqualTo(8));
            Assert.AreEqual(3, looks.Count(l => l.Kind == LookData.Age));
            Assert.IsNotEmpty(looks.Where(l => l.Kind == LookData.Mark && l.Group == "scar"));
        }

        [Test]
        public void ADwarf_CantGetElfEars()
        {
            var book = Book;
            var elf = LookGenerator.Complete(book, LookGenerator.Default(book, "ancestry.elf", 11, "type-1"));
            elf.Sliders["look.slider.ear-size"] = 0.95f;
            var dwarfRange = book.Range(book.ProfileFor("ancestry.dwarf"), book.Look("look.slider.ear-size"));
            Assert.Less(dwarfRange.Max, book.Range(book.ProfileFor("ancestry.elf"), book.Look("look.slider.ear-size")).Min, "the data keeps them apart");

            var dwarf = LookGenerator.Complete(book, LookGenerator.Default(book, "ancestry.dwarf", 11, "type-1"));
            dwarf.Sliders["look.slider.ear-size"] = 0.95f;
            Assert.IsNotEmpty(LookGenerator.Problems(book, dwarf, "ancestry.dwarf"), "an elf's ears are out of a dwarf's range");
            LookGenerator.Fit(book, dwarf, "ancestry.dwarf");
            Assert.AreEqual(dwarfRange.Max, dwarf.Sliders["look.slider.ear-size"], 0.0001f);
            Assert.IsEmpty(LookGenerator.Problems(book, dwarf, "ancestry.dwarf"));
        }

        [Test]
        public void ALookMadeForAnotherAncestry_StartsAgainFromThisOnesDefault()
        {
            var book = Book;
            var elf = LookGenerator.Complete(book, LookGenerator.Default(book, "ancestry.elf", 5, "type-2"));
            Assert.IsTrue(LookGenerator.Fit(book, elf, "ancestry.orc"));
            Assert.AreEqual("ancestry.orc", elf.Ancestry);
            Assert.AreEqual("type-2", elf.BodyType, "the body type is kept");
            Assert.IsEmpty(LookGenerator.Problems(book, elf, "ancestry.orc"));
        }

        [Test]
        public void TheSecondBodyType_IsNeverGivenABeard()
        {
            var book = Book;
            var random = new Random(3);
            for (var i = 0; i < 50; i++)
            {
                var look = LookGenerator.Default(book, "ancestry.dwarf", i, "type-2");
                LookGenerator.Randomise(book, look, random);
                Assert.AreEqual(AppearanceLookData.None, look.Beard);
            }
        }

        /// <summary>HH-14: two hundred random characters, every one inside its ancestry and buildable.</summary>
        [Test]
        public void TwoHundredRandomCharacters_AreAllowed_AndBuildRecipes()
        {
            var book = Book;
            var ancestries = Pickable.Select(a => a.Id).ToList();
            var random = new Random(2026);
            for (var i = 0; i < 200; i++)
            {
                var ancestry = ancestries[random.Next(ancestries.Count)];
                var look = LookGenerator.Default(book, ancestry, random.Next());
                LookGenerator.Randomise(book, look, random, bodyTypeToo: true);
                var name = $"#{i} {ancestry} {look.BodyType}";
                Assert.IsEmpty(LookGenerator.Problems(book, look, ancestry), name);
                var recipe = LookRecipe.For(book, look, new[] { "none", "light", "medium", "heavy" }[random.Next(4)]);
                Assert.IsNotNull(recipe, name);
                Assert.IsTrue(recipe.Underclothes.All(recipe.Wardrobe.Contains), name);
                Assert.IsTrue(recipe.Dna.Values.All(v => v >= 0f && v <= 1f), name);
                Assert.AreEqual(recipe.Wardrobe.Count, recipe.Wardrobe.Distinct().Count(), name);
            }
        }

        [Test]
        public void RandomisingOneGroup_LeavesTheOthersAlone()
        {
            var book = Book;
            var look = LookGenerator.Complete(book, LookGenerator.Default(book, "ancestry.human", 9, "type-1"));
            var before = look.Clone();
            LookGenerator.Randomise(book, look, new Random(1), "nose");
            foreach (var slider in book.Sliders.Where(s => s.Group != "nose"))
            {
                Assert.AreEqual(before.Sliders[slider.Id], look.Sliders[slider.Id], slider.Id);
            }

            Assert.AreEqual(before.Hair, look.Hair);
            Assert.AreEqual(before.Skin, look.Skin);
            Assert.IsTrue(book.SlidersIn("nose").Any(s => before.Sliders[s.Id] != look.Sliders[s.Id]), "the nose changed");
        }

        [Test]
        public void TheDefaultLook_IsTheSameEveryTime()
        {
            var book = Book;
            var a = LookGenerator.Complete(book, LookGenerator.Default(book, "ancestry.gnome", 1234));
            var b = LookGenerator.Complete(book, LookGenerator.Default(book, "ancestry.gnome", 1234));
            Assert.AreEqual(a.Key(), b.Key());
            Assert.AreNotEqual(a.Key(), LookGenerator.Complete(book, LookGenerator.Default(book, "ancestry.gnome", 1235)).Key());
        }

        [Test]
        public void ALook_RoundTripsThroughTheBuildJson()
        {
            var book = Book;
            var build = Registry.Get<BuildData>("build.quickstart-fighter").Clone();
            var look = LookGenerator.Default(book, build.AncestryId, 77);
            LookGenerator.Randomise(book, look, new Random(77));
            look.Marks = new List<string> { "look.mark.scar-old" };
            build.Appearance.Look = look;

            var again = (BuildData)ContentLoader.Parse(build.ToJson(), ContentTypes.ForPrefix("build"));
            Assert.AreEqual(look.Key(), again.Appearance.Look.Key());
            Assert.AreEqual(LookRecipe.For(book, look).Wardrobe, LookRecipe.For(book, again.Appearance.Look).Wardrobe);

            var party = new PartyState(Registry);
            var member = party.Add(build);
            Assert.AreEqual(look.Key(), member.Build.Appearance.Look.Key(), "a party member keeps it");
        }

        [Test]
        public void AnOlderSave_GetsADefaultLookByAncestry_AndCompanionsAreLeftAlone()
        {
            var hero = JObject.Parse(Registry.Get<BuildData>("build.quickstart-cleric").ToJson());
            ((JObject)hero["appearance"]).Remove("look");
            var companion = JObject.Parse(Registry.Get<BuildData>("build.quickstart-rogue").ToJson());
            companion["companionId"] = "companion.wren-ashby";
            ((JObject)companion["appearance"]).Remove("look");
            var file = new JObject
            {
                ["saveVersion"] = 2,
                ["party"] = new JArray(new JObject { ["build"] = hero }, new JObject { ["build"] = companion }),
                ["reserve"] = new JArray(),
            };

            SaveMigrations.Upgrade(file, 3);

            Assert.AreEqual(3, file.Value<int>("saveVersion"));
            var look = (JObject)file["party"][0]["build"]["appearance"]["look"];
            Assert.IsNotNull(look);
            Assert.AreEqual("ancestry.human", (string)look["ancestry"]);
            Assert.AreEqual(LookGenerator.SeedFrom("Maren Ashford"), (int)look["seed"]);
            Assert.IsNull(file["party"][1]["build"]["appearance"]["look"], "a companion keeps their own body");

            var upgraded = (BuildData)ContentLoader.Parse(file["party"][0]["build"].ToString(), ContentTypes.ForPrefix("build"));
            var book = Book;
            var shown = LookResolver.For(book, upgraded);
            Assert.IsEmpty(LookGenerator.Problems(book, shown, upgraded.AncestryId));
            upgraded.Appearance.Look = null;
            Assert.AreEqual(shown.Key(), LookResolver.For(book, upgraded).Key(), "the same look as a build that never had one");
        }

        [Test]
        public void ThePresentFormat_UpgradesAllTheWayUp()
        {
            Assert.AreEqual(3, SaveMigrations.CurrentVersion);
            Assert.IsTrue(SaveMigrations.Steps.Any(s => s is AppearanceLookMigration && s.From == 2));
        }

        [Test]
        public void Undo_TakesBackOneChangeAtATime()
        {
            var book = Book;
            var history = new LookHistory();
            var look = LookGenerator.Complete(book, LookGenerator.Default(book, "ancestry.human", 1, "type-1"));
            var first = look.Key();
            history.Push(look);
            look.Hair = AppearanceLookData.None;
            var second = look.Key();
            history.Push(look);
            look.Skin = "#4a2c1d";

            Assert.AreEqual(second, history.Undo().Key());
            Assert.AreEqual(first, history.Undo().Key());
            Assert.IsNull(history.Undo());
        }

        [Test]
        public void Presets_AreKeptInTheirFolder_AndFitAnotherAncestry()
        {
            var folder = Path.Combine(Path.GetTempPath(), "crpg-look-presets-" + Guid.NewGuid().ToString("N"));
            try
            {
                var book = Book;
                var presets = new LookPresets(folder);
                var look = LookGenerator.Complete(book, LookGenerator.Default(book, "ancestry.elf", 4, "type-1"));
                presets.Save("../Sneaky Elf", look);
                CollectionAssert.AreEqual(new[] { "___Sneaky Elf" }, presets.Names(), "the name can't leave the folder");
                var loaded = presets.Load("___Sneaky Elf");
                Assert.AreEqual(look.Key(), loaded.Key());

                LookGenerator.Fit(book, loaded, "ancestry.dwarf");
                Assert.IsEmpty(LookGenerator.Problems(book, LookGenerator.Complete(book, loaded), "ancestry.dwarf"));
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        [Test]
        public void TheMirror_ChargesOnlyForAChange_AndRebuildsTheHero()
        {
            var book = Book;
            var party = new PartyState(Registry, 100);
            var hero = party.Add(Registry.Get<BuildData>("build.quickstart-cleric").Clone());
            var request = MirrorVisit.Open(party, book, 50);
            Assert.IsNotNull(request);
            Assert.IsTrue(MirrorVisit.Close(request.Look.Clone()), "the same look");
            Assert.AreEqual(100, party.Purse.Copper, "looking is free");

            request = MirrorVisit.Open(party, book, 50);
            var changed = request.Look.Clone();
            changed.Hair = AppearanceLookData.None;
            Assert.IsTrue(MirrorVisit.Close(changed));
            Assert.AreEqual(50, party.Purse.Copper);
            Assert.AreEqual(AppearanceLookData.None, hero.Build.Appearance.Look.Hair);
            Assert.IsNull(MirrorVisit.Showing);

            party.Purse.TrySpend(50);
            request = MirrorVisit.Open(party, book, 50);
            var again = request.Look.Clone();
            again.Skin = book.ProfileFor("ancestry.human").SkinTones.Last().Color;
            Assert.IsFalse(MirrorVisit.Close(again), "no coin, no change");
            Assert.AreNotEqual(again.Skin, hero.Build.Appearance.Look.Skin);
            Assert.AreSame(request, MirrorVisit.Showing, "still open, so the player can leave");
            MirrorVisit.Close(null);
        }
    }
}
