#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Unity.Art;
using Crpg.Unity.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>A-1 art look test screenshots (scene Art_LookTest, built by CRPG/Art/Build Art Look Test Scene).</summary>
    public partial class MilestoneScreenshots
    {
        private const string LookTestScenePath = "Assets/_Project/Scenes/Art_LookTest.unity";

        [UnityTest]
        public IEnumerator A1_ArtLookTest()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            // Compile shaders before drawing, or the first frames show Unity's cyan "still compiling" stand-in.
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(LookTestScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.5f);
            var director = Object.FindAnyObjectByType<LookTestDirector>();
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();

            // 1: the party walking into the mine chamber, real camera angle and zoom.
            director.GoTo(LookTestDirector.Preset.Dungeon);
            director.MoveParty(new Vector3(14.5f, 0f, 3f));
            yield return new WaitForSeconds(0.9f);
            rig.LookAt(new Vector3(14f, 0f, 3f));
            yield return Capture("A-1-1");
            yield return new WaitForSeconds(1.5f);

            // 4: the spell mid-cast (magic circle under Vance, bolt halfway to the dummy).
            director.StartCoroutine(director.Cast(holdMidFlight: true));
            yield return new WaitUntil(() => director.Casting);
            yield return new WaitForSeconds(1.25f);
            yield return Capture("A-1-4");

            // 2: the street at dusk, Hero and Wren talking.
            director.GoTo(LookTestDirector.Preset.TownDusk);
            director.Party[0].Talking = true;
            director.Party[1].Talking = true;
            yield return new WaitForSeconds(1.5f);
            rig.Distance = 20f;
            rig.LookAt(director.Party[0].transform.position + new Vector3(1.5f, 0f, 3f));
            yield return Capture("A-1-2");

            // 3: the four, close: the real camera at its closest zoom.
            director.SetTalking(false);
            rig.Distance = 8f;
            rig.LookAt(director.Party.Aggregate(Vector3.zero, (sum, m) => sum + m.transform.position) / 4f);
            yield return new WaitForSeconds(1f);
            yield return Capture("A-1-3");

            // 5 and 6: painted look before and after, from a close portrait camera at eye height.
            var portrait = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).First(c => c.name == "Portrait Camera");
            var center = director.Party.Aggregate(Vector3.zero, (sum, m) => sum + m.transform.position) / 4f;
            var facing = director.Party[0].transform.forward;
            var side = Vector3.Cross(Vector3.up, facing);
            var order = new[] { 2, 0, 1, 3 }; // Tobs, Hero, Wren, Vance in a row (Vance ends up on the left on screen)
            for (var i = 0; i < order.Length; i++)
            {
                var member = director.Party[order[i]];
                member.Agent.Warp(center + (side * ((i - 1.5f) * 1.05f)));
                member.transform.rotation = Quaternion.LookRotation(facing);
            }

            portrait.transform.position = center + (facing * 5.2f) + (Vector3.up * 1.4f);
            portrait.transform.LookAt(center + (Vector3.up * 0.9f));
            rig.GetComponentInChildren<Camera>().enabled = false;
            portrait.gameObject.SetActive(true);
            director.SetPainted(false);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("A-1-5");
            yield return new WaitForSeconds(0.1f);
            director.SetPainted(true);
            yield return new WaitForSeconds(0.3f);
            yield return Capture("A-1-6");
#if UNITY_EDITOR
            UnityEditor.ShaderUtil.allowAsyncCompilation = true;
#endif
        }
    }
}

#endif
