using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Crpg.Game.Dialogue;
using Yarn.Unity;

namespace Crpg.Unity.Dialogue
{
    /// <summary>
    /// Yarn's variable storage, kept in the party's <see cref="DialogueState"/> so it goes into the save file with
    /// everything else. Numbers come back from a save as doubles or longs; Yarn wants floats, so reads convert.
    /// </summary>
    public sealed class PartyVariableStorage : VariableStorageBehaviour
    {
        private DialogueState _state = new DialogueState();

        /// <summary>The state to read and write (the current party's).</summary>
        public DialogueState State
        {
            get => _state;
            set => _state = value ?? new DialogueState();
        }

        public override bool TryGetValue<T>(string variableName, [NotNullWhen(true)] out T result)
        {
            switch (GetVariableKind(variableName))
            {
                case Yarn.VariableKind.Stored:
                    if (_state.Variables.TryGetValue(variableName, out var stored) && TryConvert(stored, out result))
                    {
                        return true;
                    }

                    if (Program == null)
                    {
                        throw new InvalidOperationException($"Can't get the starting value of {variableName}: no Yarn program is set.");
                    }

                    return Program.TryGetInitialValue(variableName, out result);
                case Yarn.VariableKind.Smart:
                    if (SmartVariableEvaluator == null)
                    {
                        throw new InvalidOperationException($"Can't work out smart variable {variableName}: no evaluator is set.");
                    }

                    return SmartVariableEvaluator.TryGetSmartVariable(variableName, out result);
                default:
                    result = default;
                    return false;
            }
        }

        public override void SetValue(string variableName, string stringValue) => Store(variableName, stringValue);

        public override void SetValue(string variableName, float floatValue) => Store(variableName, floatValue);

        public override void SetValue(string variableName, bool boolValue) => Store(variableName, boolValue);

        public override void Clear() => _state.Variables.Clear();

        public override bool Contains(string variableName) => _state.Variables.ContainsKey(variableName);

        public override void SetAllVariables(Dictionary<string, float> floats, Dictionary<string, string> strings, Dictionary<string, bool> bools, bool clear = true)
        {
            if (clear)
            {
                Clear();
            }

            foreach (var pair in floats)
            {
                SetValue(pair.Key, pair.Value);
            }

            foreach (var pair in strings)
            {
                SetValue(pair.Key, pair.Value);
            }

            foreach (var pair in bools)
            {
                SetValue(pair.Key, pair.Value);
            }
        }

        public override (Dictionary<string, float> FloatVariables, Dictionary<string, string> StringVariables, Dictionary<string, bool> BoolVariables) GetAllVariables()
        {
            var floats = new Dictionary<string, float>();
            var strings = new Dictionary<string, string>();
            var bools = new Dictionary<string, bool>();
            foreach (var pair in _state.Variables)
            {
                switch (pair.Value)
                {
                    case bool b:
                        bools[pair.Key] = b;
                        break;
                    case string s:
                        strings[pair.Key] = s;
                        break;
                    case IConvertible number:
                        floats[pair.Key] = number.ToSingle(CultureInfo.InvariantCulture);
                        break;
                }
            }

            return (floats, strings, bools);
        }

        private void Store<T>(string name, T value)
        {
            _state.Variables[name] = value;
            NotifyVariableChanged(name, value);
        }

        private static bool TryConvert<T>(object value, out T result)
        {
            if (value is T typed)
            {
                result = typed;
                return true;
            }

            // A number read back from a save (double or long) asked for as a float, or anything asked for as text.
            if (value is IConvertible convertible && !(value is bool) && !(value is string) && (typeof(T) == typeof(float) || typeof(T) == typeof(double) || typeof(T) == typeof(int)))
            {
                result = (T)Convert.ChangeType(convertible, typeof(T), CultureInfo.InvariantCulture);
                return true;
            }

            result = default;
            return false;
        }
    }
}
