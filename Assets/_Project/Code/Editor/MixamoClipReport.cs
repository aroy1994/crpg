using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// Z-6: checks every Mixamo clip (Assets/ThirdParty/Animations/Mixamo/, not in git) and writes one line each to
    /// Logs/mixamo-clip-report.txt: Humanoid import, a valid avatar, the root baked into the pose (so the clip plays
    /// in place), and how far the body really travels inside the clip (the hips' path over the clip, measured by
    /// sampling it on its own skeleton). A clip that travels far looks like sliding when the game holds the figure
    /// still, so it needs an "In Place" download or a trimmed copy.
    /// </summary>
    public static class MixamoClipReport
    {
        public const string ReportPath = "Logs/mixamo-clip-report.txt";

        /// <summary>How far (m) the hips may wander inside a clip before it's flagged.</summary>
        public const float TravelLimit = 0.6f;

        [MenuItem("CRPG/Art/Check Mixamo Clips")]
        public static void Run()
        {
            var report = new StringBuilder();
            report.AppendLine("clip | humanoid | avatar | root baked | loops | length s | hips travel m (max from start) | end offset m | verdict");
            var folder = MixamoAnimationImporter.Folder.TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                report.AppendLine("The Mixamo folder isn't in this project.");
                File.WriteAllText(ReportPath, report.ToString());
                return;
            }

            var paths = AssetDatabase.FindAssets("t:AnimationClip", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p);
            foreach (var path in paths)
            {
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")))
                {
                    var settings = AnimationUtility.GetAnimationClipSettings(clip);
                    var humanoid = importer != null ? importer.animationType == ModelImporterAnimationType.Human : clip.isHumanMotion;
                    var avatarOk = importer == null || (avatar != null && avatar.isValid && avatar.isHuman);
                    var baked = settings.loopBlendPositionXZ && settings.loopBlendPositionY && settings.loopBlendOrientation;
                    Travel(path, clip, out var most, out var end);
                    var verdict = !humanoid ? "NOT HUMANOID" : !avatarOk ? "BAD AVATAR" : !baked ? "ROOT NOT BAKED" : most > TravelLimit ? "TRAVELS: needs an In Place copy" : "ok";
                    report.AppendLine($"{clip.name} ({Path.GetFileName(path)}) | {humanoid} | {(importer == null ? "n/a" : avatarOk.ToString())} | {baked} | {settings.loopTime} | {clip.length:0.00} | {most:0.00} | {end:0.00} | {verdict}");
                }
            }

            File.WriteAllText(ReportPath, report.ToString());
            Debug.Log("Mixamo clip report written to " + ReportPath + "\n" + report);
        }

        public static void RunFromCommandLine()
        {
            Run();
        }

        /// <summary>The hips' largest distance from where they start (flat, on the ground plane), and at the clip's end.</summary>
        private static void Travel(string path, AnimationClip clip, out float most, out float end)
        {
            most = 0f;
            end = 0f;

            // Generated variants (.anim) have no model of their own: sample them on the first Mixamo model.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null)
            {
                var any = AssetDatabase.FindAssets("t:Model", new[] { MixamoAnimationImporter.Folder.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
                model = any != null ? AssetDatabase.LoadAssetAtPath<GameObject>(any) : null;
            }

            if (model == null)
            {
                return;
            }

            var figure = Object.Instantiate(model);
            try
            {
                var animator = figure.GetComponent<Animator>();
                var hips = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
                if (hips == null)
                {
                    return;
                }

                clip.SampleAnimation(figure, 0f);
                var start = hips.position;
                const int steps = 40;
                for (var i = 1; i <= steps; i++)
                {
                    clip.SampleAnimation(figure, clip.length * i / steps);
                    var offset = hips.position - start;
                    offset.y = 0f;
                    most = Mathf.Max(most, offset.magnitude);
                    end = offset.magnitude;
                }
            }
            finally
            {
                Object.DestroyImmediate(figure);
            }
        }
    }
}
