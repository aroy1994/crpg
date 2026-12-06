using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;

namespace Crpg.Rules.Afflictions
{
    /// <summary>One case of an affliction on a creature: where it's at and how long it has run.</summary>
    public sealed class AfflictionState
    {
        public AfflictionState(AfflictionDefinition definition, int? dc = null)
        {
            Definition = definition;
            Dc = dc ?? definition.Dc;
        }

        public AfflictionDefinition Definition { get; }

        /// <summary>The DC of its saves: the affliction's own, or the caster's spell DC for a spell's affliction.</summary>
        public int Dc { get; }

        /// <summary>The current stage (0 while the onset is still running).</summary>
        public int Stage { get; internal set; }

        /// <summary>The stage it starts at when the onset runs out.</summary>
        public int StageAfterOnset { get; internal set; }

        public long OnsetRemainingSeconds { get; internal set; }

        /// <summary>Time since the onset ended (from exposure when there's no onset), for the maximum duration.</summary>
        public long ElapsedSeconds { get; internal set; }

        public long SecondsInStage { get; internal set; }

        /// <summary>How long the current stage lasts (rolled when it began if its interval has dice).</summary>
        public long StageLengthSeconds { get; internal set; }

        /// <summary>Successful saves in a row (virulent afflictions need two to drop a stage).</summary>
        public int SuccessesInARow { get; internal set; }

        /// <summary>Cleanse affliction's stage reduction has been used on this case (only once per case).</summary>
        public bool Cleansed { get; set; }

        /// <summary>The stage conditions this affliction put on the creature, taken off again when the stage changes.</summary>
        internal List<StageCondition> Applied { get; } = new List<StageCondition>();

        public bool InOnset => Stage == 0;

        /// <summary>Puts a saved case back exactly as it was (conditions it applied are already on the creature).</summary>
        public static AfflictionState Restore(AfflictionDefinition definition, int dc, int stage, int stageAfterOnset, long onsetRemaining, long elapsed, long inStage, long stageLength, int successes, bool cleansed)
        {
            var state = new AfflictionState(definition, dc)
            {
                Stage = stage,
                StageAfterOnset = stageAfterOnset,
                OnsetRemainingSeconds = onsetRemaining,
                ElapsedSeconds = elapsed,
                SecondsInStage = inStage,
                StageLengthSeconds = stageLength,
                SuccessesInARow = successes,
                Cleansed = cleansed,
            };
            if (stage > 0)
            {
                state.Applied.AddRange(definition.Stage(stage).Conditions.Where(c => IsStageBound(c.ConditionId)));
            }

            return state;
        }

        /// <summary>
        /// Conditions with no ending of their own (clumsy, off-guard, fatigued...) last as long as the stage; the rest
        /// (frightened, drained, stunned) keep their normal duration (Player Core, Damage and Conditions).
        /// </summary>
        internal static bool IsStageBound(string conditionId)
        {
            var definition = ConditionCatalog.IsLoaded ? ConditionCatalog.Get(conditionId) : null;
            return definition == null || definition.Ending == ConditionEnding.Manual;
        }
    }

    /// <summary>
    /// The afflictions on one creature (Player Core, Afflictions): exposure and the initial save, onset, stages that
    /// change with a save at the end of each interval, the maximum duration, virulent afflictions, and repeated
    /// exposure to a poison raising its stage. Time moves on through <see cref="Advance"/>.
    /// </summary>
    public sealed class AfflictionSet
    {
        private readonly Creature _owner;
        private readonly List<AfflictionState> _cases = new List<AfflictionState>();

        public AfflictionSet(Creature owner)
        {
            _owner = owner;
        }

        public IReadOnlyList<AfflictionState> Active => _cases;

        public AfflictionState Find(string id) => _cases.FirstOrDefault(c => c.Definition.Id == id);

        /// <summary>
        /// Exposure: rolls the initial save and applies the result. Success or better: unaffected. Failure: stage 1,
        /// critical failure: stage 2 (after any onset). A poison that's already at work goes up 1 stage on a failure
        /// (2 on a critical failure) instead; another dose of a disease or curse does nothing. Returns a log line.
        /// </summary>
        public string Expose(AfflictionDefinition definition, IDiceRoller roller, int? dc = null)
        {
            if (Find(definition.Id) != null && definition.Kind != AfflictionKind.Poison)
            {
                return $"{_owner.Name} already has {definition.Name}.";
            }

            var target = dc ?? definition.Dc;
            var save = _owner.GetStatistic(definition.SaveId, _owner.AfflictionSaveModifiers?.Invoke(definition.Kind)).Roll(roller, target);
            return Afflict(definition, save.Degree, roller, $" (save {save.Total} vs DC {target})", dc);
        }

