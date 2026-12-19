using System;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// BB-5: the hero's body in character creation. Which bodies an ancestry is offered, the fall back to the stand-in
    /// presets when no model can be shown, and that builds and saves from before BB-5 are untouched.
    /// </summary>
    public class HeroBodyTests
    {
        private const string CastTablePath = "Assets/_Project/Art/Generated/Characters/meshy-characters.json";
        private const string V1FixturePath = "Assets/_Project/Tests/EditMode/Fixtures/save-v1.json";

        private static readonly string[] FirstReleaseAncestries = { "ancestry.human", "ancestry.dwarf", "ancestry.elf", "ancestry.halfling" };

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static bool Everything(string bodyId) => true;

        [Test]
        public void EveryFirstReleaseAncestry_HasABody_AndTheIdsAreModelIds()
        {
            var bodies = Registry.OfType<HeroBodyData>().ToList();

            Assert.IsNotEmpty(bodies);
            foreach (var body in bodies)
            {
                StringAssert.StartsWith(HeroBodyData.IdPrefix, body.Id);
                Assert.IsTrue(HeroBodies.IsModel(body.Id));
                Assert.AreEqual(HeroBodyData.IdPrefix + body.Model, body.Id, "a body is named for its model");
            }

            foreach (var ancestry in FirstReleaseAncestries)
            {
                Assert.IsNotEmpty(HeroBodies.ModelsFor(Registry, ancestry, Everything), ancestry);
            }

            // The models there are today: two or more where the art allows (docs/art/needs.md lists the gaps).
            Assert.GreaterOrEqual(HeroBodies.ModelsFor(Registry, "ancestry.human", Everything).Count, 2);
            Assert.GreaterOrEqual(HeroBodies.ModelsFor(Registry, "ancestry.dwarf", Everything).Count, 2);
            Assert.GreaterOrEqual(HeroBodies.ModelsFor(Registry, "ancestry.halfling", Everything).Count, 2);
            Assert.IsFalse(HeroBodies.IsModel("body.average"));
            Assert.IsFalse(HeroBodies.IsModel(null));
        }

        [Test]
        public void EveryBody_UsesAGenericModelFromTheCastTable_AndItsTintsAreTheTablesOwn()
        {
            var table = JObject.Parse(File.ReadAllText(CastTablePath));
            var characters = table["characters"].ToDictionary(c => (string)c["slug"]);
            var tints = table["tints"].ToDictionary(t => (string)t["name"], t => (string)t["color"]);

            foreach (var body in Registry.OfType<HeroBodyData>())
            {
                Assert.IsTrue(characters.TryGetValue(body.Model, out var character), $"{body.Id}: no \"{body.Model}\" in the cast table");
                Assert.IsTrue((bool)character["placed"], body.Id);
                Assert.AreEqual("shared", (string)character["controller"], $"{body.Id}: a hero walks and fights, so it needs the shared controller");

                // Nobody the story names: not a companion, nobody with a portrait, no named foe.
                Assert.IsEmpty((string)character["companion"], body.Id);
                Assert.IsEmpty((string)character["portrait"], body.Id);
                Assert.IsEmpty(character["creatures"], body.Id);

                foreach (var tint in body.Tints)
                {
                    Assert.IsTrue(tints.TryGetValue(tint.Id, out var color), $"{body.Id}: no tint \"{tint.Id}\" in the cast table");
                    Assert.AreEqual(color.ToLowerInvariant(), tint.Color.ToLowerInvariant(), $"{body.Id}: the swatch for {tint.Id} shows the table's color");
                }
            }
        }

        [Test]
        public void Creation_OffersTheAncestrysModels_WhenTheyCanBeShown()
        {
            var human = HeroBodies.Offered(Registry, "ancestry.human", Everything);
            var dwarf = HeroBodies.Offered(Registry, "ancestry.dwarf", Everything);

            Assert.IsTrue(human.All(o => Registry.Get<HeroBodyData>(o.Id).AncestryId == "ancestry.human"));
            Assert.IsTrue(dwarf.All(o => Registry.Get<HeroBodyData>(o.Id).AncestryId == "ancestry.dwarf"));
            CollectionAssert.IsEmpty(human.Select(o => o.Id).Intersect(dwarf.Select(o => o.Id)));
            CollectionAssert.DoesNotContain(human.Select(o => o.Id).ToList(), "body.average", "the stand-in bodies are replaced");
            Assert.AreEqual(Registry.Get<HeroBodyData>(human[0].Id).Name, human[0].Label);
        }

        [Test]
        public void Creation_OffersOnlyTheModelsThisComputerHas()
        {
            var one = HeroBodies.ModelsFor(Registry, "ancestry.human", Everything)[1].Id;

            var offered = HeroBodies.Offered(Registry, "ancestry.human", id => id == one);

            CollectionAssert.AreEqual(new[] { one }, offered.Select(o => o.Id).ToList());
        }

        [Test]
        public void WithNoModels_OrAnAncestryWithNoBodies_TheStandInPresetsStay()
        {
            CollectionAssert.AreEqual(CreationCatalog.Bodies.ToList(), HeroBodies.Offered(Registry, "ancestry.human", null).ToList(), "nothing can be shown");
            CollectionAssert.AreEqual(CreationCatalog.Bodies.ToList(), HeroBodies.Offered(Registry, "ancestry.human", _ => false).ToList());
            CollectionAssert.AreEqual(CreationCatalog.Bodies.ToList(), HeroBodies.Offered(Registry, "ancestry.reedfolk", Everything).ToList(), "an ancestry with no bodies in the data");
            CollectionAssert.AreEqual(CreationCatalog.Bodies.ToList(), HeroBodies.Offered(Registry, null, Everything).ToList(), "no ancestry chosen yet");
        }

        [Test]
        public void ADraft_WithoutModels_IsAsItWasBeforeBb5()
        {
            var draft = CharacterCreationTests.HumanFighter();

            Assert.AreEqual("body.average", draft.Appearance.Body);
            Assert.IsNull(draft.Appearance.ClothingTint);
            Assert.IsFalse(draft.HasModelBody);
            CollectionAssert.AreEqual(CreationCatalog.Bodies.ToList(), draft.OfferedBodies.ToList());
            CollectionAssert.IsEmpty(draft.OfferedClothingTints);
            CollectionAssert.IsEmpty(draft.Problems(CreationStep.Appearance));
            CollectionAssert.IsEmpty(draft.Steps.SelectMany(draft.Problems));
        }

        [Test]
        public void ADraft_TakesABodyOfItsAncestry_AndChangesItWithTheAncestry()
        {
            var draft = new CharacterDraft(Registry) { CanShowBody = Everything };
            Assert.AreEqual("body.average", draft.Appearance.Body, "no ancestry yet: nothing to fit");

            draft.SetAncestry("ancestry.human");
            var human = draft.Appearance.Body;
            Assert.AreEqual("ancestry.human", Registry.Get<HeroBodyData>(human).AncestryId);
            Assert.IsTrue(draft.HasModelBody);
            Assert.IsNotEmpty(draft.OfferedClothingTints);
            CollectionAssert.IsEmpty(draft.Problems(CreationStep.Appearance));

            draft.SetAncestry("ancestry.dwarf");
            Assert.AreEqual("ancestry.dwarf", Registry.Get<HeroBodyData>(draft.Appearance.Body).AncestryId, "a dwarf doesn't keep a human's body");

            draft.SetAncestry("ancestry.reedfolk");
            Assert.AreEqual("body.average", draft.Appearance.Body, "no bodies for this ancestry: back to the stand-in");
            Assert.IsFalse(draft.HasModelBody);
        }

        [Test]
        public void TheClothesTint_BelongsToTheBody()
        {
            var draft = new CharacterDraft(Registry) { CanShowBody = Everything };
            draft.SetAncestry("ancestry.human");
            var tint = draft.OfferedClothingTints[0].Id;
            draft.Appearance.ClothingTint = tint;

            var other = draft.OfferedBodies.First(o => o.Id != draft.Appearance.Body).Id;
            draft.SetBody(other);
            Assert.AreEqual(Registry.Get<HeroBodyData>(other).Tint(tint) != null ? tint : null, draft.Appearance.ClothingTint, "kept only if the new body has it");

            draft.Appearance.ClothingTint = "no-such-tint";
            draft.SetAncestry("ancestry.elf");
            Assert.IsNull(draft.Appearance.ClothingTint, "an unknown tint is dropped");

            draft.Appearance.ClothingTint = draft.OfferedClothingTints[0].Id;
            draft.SetAncestry("ancestry.reedfolk");
            Assert.IsNull(draft.Appearance.ClothingTint, "the stand-in figure has no tints");
        }

        [Test]
        public void AModelBody_MadeWhereTheModelsAre_IsKeptWhereTheyArent()
        {
            var made = new CharacterDraft(Registry) { CanShowBody = Everything };
            made.SetAncestry("ancestry.halfling");
            var body = made.Appearance.Body;
            var build = Registry.Get<BuildData>("build.quickstart-sorcerer").Clone();
            Assert.AreEqual("ancestry.halfling", build.AncestryId);
            build.Appearance.Body = body;
            build.Appearance.ClothingTint = "blue";

            // Opened again (a respec) on a computer without the models.
            var reopened = CharacterDraft.FromBuild(build, Registry);
            Assert.AreEqual(body, reopened.Appearance.Body);
            Assert.AreEqual("blue", reopened.Appearance.ClothingTint);
            reopened.CanShowBody = _ => false;
            Assert.AreEqual(body, reopened.Appearance.Body, "the look comes back when the models do");
            CollectionAssert.AreEqual(CreationCatalog.Bodies.ToList(), reopened.OfferedBodies.ToList(), "but only the stand-ins are on offer here");
        }

        /// <summary>HH-13: quick-start heroes wear generated looks now (no ready-made model body, which would win over the look).</summary>
        [Test]
        public void QuickStartBuilds_CarryAGeneratedLook_AndNoModelBody()
        {
            foreach (var build in Registry.OfType<BuildData>().Where(b => b.Id.StartsWith("build.quickstart-")))
            {
                Assert.IsFalse(HeroBodies.IsModel(build.Appearance?.Body), build.Id);
                Assert.IsNotNull(build.Appearance?.Look, build.Id + " has a look");
                var draft = CharacterDraft.FromBuild(build, Registry);
                Assert.AreEqual(build.Appearance.Look.Key(), draft.Appearance.Look.Key(), build.Id + ": the draft keeps the look");
            }
        }

        [Test]
        public void ABuildFromBeforeBb5_StillParses_AndANewOneRoundTrips()
        {
            var old = Registry.Get<BuildData>("build.quickstart-fighter").ToJson();
            var json = JObject.Parse(old);
            ((JObject)json["appearance"]).Remove("clothingTint");
            var parsed = (BuildData)ContentLoader.Parse(json.ToString(), ContentTypes.ForPrefix("build"));
            Assert.AreEqual("body.broad", parsed.Appearance.Body);
            Assert.IsNull(parsed.Appearance.ClothingTint);

            parsed.Appearance.Body = "body.model.dwarf-smith";
            parsed.Appearance.ClothingTint = "ochre";
            var again = parsed.Clone();
            Assert.AreEqual("body.model.dwarf-smith", again.Appearance.Body);
            Assert.AreEqual("ochre", again.Appearance.ClothingTint);
        }

        private static JObject Save(PartyState party)
        {
            var header = new SaveHeader { Name = "A new look", Kind = SaveKind.Manual, SavedAtUtc = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc) };
            var scene = new SceneState
            {
                Scene = "Test_Movement",
                Location = "Test grounds",
                Camera = new CameraState { X = 0, Y = 10, Z = 0, Zoom = 12 },
                Positions = party.Members.Select((m, i) => new PositionState { BuildId = m.Build.Id, X = i, Y = 0, Z = 0, Yaw = 0 }).ToList(),
            };
            return SaveWriter.Write(party, new LootPile(), header, scene, "0.1.0-test");
        }

        [Test]
        public void TheChosenBodyAndTint_SurviveSaveAndLoad()
        {
            var build = Registry.Get<BuildData>("build.quickstart-rogue").Clone();
            build.Appearance.Body = "body.model.elf-scribe";
            build.Appearance.ClothingTint = "plum";
            var party = new PartyState(Registry);
            party.Add(build);

            var first = Save(party);
            var loaded = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(first)), Registry);
            var second = Save(loaded.Party);

            Assert.IsEmpty(loaded.Missing);
            Assert.AreEqual("body.model.elf-scribe", loaded.Party.Members[0].Build.Appearance.Body);
            Assert.AreEqual("plum", loaded.Party.Members[0].Build.Appearance.ClothingTint);
            Assert.IsTrue(JToken.DeepEquals(first, second), "the second save differs");
        }

        [Test]
        public void ASaveFromBeforeBb5_Loads_WithItsStandInBodies()
        {
            var loaded = SaveReader.Read(SaveFormat.Parse(File.ReadAllText(V1FixturePath)), Registry);

            Assert.IsEmpty(loaded.Missing);
            Assert.AreEqual(4, loaded.Party.Members.Count);
            foreach (var member in loaded.Party.Members)
            {
                Assert.IsFalse(HeroBodies.IsModel(member.Build.Appearance?.Body), member.Name);
                Assert.IsNull(member.Build.Appearance?.ClothingTint, member.Name);
            }
        }

        [Test]
        public void ABodyFile_WithABadModelOrTint_IsReported()
        {
            var body = new HeroBodyData { Id = "body.carter", Model = "Not A Slug", AncestryId = "ancestry.human" };
            body.Tints.Add(new HeroBodyTintData { Id = "blue", Name = "Blue", Color = "blue" });
            body.Tints.Add(new HeroBodyTintData { Id = "blue", Name = "Blue again", Color = "#3F5F8C" });

            var problems = string.Join("\n", body.CheckFields());

            StringAssert.Contains("starts with", problems);
            StringAssert.Contains("model", problems);
            StringAssert.Contains("not a #RRGGBB color", problems);
            StringAssert.Contains("more than once", problems);
        }
    }
}
