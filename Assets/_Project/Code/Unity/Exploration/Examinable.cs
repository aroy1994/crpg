using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.Exploration
{
    /// <summary>
    /// DD-6: a key object with an examine line (Data/Examines). Right-clicking it shows the line in the hint box. The
    /// lines are bound to their objects by name when the scene starts, so writing a line needs no scene change.
    /// </summary>
    public sealed class Examinable : MonoBehaviour
    {
        public string LineId { get; private set; }

        public string DisplayName { get; private set; }

        public string Text { get; private set; }

        /// <summary>What the hint box shows.</summary>
        public string Line => (string.IsNullOrEmpty(DisplayName) ? Text : DisplayName + ": " + Text) + BoardLine();

        /// <summary>GG-5: a live board (the assayer's silver price), or null.</summary>
        public string Board { get; private set; }

        private string BoardLine()
        {
            var party = Crpg.Unity.Session.GameSession.PartyForScene();
            if (Board != "silver" || party == null)
            {
                return string.Empty;
            }

            var price = Crpg.Game.Trade.Economy.SilverPrice(party, Crpg.Game.Trade.Economy.Settings(Crpg.Unity.Content.ContentSource.Registry));
            return $" The board reads {Crpg.Game.Inventory.Purse.Format(price)} a pound for good ore.";
        }

        /// <summary>Hangs every examine line for this scene on its object. Returns the ids it couldn't place.</summary>
        public static List<string> BindAll(ContentRegistry registry)
        {
            var missing = new List<string>();
            if (registry == null)
            {
                return missing;
            }

            var scene = SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            foreach (var line in registry.OfType<ExamineSetData>().Where(s => s.Scene == scene.name).SelectMany(s => s.Lines))
            {
                var target = Find(roots, line.Target);
                if (target == null)
                {
                    missing.Add(line.Id);
                    continue;
                }

                var examinable = target.GetComponent<Examinable>() ?? target.AddComponent<Examinable>();
                examinable.LineId = line.Id;
                examinable.DisplayName = line.Name;
                examinable.Text = line.Text;
                examinable.Board = line.Board;
                if (target.GetComponentInChildren<Collider>() == null)
                {
                    // Something to right-click: a box around what can be seen.
                    var renderers = target.GetComponentsInChildren<Renderer>();
                    if (renderers.Length > 0)
                    {
                        var bounds = renderers[0].bounds;
                        foreach (var r in renderers.Skip(1))
                        {
                            bounds.Encapsulate(r.bounds);
                        }

                        var box = target.AddComponent<BoxCollider>();
                        box.isTrigger = true; // only for the pointer: a prop that never blocked the way still doesn't
                        box.center = target.transform.InverseTransformPoint(bounds.center);
                        var size = target.transform.InverseTransformVector(bounds.size);
                        box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
                    }
                }
            }

            return missing;
        }

        /// <summary>The first object with this name, or the "Parent/Child" path.</summary>
        private static GameObject Find(IEnumerable<GameObject> roots, string target)
        {
            if (string.IsNullOrEmpty(target))
            {
                return null;
            }

            var parts = target.Split('/');
            foreach (var root in roots)
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != parts[parts.Length - 1])
                    {
                        continue;
                    }

                    if (parts.Length == 1 || (t.parent != null && t.parent.name == parts[parts.Length - 2]))
                    {
                        return t.gameObject;
                    }
                }
            }

            return null;
        }
    }
}