        /// <summary>Applies the result of an initial save rolled elsewhere (a spell's save is the initial save).</summary>
        public string Afflict(AfflictionDefinition definition, DegreeOfSuccess initialSave, IDiceRoller roller, string detail = "", int? dc = null)
        {
            if (initialSave.IsSuccess())
            {
                return $"{_owner.Name} resists {definition.Name}{detail}.";
            }

            var steps = initialSave == DegreeOfSuccess.CriticalFailure ? 2 : 1;
            var existing = Find(definition.Id);
            if (existing != null)
            {
                if (definition.Kind != AfflictionKind.Poison)
                {
                    return $"{_owner.Name} already has {definition.Name}.";
                }

                // Another dose: the stage rises without touching the maximum duration or the onset.
                if (existing.InOnset)
                {
                    existing.StageAfterOnset = Math.Min(definition.HighestStage, existing.StageAfterOnset + steps);
                    return $"{definition.Name} builds up in {_owner.Name}{detail}.";
                }

                Enter(existing, Math.Min(definition.HighestStage, existing.Stage + steps), roller);
                return $"{definition.Name} worsens in {_owner.Name}: stage {existing.Stage}{detail}.";
            }

            var state = new AfflictionState(definition, dc) { StageAfterOnset = Math.Min(definition.HighestStage, steps) };
            _cases.Add(state);
            if (definition.Onset.HasValue)
            {
                state.OnsetRemainingSeconds = Math.Max(1, definition.Onset.Value.Roll(roller));
                return $"{_owner.Name} is exposed to {definition.Name}{detail}; it takes hold in {definition.Onset.Value}.";
            }

            Enter(state, state.StageAfterOnset, roller);
            return $"{_owner.Name} is afflicted with {definition.Name}, stage {state.Stage}{detail}.";
        }

        /// <summary>Lets time pass: onsets run out, stages end with a save, cases reach their maximum duration. Returns what happened.</summary>
        public IReadOnlyList<string> Advance(long seconds, IDiceRoller roller)
        {
            var lines = new List<string>();
            foreach (var state in _cases.ToList())
            {
                var left = seconds;
                while (left > 0 && _cases.Contains(state) && !_owner.IsDead)
                {
                    left = Step(state, left, roller, lines);
                }
            }

            return lines;
        }

        /// <summary>Removes a case completely (cured), with the conditions its stage gave.</summary>
        public bool Cure(string id)
        {
            var state = Find(id);
            if (state == null)
            {
                return false;
            }

            End(state);
            return true;
        }

        /// <summary>Lowers the stage by 1 if it's past stage 1 (cleanse affliction; once per case). Returns false if it couldn't.</summary>
        public bool ReduceOnce(string id, IDiceRoller roller)
        {
            var state = Find(id);
            if (state == null || state.Cleansed || state.Stage <= 1)
            {
                return false;
            }

            state.Cleansed = true;
            Enter(state, state.Stage - 1, roller);
            return true;
        }

        /// <summary>Puts back a case from a save.</summary>
        public void Restore(AfflictionState state)
        {
            _cases.RemoveAll(c => c.Definition.Id == state.Definition.Id);
            _cases.Add(state);
        }

