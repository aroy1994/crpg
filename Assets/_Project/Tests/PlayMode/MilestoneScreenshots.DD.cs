#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// Batch 12: pictures of any spot from the game camera, for the before/after and review rounds. The shot list is
    /// a text file (CRPG_SHOT_LIST, default Logs/ddshots.txt), one shot per line:
    /// <c>name | scene | spawn | x,z (or -) | hour | zoom | story (town or late) | folder (docs or logs)</c>.
    /// "docs" shots go to docs/screenshots, "logs" shots to Logs/dd (not committed). Lines starting with # are skipped.
    /// </summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator DD_ShotList()
        {
            var listPath = Environment.GetEnvironmentVariable("CRPG_SHOT_LIST");
            if (string.IsNullOrEmpty(listPath))
            {
                listPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "ddshots.txt"));
            }

            if (!File.Exists(listPath))
            {
                Assert.Ignore("No shot list at " + listPath);
            }

            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;
            DeveloperMode.Override = false;
            try
            {
                foreach (var raw in File.ReadAllLines(listPath))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#"))
                    {
                        continue;
                    }

                    var f = line.Split('|');
                    for (var i = 0; i < f.Length; i++)
                    {
                        f[i] = f[i].Trim();
                    }

                    var name = f[0];
                    var scene = f[1];
                    var spawn = f[2];
                    var hour = int.Parse(f[4], CultureInfo.InvariantCulture);
                    var zoom = float.Parse(f[5], CultureInfo.InvariantCulture);
                    var late = f.Length > 6 && f[6] == "late";
                    var folder = f.Length > 7 && f[7] == "docs" ? Folder : Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "dd"));

                    GameSession.Clear();
                    var party = late ? BreachStorySceneTests.IntoTheBreach() : MainQuestTownSceneTests.AfterTheOpening();
                    // Owner (2026-12-18): no stand-in figures in screenshots. The quick-start dwarf keeps its stand-in
                    // body in the game (BB-5); for the shot, the hero wears the dwarf miner's model.
                    if (party.MainCharacter.Build.Appearance != null && !Crpg.Game.Characters.HeroBodies.IsModel(party.MainCharacter.Build.Appearance.Body))
                    {
                        party.MainCharacter.Build.Appearance.Body = "body.model.dwarf-miner";
                    }

                    // FF-7: "day:<n>" moves the clock to that day (day 1 is 3 Leaffall) before the hour.
                    if (System.Array.Find(f.Length > 8 ? f[8].Split(new[] { '|', ',' }, System.StringSplitOptions.RemoveEmptyEntries) : new string[0], a => a.Trim().StartsWith("day:")) is string dayAt)
                    {
                        var toDay = int.Parse(dayAt.Trim().Substring(4), CultureInfo.InvariantCulture);
                        party.Clock.Advance(System.Math.Max(0, toDay - party.Clock.Day) * Crpg.Game.Party.PartyClock.MinutesPerDay);
                    }

                    party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, hour));
                    // Optional 9th field: comma-separated actions: "weather:rain", "alt", "open:<wo id>".
                    var actions = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(System.Linq.Enumerable.SelectMany(System.Linq.Enumerable.Skip(f, 8), field => field.Split(',')), a => a.Trim()));
                    var weather = actions.Find(a => a.StartsWith("weather:"));
                    party.WeatherOverride = weather == null ? (Crpg.Game.World.WeatherKind?)null : (Crpg.Game.World.WeatherKind)Enum.Parse(typeof(Crpg.Game.World.WeatherKind), weather.Substring(8), true);
                    // Optional 9th field "dev": the developer switch on (DD-10's placeholder animals).
                    DeveloperMode.Override = actions.Contains("dev");
                    // EE-1: "visit:<area id>" (repeatable) marks an area visited; the party's flags count too, as for an old save.
                    Crpg.Game.Travel.TravelPlanner.MarkVisitedFromFlags(party, party.Registry);
                    // FF-4: "set:<flag id>" (repeatable) sets a story flag first, e.g. to show the memorial's later stage.
                    foreach (var set in actions.FindAll(a => a.StartsWith("set:")))
                    {
                        party.Flags.Set(set.Substring(4), true);
                    }

                    // FF-11: "camp:<companion slug>" (repeatable): the companion joins and waits at camp (out in the valley).
                    foreach (var camp in actions.FindAll(a => a.StartsWith("camp:")))
                    {
                        var id = "companion." + camp.Substring(5);
                        party.JoinParty(id);
                        party.Swap(party.FindCompanion(id), null, true);
                    }

                    // FF-13: "pc:<id>" (repeatable): the hero is this ancestry, background, class or saint (dialogue reads the build's ids).
                    foreach (var pc in actions.FindAll(a => a.StartsWith("pc:")))
                    {
                        var id = pc.Substring(3);
                        var build = party.MainCharacter.Build;
                        if (id.StartsWith("ancestry.")) build.AncestryId = id;
                        if (id.StartsWith("background.")) build.BackgroundId = id;
                        if (id.StartsWith("class.")) build.ClassId = id;
                        if (id.StartsWith("saint.")) build.SaintId = id;
                    }

                    // FF-12: "join:<companion slug>" (repeatable): the companion is in the party.
                    foreach (var join in actions.FindAll(a => a.StartsWith("join:")))
                    {
                        party.JoinParty("companion." + join.Substring(5));
                    }

                    foreach (var visit in actions.FindAll(a => a.StartsWith("visit:")))
                    {
                        party.VisitedAreas.Add(visit.Substring(6));
                    }

                    yield return MainQuestTownSceneTests.Go(scene, spawn);
                    if (f[3] != "-")
                    {
                        var xz = f[3].Split(',');
                        var to = new Vector3(float.Parse(xz[0], CultureInfo.InvariantCulture), 0f, float.Parse(xz[1], CultureInfo.InvariantCulture));
                        // FF-0: the valley has hills; stand on the ground under the point.
                        // The lowest thing under the point is the ground (not a hedge's or a tree's top).
                        var hits = Physics.RaycastAll(to + (Vector3.up * 60f), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore);
                        if (hits.Length > 0)
                        {
                            to.y = System.Linq.Enumerable.Min(hits, h => h.point.y);
                        }

                        OpeningSceneTests.Warp(to);
                    }

                    // "home:<home id>" steps the party through that home's door, into its room.
                    if (actions.Find(a => a.StartsWith("home:")) is string homeId)
                    {
                        var door = System.Linq.Enumerable.First(Object.FindObjectsByType<Crpg.Unity.World.HomeDoor>(FindObjectsSortMode.None), d => !d.LeadsOut && d.HomeId == homeId.Substring(5));
                        OpeningSceneTests.Warp(door.Through.position);
                        yield return new WaitForSeconds(1f);
                    }

                    yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
                    var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
                    Assert.IsNotNull(rig, scene + " has the game camera");
                    rig.Distance = zoom;
                    // FF-1: "look:<x> <z>" (its own field) points the camera there (the party stands off, so the animals stay put).
                    if (actions.Find(a => a.StartsWith("look:")) is string lookAt)
                    {
                        var xz2 = lookAt.Substring(5).Split(new[] { ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
                        rig.SetFollowTarget(null);
                        rig.LookAt(new Vector3(float.Parse(xz2[0], CultureInfo.InvariantCulture), 0f, float.Parse(xz2[1], CultureInfo.InvariantCulture)));
                    }

                    yield return new WaitForSeconds(6f);
                    // FF-0: "overview" looks straight down on the whole Dell valley, every part of it drawn.
                    if (actions.Contains("overview"))
                    {
                        var streamer = Crpg.Unity.World.ValleyStreamer.Instance;
                        if (streamer != null)
                        {
                            streamer.enabled = false;
                            foreach (var section in streamer.Sections)
                            {
                                section.Show(true);
                            }
                        }

                        rig.enabled = false;
                        var view = rig.GetComponentInChildren<Camera>();
                        // Nothing fades for the party seen from above, and no haze over 300 m of height.
                        foreach (var fader in view.GetComponents<MonoBehaviour>())
                        {
                            if (fader.GetType().Name == "WallFader")
                            {
                                fader.enabled = false;
                            }
                        }

                        foreach (var fade in Crpg.Unity.World.Fadeable.All)
                        {
                            fade.TargetFade = 0f;
                            fade.StepTowardsTarget(1f);
                        }

                        // The area look keeps setting the fog each frame: switch it off, then the fog.
                        foreach (var look in Object.FindObjectsByType<Crpg.Unity.Art.AreaLookDirector>(FindObjectsSortMode.None))
                        {
                            look.enabled = false;
                        }

                        RenderSettings.fog = false;
                        view.orthographic = true;
                        view.orthographicSize = 88f;
                        view.farClipPlane = 800f;
                        view.transform.SetPositionAndRotation(new Vector3(-10f, 300f, -12.5f), Quaternion.Euler(90f, 0f, 0f));
                        yield return new WaitForSeconds(2f);
                    }

                    // Optional 9th field "alt": the Alt overlay is shown.
                    if (actions.Contains("alt"))
                    {
                        Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>().ForceHighlight = true;
                        yield return new WaitForSecondsRealtime(0.5f);
                    }

                    // Optional 9th field: "open:<wo id>" opens that world object's search window for the picture.
                    if (actions.Find(a => a.StartsWith("open:")) is string open)
                    {
                        var id = open.Substring(5);
                        var thing = System.Linq.Enumerable.FirstOrDefault(Object.FindObjectsByType<Crpg.Unity.Exploration.WorldObject>(FindObjectsSortMode.None), w => w.ObjectId == id);
                        Assert.IsNotNull(thing, id + " is in " + scene);
                        var box = thing.GetComponent<Crpg.Unity.Exploration.LockedContainer>();
                        if (box != null)
                        {
                            box.Lock.IsOpen = true;
                        }

                        Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>().OpenSearch(thing.Searchable);
                        yield return new WaitForSecondsRealtime(1f);
                    }

                    // EE-1: "travel" opens the travel map; "travel:<place id>" also lists that place; "ask:<area id>" shows the confirm.
                    if (actions.Exists(a => a == "travel" || a.StartsWith("travel:") || a.StartsWith("ask:")))
                    {
                        // A conversation the arrival started (Sir Garrick in the street) would close the map: end it first.
                        for (var i = 0; i < 10 && Crpg.Unity.Dialogue.DialogueController.IsAnyOpen; i++)
                        {
                            Crpg.Unity.Dialogue.DialogueController.Active.Runner.Stop();
                            yield return new WaitForSecondsRealtime(0.3f);
                        }

                        var map = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>().AreaMap;
                        map.OpenTravel();
                        yield return new WaitForSecondsRealtime(1f);
                        if (actions.Find(a => a.StartsWith("travel:")) is string place)
                        {
                            map.World.Travel.OpenList(place.Substring(7));
                        }

                        if (actions.Find(a => a.StartsWith("ask:")) is string ask)
                        {
                            map.World.Travel.Ask(ask.Substring(4));
                        }

                        yield return new WaitForSecondsRealtime(0.5f);
                    }

                    // FF-6: "touch:x z" uses the touchable thing nearest that point (sits the party, feeds the dog) and waits.
                    if (actions.Find(a => a.StartsWith("touch:")) is string touchAt)
                    {
                        var xz = touchAt.Substring(6).Split(' ');
                        var point = new Vector3(float.Parse(xz[0], System.Globalization.CultureInfo.InvariantCulture), 0f, float.Parse(xz[1], System.Globalization.CultureInfo.InvariantCulture));
                        Object.FindAnyObjectByType<Crpg.Unity.World.TouchDirector>()?.Install();
                        var nearest = System.Linq.Enumerable.FirstOrDefault(System.Linq.Enumerable.OrderBy(
                            System.Linq.Enumerable.Where(Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsSortMode.None), i => i.Kind == Crpg.Unity.World.InteractableKind.Touch),
                            i => Vector3.Distance(new Vector3(i.transform.position.x, 0f, i.transform.position.z), point)));
                        nearest?.GetComponent<Crpg.Unity.World.ITouchable>()?.Use(Crpg.Unity.Session.GameSession.PartyForScene());
                        yield return new WaitForSecondsRealtime(6f);
                    }

                    // FF-3: "talk:<slug> [option words]" opens their Ask-about (and picks an option, stopping on the answer);
                    // "errands:<favour> ..." starts those favours and shows the journal's Errands tab.
                    // FF-8: "crowd" - the townsfolk nearest the party each say a passing line at once (bubbles in a crowd).
                    if (actions.Contains("crowd"))
                    {
                        var barks = Object.FindAnyObjectByType<Crpg.Unity.World.AmbientBarks>();
                        var lines = System.Linq.Enumerable.ToList(System.Linq.Enumerable.SelectMany(
                            System.Linq.Enumerable.Where(Crpg.Unity.Content.ContentSource.Registry.OfType<Crpg.Data.BarkData>(), b => string.IsNullOrEmpty(b.Companion) && b.Lines.Count > 0),
                            b => b.Lines));
                        var leaderAt = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>().Members[0].transform.position;
                        var folk = System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderBy(
                            System.Linq.Enumerable.Where(Object.FindObjectsByType<Animator>(FindObjectsSortMode.None), n => n.isActiveAndEnabled && n.isHuman && n.GetComponentInParent<Crpg.Unity.Movement.PartyMember>() == null && OnScreen(n.transform.position)),
                            n => Vector3.Distance(n.transform.position, leaderAt)), 4);
                        var k = 0;
                        foreach (var one in folk)
                        {
                            barks.Say(one.transform, lines[(k++ * 7) % lines.Count]);
                        }

                        yield return new WaitForSecondsRealtime(0.4f);
                    }

                    if (actions.Find(a => a.StartsWith("talk:")) is string talk)
                    {
                        var words = talk.Substring(5).Split(new[] { ' ' }, 2);
                        var controller = Object.FindAnyObjectByType<Crpg.Unity.Dialogue.DialogueController>();
                        if (words[0].StartsWith("Act_") || words[0].StartsWith("Comfort_") || words[0].StartsWith("Read_") || words[0].StartsWith("Touch_") || words[0].StartsWith("Found_"))
                        {
                            // FF-4: an activity spot's own node.
                            controller.StartConversation(words[0], string.Empty);
                        }
                        else
                        {
                            var person = Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.PersonData>("person." + words[0]);
                            var set = Crpg.Game.World.Talk.SetFor(Crpg.Unity.Content.ContentSource.Registry, person.Id);
                            controller.StartConversation(set.Node, person.FigureName);
                        }
                        var panel = Object.FindAnyObjectByType<Crpg.UI.Dialogue.DialoguePanel>();
                        for (var i = 0; i < 100 && !panel.IsWaitingOnOptions; i++)
                        {
                            if (panel.IsWaitingOnLine && words.Length > 1)
                            {
                                panel.Continue();
                            }

                            yield return null;
                        }

                        if (words.Length > 1 && words[1] != "menu")
                        {
                            var pick = System.Linq.Enumerable.ToList(panel.Options).FindIndex(o => o.Text.IndexOf(words[1], System.StringComparison.OrdinalIgnoreCase) >= 0);
                            panel.Choose(pick + 1);
                            for (var i = 0; i < 60 && !panel.IsWaitingOnLine; i++)
                            {
                                yield return null;
                            }

                            // Past the stage line to the answer itself.
                            if (panel.Speaker == null || panel.Speaker.Length == 0)
                            {
                                panel.Continue();
                                yield return new WaitForSecondsRealtime(0.2f);
                            }
                        }

                        // FF-8: long enough for the camera to ease in on the speaker.
                        yield return new WaitForSecondsRealtime(1.2f);
                    }

                    // FF-12: "rest" opens the camp scene (the party round the fire); "rest:talk" goes on to tonight's camp talk.
                    if (actions.Find(a => a == "rest" || a.StartsWith("rest:")) is string rest)
                    {
                        Object.FindAnyObjectByType<Crpg.UI.Exploration.ExplorationHud>().BeginRest();
                        var panel = Object.FindAnyObjectByType<Crpg.UI.Dialogue.DialoguePanel>();
                        for (var i = 0; i < 300; i++)
                        {
                            if (rest == "rest:talk" && panel.IsWaitingOnLine && !string.IsNullOrEmpty(panel.Speaker))
                            {
                                break;
                            }

                            if (panel.IsWaitingOnOptions)
                            {
                                if (rest != "rest:talk")
                                {
                                    break;
                                }

                                panel.Choose(1);
                            }
                            else if (panel.IsWaitingOnLine && rest == "rest:talk")
                            {
                                panel.Continue();
                            }

                            yield return null;
                        }

                        yield return new WaitForSecondsRealtime(1.2f);
                    }

                    if (actions.Find(a => a.StartsWith("errands:")) is string errandList)
                    {
                        foreach (var favour in errandList.Substring(8).Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
                        {
                            party.Quests.Start("quest.favour-" + favour);
                        }

                        var errandScreens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
                        errandScreens.Journal.ShowErrands();
                        errandScreens.OpenJournal(true);
                        yield return new WaitForSecondsRealtime(0.5f);
                    }

                    // EE-3: "people" opens the journal's People tab; "rain" forces rain on the townsfolk too.
                    if (actions.Contains("people"))
                    {
                        for (var i = 0; i < 10 && Crpg.Unity.Dialogue.DialogueController.IsAnyOpen; i++)
                        {
                            Crpg.Unity.Dialogue.DialogueController.Active.Runner.Stop();
                            yield return new WaitForSecondsRealtime(0.3f);
                        }

                        // FF-2: "meet:<slug> <slug>..." has the party already know those people.
                        if (actions.Find(a => a.StartsWith("meet:")) is string meet)
                        {
                            foreach (var slug in meet.Substring(5).Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
                            {
                                party.People.Meet("person." + slug);
                            }
                        }

                        var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
                        screens.Journal.ShowPeople();
                        screens.OpenJournal(true);
                        yield return new WaitForSecondsRealtime(0.5f);
                    }

                    yield return ShadersReady();
                    yield return Cc4Capture(folder, name, 85);
                    var shownScreens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
                    if (shownScreens != null)
                    {
                        shownScreens.ForceHighlight = false;
                    }
                }
            }
            finally
            {
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
                GameSession.Clear();
            }
        }

        /// <summary>FF-8: a point well inside the camera's view.</summary>
        private static bool OnScreen(Vector3 at)
        {
            var v = Camera.main.WorldToViewportPoint(at + Vector3.up);
            return v.z > 0f && v.x > 0.1f && v.x < 0.9f && v.y > 0.15f && v.y < 0.85f;
        }

        /// <summary>DD-2: the World tab at each of its four levels, for docs/screenshots.</summary>
        [UnityTest]
        public IEnumerator DD2_AtlasLevels()
        {
            try
            {
                GameSession.Clear();
                MainQuestTownSceneTests.AfterTheOpening();
                yield return MapSceneTests.Arrive(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
                var map = MapSceneTests.Screens.AreaMap;
                map.Open();
                map.ShowTab(true);
                for (var level = 0; level < map.World.Atlas.LevelCount; level++)
                {
                    map.World.GoTo(level);
                    yield return OpeningSceneTests.WaitFor(() => !map.World.Animating, "the zoom");
                    yield return new WaitForSecondsRealtime(0.5f);
                    yield return Cc4Capture(Folder, $"DD-2-{level + 1}", 85);
                }

                map.Close();
            }
            finally
            {
                GameSession.Clear();
            }
        }
    }
}

#endif
