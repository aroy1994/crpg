using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Rules.Encounters;
using Crpg.Unity.Content;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// 4-8 debug tool (CRPG → Encounter Budget): pick an encounter, a party level and size and a difficulty, and see the
    /// budget, the roster the planner builds and what it costs.
    /// </summary>
    public sealed class EncounterBudgetWindow : EditorWindow
    {
        private ContentRegistry _registry;
        private int _encounterIndex;
        private int _partyLevel = 1;
        private int _partySize = 4;
        private Difficulty _difficulty = Difficulty.Normal;
        private Vector2 _scroll;

        [MenuItem("CRPG/Encounter Budget")]
        public static void Open() => GetWindow<EncounterBudgetWindow>("Encounter Budget");

        private void OnGUI()
        {
            if (_registry == null || GUILayout.Button("Reload content"))
            {
                _registry = ContentLoader.LoadFolder(ContentSource.DataRoot).Registry;
            }

            var encounters = _registry.OfType<EncounterData>().OrderBy(e => e.Id).ToList();
            if (encounters.Count == 0)
            {
                EditorGUILayout.HelpBox("No encounter.* content.", MessageType.Info);
                return;
            }

            _encounterIndex = EditorGUILayout.Popup("Encounter", Mathf.Clamp(_encounterIndex, 0, encounters.Count - 1), encounters.Select(e => e.Id).ToArray());
            _partyLevel = EditorGUILayout.IntSlider("Party level", _partyLevel, 1, 20);
            _partySize = EditorGUILayout.IntSlider("Party size", _partySize, 1, 6);
            _difficulty = (Difficulty)EditorGUILayout.EnumPopup("Difficulty", _difficulty);

            var encounter = encounters[_encounterIndex];
            var plan = EncounterPlanner.Plan(encounter, _registry, _partyLevel, _partySize, _difficulty);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(encounter.Name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{encounter.LevelType}, levels {encounter.MinLevel}–{encounter.MaxLevel}, {encounter.Threat}{(encounter.Kind != null ? $" ({encounter.Kind})" : string.Empty)}");
            EditorGUILayout.LabelField($"Budget {plan.Budget} XP; roster costs {plan.Xp} XP at level {plan.BalancedForLevel} ({EncounterBudget.ThreatOf(plan.Xp, _partySize).ToString().ToLowerInvariant()})");
            if (plan.Warning != null)
            {
                EditorGUILayout.HelpBox(plan.Warning, MessageType.Warning);
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var creature in plan.Creatures)
            {
                var data = CreatureAdjuster.Adjusted(_registry.Get<CreatureData>(creature.CreatureId), creature.Final);
                var cost = creature.IsEnemy ? EncounterBudget.CreatureCost(plan.ExperienceLevel(creature, _registry), plan.BalancedForLevel) : 0;
                var tag = CreatureAdjuster.Tag(creature.Final); // Z-2: weak and elite are a tag, not part of the name
                EditorGUILayout.LabelField($"{data.Name}{(tag != null ? $" [{tag}]" : string.Empty)} (level {data.Level})", $"{(creature.IsEnemy ? $"{cost} XP" : creature.Side)} · AC {data.ArmorClass} · HP {data.HitPoints}{(creature.Removable ? " · removable" : string.Empty)}");
            }

            EditorGUILayout.EndScrollView();
        }
    }
}
