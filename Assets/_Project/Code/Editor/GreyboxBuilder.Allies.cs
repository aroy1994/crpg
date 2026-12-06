using System;
using System.Collections.Generic;
using Crpg.Game.Combat;
using Crpg.Unity.Combat;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// B-1: a small test field where a Grey Company veteran fights beside the party against a Hollow Banner thug and cutthroat
    /// (encounter.test-grey-company-ally). Not in the Build Settings: tests open it by path.
    /// Batch mode: -executeMethod Crpg.Editor.GreyboxBuilder.BuildAllyTestFromCommandLine
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string AllyTestScene = "Test_Allies";
        public const string AllyTestEncounter = "encounter.test-grey-company-ally";
        public const string AllyTestSpawn = "allies.start";

        [MenuItem("CRPG/Build Ally Test Scene")]
        public static void BuildAllyTest()
        {
            EnsureFolder(AssetFolder);
            EnsureFolder(AssetFolder + "/Materials");
            var scene = StartScene(AllyTestScene);
            SetLighting(new Color(1f, 0.93f, 0.8f), 1.1f, new Vector3(45f, -30f, 0f),
                new Color(0.45f, 0.5f, 0.58f), new Color(0.36f, 0.36f, 0.34f), new Color(0.2f, 0.19f, 0.18f));
            var env = Root("Environment");
            var field = new Rect(-12f, -12f, 24f, 24f);
            Floor(env, "Field", field, Mat("Test Field", new Color(0.33f, 0.38f, 0.28f)));
            WallsAround(env, new List<Rect> { field }, Mat("Test Field Wall", new Color(0.4f, 0.38f, 0.35f)));
            var areas = Root("Areas");
            Area(areas, "area.test-grounds", Vector3.zero, Vector3.zero);
            var spawns = Root("Spawn Points");
            var start = Spawn(spawns, AllyTestSpawn, new Vector3(0f, 0f, -9f), 0f);

            // The veteran waits near the thugs; the fight starts when the thugs see the party or the party attacks.
            var marker = Encounter(AllyTestEncounter, new Vector3(0f, 0f, 6f), false,
                "creature.hollow-banner-thug", "creature.hollow-banner-cutthroat", "creature.grey-company-veteran");
            foreach (var view in marker.GetComponentsInChildren<CombatantView>())
            {
                if (view.ContentId == "creature.grey-company-veteran")
                {
                    view.transform.position = new Vector3(2.5f, 0f, -4f);
                    var data = new SerializedObject(view);
                    data.FindProperty("side").enumValueIndex = (int)CombatSide.Allies;
                    data.FindProperty("color").colorValue = new Color(0.4f, 0.42f, 0.46f);
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            FinishScene(scene, AllyTestScene, env, new Rect(-14f, -14f, 28f, 28f), start);
        }

        public static void BuildAllyTestFromCommandLine()
        {
            try
            {
                BuildAllyTest();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