        private long Step(AfflictionState state, long seconds, IDiceRoller roller, List<string> lines)
        {
            var definition = state.Definition;
            var maxLeft = definition.MaximumDuration.HasValue ? definition.MaximumDuration.Value.MaxSeconds - state.ElapsedSeconds : long.MaxValue;
            if (state.InOnset)
            {
                // The maximum duration only starts counting once the onset is over (arsenic: onset 10 minutes, lasts 5).
                var onsetStep = Math.Min(seconds, state.OnsetRemainingSeconds);
                state.OnsetRemainingSeconds -= onsetStep;
                if (state.OnsetRemainingSeconds <= 0)
                {
                    Enter(state, state.StageAfterOnset, roller);
                    lines.Add($"{definition.Name} takes hold of {_owner.Name}: stage {state.Stage}.");
                }

                return seconds - onsetStep;
            }

            var step = Math.Min(seconds, Math.Min(state.StageLengthSeconds - state.SecondsInStage, maxLeft));
            state.SecondsInStage += step;
            state.ElapsedSeconds += step;
            if (ReachedMaximum(state))
            {
                lines.Add($"{definition.Name} runs its course in {_owner.Name}.");
                End(state);
                return 0;
            }

            if (state.SecondsInStage >= state.StageLengthSeconds)
            {
                lines.Add(Save(state, roller));
            }

            return seconds - step;
        }

        private bool ReachedMaximum(AfflictionState state)
        {
            var max = state.Definition.MaximumDuration;
            return max.HasValue && state.ElapsedSeconds >= max.Value.MaxSeconds;
        }

        /// <summary>The save at the end of a stage: success -1 (critical -2), failure +1 (critical +2), virulent rules apply.</summary>
        private string Save(AfflictionState state, IDiceRoller roller)
        {
            var definition = state.Definition;
            var check = _owner.GetStatistic(definition.SaveId, _owner.AfflictionSaveModifiers?.Invoke(definition.Kind)).Roll(roller, state.Dc);
            var stage = state.Stage;
            var fast = _owner.FastAfflictionRecovery && definition.Kind != AfflictionKind.Curse;
            switch (check.Degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    stage -= (definition.Virulent ? 1 : 2) + (fast ? 1 : 0);
                    state.SuccessesInARow = 0;
                    break;
                case DegreeOfSuccess.Success when fast:
                    // Fast Recovery: every success counts, even against a virulent affliction.
                    stage -= definition.Virulent ? 1 : 2;
                    state.SuccessesInARow = 0;
                    break;
                case DegreeOfSuccess.Success:
                    if (definition.Virulent && ++state.SuccessesInARow < 2)
                    {
                        break;
                    }

                    state.SuccessesInARow = 0;
                    stage -= 1;
                    break;
                case DegreeOfSuccess.Failure:
                    state.SuccessesInARow = 0;
                    stage += 1;
                    break;
                default:
                    state.SuccessesInARow = 0;
                    stage += 2;
                    break;
            }

            var roll = $"save {check.Total} vs DC {state.Dc}";
            if (stage < 1)
            {
                End(state);
                return $"{_owner.Name} shakes off {definition.Name} ({roll}).";
            }

            Enter(state, Math.Min(stage, definition.HighestStage), roller);
            return $"{definition.Name} on {_owner.Name}: stage {state.Stage} ({roll}).";
        }

        /// <summary>Reaching a stage: its damage happens now, its conditions start, the last stage's lasting ones end.</summary>
        private void Enter(AfflictionState state, int stage, IDiceRoller roller)
        {
            RemoveApplied(state);
            state.Stage = stage;
            state.SecondsInStage = 0;
            var data = state.Definition.Stage(stage);
            state.StageLengthSeconds = Math.Max(1, data.Interval.Roll(roller));
            if (data.Dead)
            {
                _owner.Die();
                return;
            }

            if (data.Damage != null)
            {
                _owner.TakeDamage(new DamageRoll(data.Damage, data.DamageType ?? DamageTypes.Poison).Roll(roller));
            }

            foreach (var condition in data.Conditions)
            {
                _owner.Conditions.Add(condition.ConditionId, Math.Max(1, condition.Value));
                if (AfflictionState.IsStageBound(condition.ConditionId))
                {
                    state.Applied.Add(condition);
                }
            }
        }

        private void End(AfflictionState state)
        {
            RemoveApplied(state);
            _cases.Remove(state);
        }

        /// <summary>Takes off the conditions this case's stage gave, unless something else raised them since.</summary>
        private void RemoveApplied(AfflictionState state)
        {
            foreach (var condition in state.Applied)
            {
                if (_owner.Conditions.Has(condition.ConditionId) && _owner.Conditions.ValueOf(condition.ConditionId) <= Math.Max(1, condition.Value))
                {
                    _owner.Conditions.Remove(condition.ConditionId);
                }
            }

            state.Applied.Clear();
        }
    }
}
