using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// Clips we make from the owner's Mixamo clips instead of downloading more (docs/art/meshy-pipeline.md):
    ///  - Kneel_StandUp: Kneel_Down played backwards (kneeling to standing);
    ///  - Attack_GreatSwordSlash_InPlace: the great sword slash with its 3.2 m of forward travel removed.
    /// They are written next to the sources in Assets/ThirdParty/Animations/Mixamo/ (git-ignored), because a clip made
    /// from Mixamo data may not be shared any more than the downloads themselves. Rebuilt when missing or older than
    /// their source, so a fresh machine gets them on the first build.
    /// </summary>
    public static class MixamoClipVariants
    {
        public const string StandUp = "Kneel_StandUp";
        public const string GreatSwordInPlace = "Attack_GreatSwordSlash_InPlace";

        public static string PathOf(string name) => $"{MixamoAnimationImporter.Folder}{name}.anim";

        public static void MakeAll()
        {
            Make("Kneel_Down", StandUp, reverse: true, inPlace: false);
            Make("Attack_GreatSwordSlash", GreatSwordInPlace, reverse: false, inPlace: true);
        }

        public static AnimationClip Load(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>(PathOf(name));

        private static void Make(string sourceName, string name, bool reverse, bool inPlace)
        {
            var sourcePath = $"{MixamoAnimationImporter.Folder}{sourceName}.fbx";
            if (!File.Exists(sourcePath))
            {
                Debug.LogWarning($"MIXAMO {name}: can't make it, {sourcePath} is missing.");
                return;
            }

            var path = PathOf(name);
            if (File.Exists(path) && File.GetLastWriteTimeUtc(path) > File.GetLastWriteTimeUtc(sourcePath))
            {
                return;
            }

            var source = MeshyCharacterBuilder.MixamoClip(sourceName);
            var clip = new AnimationClip { name = name, frameRate = source.frameRate };
            var length = source.length;
            var flattened = 0;
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                var curve = AnimationUtility.GetEditorCurve(source, binding);
                if (reverse)
                {
                    curve = Reversed(curve, length);
                }

                // Humanoid body position is RootT.x/y/z; flattening x and z keeps the motion but not the travel.
                if (inPlace && (binding.propertyName == "RootT.x" || binding.propertyName == "RootT.z"))
                {
                    var start = curve.Evaluate(0f);
                    curve = new AnimationCurve(new Keyframe(0f, start), new Keyframe(length, start));
                    flattened++;
                }

                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }

            var settings = AnimationUtility.GetAnimationClipSettings(source);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            if (File.Exists(path))
            {
                AssetDatabase.DeleteAsset(path);
            }

            AssetDatabase.CreateAsset(clip, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"MIXAMO made {name} from {sourceName} ({length:0.00} s{(reverse ? ", reversed" : string.Empty)}{(inPlace ? $", in place: {flattened} root curves flattened" : string.Empty)})");
            if (inPlace && flattened != 2)
            {
                Debug.LogWarning($"MIXAMO {name}: expected RootT.x and RootT.z curves, found {flattened}; it may still travel.");
            }
        }

        private static AnimationCurve Reversed(AnimationCurve curve, float length)
        {
            var keys = curve.keys
                .Select(k => new Keyframe(length - k.time, k.value, -k.outTangent, -k.inTangent, k.outWeight, k.inWeight) { weightedMode = k.weightedMode })
                .OrderBy(k => k.time)
                .ToArray();
            return new AnimationCurve(keys) { preWrapMode = curve.postWrapMode, postWrapMode = curve.preWrapMode };
        }
    }
}
