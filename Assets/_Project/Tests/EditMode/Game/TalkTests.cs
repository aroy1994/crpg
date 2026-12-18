using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-3: conversations with depth. Every townsperson has Ask-about topics (thirty with four to eight); topics unlock
    /// with the story and with the person's regard, and some close once heard; opinions follow memory and companions;
    /// rumours wait for the story; the twenty favours are errands whose Yarn starts and settles them; what was heard
    /// survives a save.
    /// </summary>
    public class TalkTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static TalkSettingsData Talk => Crpg.Game.World.Talk.Settings(Registry);

        private static PeopleSettingsData People => Week.Settings(Registry);

        private static TopicSetData SetOf(string person) => Crpg.Game.World.Talk.SetFor(Registry, "person." + person);

        private static PersonData Person(string slug) => Registry.Get<PersonData>("person." + slug);

        private static bool Open(PartyState party, string person, string topicId)
        {
            var set = SetOf(person);
            return Crpg.Game.World.Talk.IsOpen(set, set.Topic(topicId), Person(person), party, Talk, People);
        }

        [Test]
        public void TalkSettings_AreSound_AndEveryUnlockFlagIsDeclared()
        {
            Assert.That(Talk.Check(), Is.Empty);
            foreach (var flag in Talk.Unlocks.SelectMany(u => u.AnyFlags).Concat(Talk.Rumours.Where(r => r.After != null).Select(r => r.After)))
            {
                Assert.That(Registry.TryGet<FlagData>(flag, out _), Is.True, flag);
            }

            Assert.That(Talk.Rumours.Count, Is.GreaterThanOrEqualTo(10));
            Assert.That(People.Memory("mem.pip-coombs.lucky-stone-kind")?.Warmth, Is.EqualTo(2), "favour memories warm by their ending");
        }

        [Test]
        public void EveryTownsperson_HasTopics_AndThirtyHaveFourToEight()
        {
            var sets = Registry.OfType<TopicSetData>().ToList();
            var tags = Talk.Unlocks.Select(u => u.Tag).ToList();
            foreach (var set in sets)
            {
                Assert.That(set.CheckFields(), Is.Empty, set.Id);
                Assert.That(Registry.Contains(set.Person), Is.True, set.Id);
                foreach (var topic in set.Topics)
                {
                    Assert.That(tags, Is.SupersetOf(topic.Unlock), topic.Id);
                    foreach (var line in topic.Lines)
                    {
                        Assert.That(line, Does.Not.Contain("Vigil").And.Not.Contain("ward stone"), topic.Id + ": townsfolk words only");
                    }

                    if (topic.Sets != null)
                    {
                        Assert.That(Registry.TryGet<FlagData>(topic.Sets, out _), Is.True, topic.Id + " sets " + topic.Sets);
                    }

                    if (topic.Leads != null)
                    {
                        Assert.That(Registry.TryGet<QuestData>(topic.Leads, out _), Is.True, topic.Id + " leads to " + topic.Leads);
                    }
                }

                foreach (var flag in set.Requires)
                {
                    Assert.That(Registry.TryGet<FlagData>(flag, out _), Is.True, set.Id + " requires " + flag);
                }
            }

            var full = sets.Where(s => s.Topics.Count(t => !t.Rumours) >= 4).ToList();
            Assert.That(full.Count, Is.GreaterThanOrEqualTo(30), "about thirty people with four to eight topics");
            // FF-13: topics only one kind of character gets (a miner, a dwarf) don't crowd anyone's menu.
            Assert.That(full.All(s => s.Topics.Count(t => string.IsNullOrEmpty(t.Identity)) <= 8), Is.True);

            var townsfolk = Registry.OfType<PersonData>().Where(p => p.Scene == "Silverdell").ToList();
            var without = townsfolk.Where(p => sets.All(s => s.Person != p.Id)).Select(p => p.Id).ToList();
            Assert.That(without.Count, Is.LessThanOrEqualTo(16), "only companions and story visitors have no Ask-about: " + string.Join(", ", without));
            Assert.That(without, Does.Not.Contain("person.hester-coombs").And.Not.Contain("person.pip-coombs").And.Not.Contain("person.wat-cobb"));
        }

        [Test]
        public void TopicsUnlock_WithTheStory_AndWithRegard_AndSomeCloseOnceHeard()
        {
            var party = new PartyState(Registry);
            Assert.That(Open(party, "father-tobin", "topic.tobin.blast"), Is.True, "open from the first meeting");
            Assert.That(Open(party, "father-tobin", "topic.tobin.rook"), Is.False, "Rook hasn't come yet");
            party.Flags.Set("flag.rook-arrived", true);
            Assert.That(Open(party, "father-tobin", "topic.tobin.rook"), Is.True);

            // Lady Thorne speaks of her son only to a friend, and only once.
            Assert.That(Open(party, "elinor-thorne", "topic.thorne.rowan"), Is.False);
            foreach (var id in new[] { "topic.thorne.blast", "topic.thorne.dead", "topic.thorne.silver" })
            {
                party.People.Hear(id);
            }

            Assert.That(Open(party, "elinor-thorne", "topic.thorne.rowan"), Is.True, "three talks make a friend");
            party.People.Hear("topic.thorne.rowan");
            Assert.That(Open(party, "elinor-thorne", "topic.thorne.rowan"), Is.False, "the topic closes");

            // Standing does it too.
            var other = new PartyState(Registry);
            Assert.That(Open(other, "ursel-gill", "topic.ursel.eastmarch"), Is.False);
            other.People.Remember("person.ursel-gill", "mem.ursel-gill.ursel-spear-kind");
            Assert.That(Open(other, "ursel-gill", "topic.ursel.eastmarch"), Is.True, "a kindness remembered makes a friend");

            // Dace talks only if he was brought up alive.
            Assert.That(Crpg.Game.World.Talk.Talks(SetOf("dace-hollin"), party), Is.False);
            party.Flags.Set("flag.m1-miner-saved", true);
            Assert.That(Crpg.Game.World.Talk.Talks(SetOf("dace-hollin"), party), Is.True);
        }

        [Test]
        public void Opinions_FollowMemory_TheStory_AndCompanions()
        {
            var settings = Talk;
            var party = new PartyState(Registry);
            var hester = Person("hester-coombs");
            Assert.That(Crpg.Game.World.Talk.Opinion(hester, party, settings, People, _ => false), Is.EqualTo(settings.Opinions.Last().Line));
            Assert.That(Crpg.Game.World.Talk.Opinion(hester, party, settings, People, c => c == "companion.tobias-underhill"), Does.Contain("Tobs"));

            party.People.Remember(hester.Id, "mem.hester-coombs.lucky-stone-kind");
            Assert.That(Crpg.Game.World.Talk.Opinion(hester, party, settings, People, _ => false), Does.Contain("kindness"));
            Assert.That(PeopleReactions.PriceFactor(hester, party, People), Is.LessThan(1));

            var selfish = new PartyState(Registry);
            selfish.People.Remember(hester.Id, "mem.hester-coombs.washing-stone-selfish");
            Assert.That(Crpg.Game.World.Talk.Opinion(hester, selfish, settings, People, _ => false), Does.Contain("last time"));

            var saviour = new PartyState(Registry);
            saviour.Flags.Set("flag.m1-miner-saved", true);
            Assert.That(Crpg.Game.World.Talk.Opinion(hester, saviour, settings, People, _ => false), Does.Contain("Dace"));
        }

        [Test]
        public void Rumours_WaitForTheStory()
        {
            var party = new PartyState(Registry);
            var told = Enumerable.Range(0, 50).Select(r => Crpg.Game.World.Talk.Rumour(party, Talk, r)).Distinct().ToList();
            Assert.That(told, Has.None.Contains("watchers"), "the watchers rumour only after the Breach");
            party.Flags.Set("flag.m6-entered", true);
            told = Enumerable.Range(0, 50).Select(r => Crpg.Game.World.Talk.Rumour(party, Talk, r)).Distinct().ToList();
            Assert.That(told, Has.Some.Contains("watchers"));
        }

        [Test]
        public void TwentyFavours_AreErrands_StartedAndSettledInTheirTalk()
        {
            var errands = Registry.OfType<QuestData>().Where(q => q.Category == QuestData.Errand).ToList();
            Assert.That(errands.Count, Is.EqualTo(20));
            var yarn = File.ReadAllText(Path.Combine("Assets", "_Project", "Dialogue", "Town", "AskAbout.yarn"));
            foreach (var errand in errands)
            {
                Assert.That(errand.CheckFields(), Is.Empty, errand.Id);
                var done = errand.Stages.Single().Objectives.Single().CompleteOnFlag;
                Assert.That(Registry.TryGet<FlagData>(done, out _), Is.True, errand.Id);
                Assert.That(yarn, Does.Contain($"<<quest_start {errand.Id}>>"), errand.Id + " starts");
                Assert.That(yarn, Does.Contain($"<<quest_complete {errand.Id}>>"), errand.Id + " ends");
                Assert.That(yarn, Does.Contain($"<<set_flag {done} true>>"), errand.Id + " sets its done flag");
                var slug = errand.Id.Replace("quest.favour-", string.Empty);
                Assert.That(yarn, Does.Contain($"-kind>>").And.Contain(slug + "-kind"), errand.Id + " has a kind ending");
            }

            // Every item and flag the favours use exists.
            foreach (var id in System.Text.RegularExpressions.Regex.Matches(yarn, @"<<(?:give_item|set_flag|inc_flag) ([a-z0-9.\-]+)").Select(m => m.Groups[1].Value).Distinct())
            {
                Assert.That(Registry.Contains(id), Is.True, id);
            }
        }

        [Test]
        public void WhatWasHeard_SurvivesASave()
        {
            var memory = new PeopleMemory();
            memory.Hear("topic.hester.jory");
            var copy = new PeopleMemory();
            copy.Import(memory.Export());
            Assert.That(copy.HasHeard("topic.hester.jory"), Is.True);
            copy.Import(new PeopleMemoryState { Heard = null });
            Assert.That(copy.HasHeard("topic.hester.jory"), Is.False, "a save from before FF-3 has heard nothing");
        }
    }
}
