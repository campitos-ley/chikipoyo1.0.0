// Last Change: 12/6/2026 10:43am
using System;
using System.Globalization; //MWC — invariant parsing/formatting for the text serialization API
using UnityEngine;

namespace MalbersAnimations.Scriptables
{
    ///<summary>  Float Scriptable Variable. Based on the Talk - Game Architecture with Scriptable Objects by Ryan Hipple  </summary>
    [CreateAssetMenu(menuName = "Malbers Animations/Variables/Float", order = 1000)]
    public class FloatVar : ScriptableVar
    {
        /// <summary>The current value</summary>
        [SerializeField] protected float value = 0;

        /// <summary> Invoked when the value changes</summary>
        public Action<float> OnValueChanged;

        /// <summary>Value of the Float Scriptable variable </summary>
        public virtual float Value
        {
            get => value;
            set
            {
                //  if (this.value != value)                                //If the value is different change it
                {
                    this.value = value;
                    OnValueChanged?.Invoke(value);         //If we are using OnChange event Invoked
#if UNITY_EDITOR
                    if (debug) Debug.Log($"<B>{name} -> [<color=red> {value:F3} </color>] </B>", this);
#endif
                }
            }
        }

        /// <summary>Set the Value using another FloatVar</summary>
        public virtual void SetValue(FloatVar var) => Value = var.Value;
        public virtual void SetValue(float var) => Value = var;

        /// <summary>Add or Remove the passed var value</summary>
        public virtual void Add(FloatVar var) => Value += var.Value;

        /// <summary>Add or Remove the passed var value</summary>
        public virtual void Add(float var) => Value += var;

        public virtual void Randomize01() => Value = UnityEngine.Random.Range(0f, 1f);

        public virtual void Randomize(FloatRangeVar range) => Value = range.Value;

        public static implicit operator float(FloatVar reference) => reference.Value;

        /// <summary>Float values can be stored as text.</summary>
        public override bool CanSerialize => true;

        /// <summary>Writes the stored value round-trip ("R") in the invariant culture, so a comma-decimal locale cannot corrupt it.</summary>
        public override string GetSerializedValue() => value.ToString("R", CultureInfo.InvariantCulture);

        /// <summary>Restores the value from an invariant-culture float; assigns through [Value] so listeners are notified.</summary>
        public override bool SetSerializedValue(string data)
        {
            if (!float.TryParse(data, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)) return false;
            Value = result;
            return true;
        }
    }

    [System.Serializable]
    public class FloatReference : ReferenceVar
    {
        public float ConstantValue;
        [RequiredField] public FloatVar Variable;

        public FloatReference() => Value = 0;

        public FloatReference(float value) => Value = value;

        public FloatReference(FloatVar value)
        {
            Variable = value;
            UseConstant = false;
        }

        public float Value
        {
            get => UseMember ? Member.GetFloat(ConstantValue) : //MWC — Use Reference mode reads the member; ConstantValue is the fallback
                m_LocalOverride ? m_Override : IsInstance(Variable != null) ? ReadInstance() :
                UseConstant || Variable == null ? ConstantValue : Variable.Value;
            set
            {
                if (BlockedByMember()) return; //MWC — read-only while using a member reference

                if (WritesInstance(Variable != null)) { m_Override = value; m_LocalOverride = true; return; } // MWC — Global Instance (or a SetLocal copy): writes stay on this reference

                Debug.Assert(UseConstant || !UseConstant && Variable != null, "Expected FloatVar object is not set when UseConstant is false!");

                if (UseConstant || Variable == null)
                    ConstantValue = value;
                else
                    Variable.Value = value;
            }
        }

        /// <summary>Runtime value used while this instance overrides its Global variable</summary>
        [System.NonSerialized] private float m_Override;

        /// <summary>Writes this instance only: the constant when local, otherwise a runtime override that leaves the Global variable untouched</summary>
        public void SetLocal(float value)
        {
            if (BlockedByMember()) return;
            if (WritesOverride(Variable != null)) { m_Override = value; m_LocalOverride = true; }
            else ConstantValue = value;
        }

        /// <summary>Reset for this instance: a constant takes the given value, a Global variable is read again</summary>
        public void ResetLocal(float constantValue)
        {
            if (UseConstant || Variable == null) ConstantValue = constantValue;
            ClearOverride();
        }

        /// <summary>Copies the Global variable into the runtime copy and returns it (first read of a Global Instance)</summary>
        private float ReadInstance() { m_Override = Variable.Value; m_LocalOverride = true; return m_Override; }

        /// <summary>Global Instance: copies the current Global value into this reference, dropping its local changes</summary>
        public void ReadGlobalInstance() { if (Variable != null && (m_LocalOverride || IsInstance(true))) ReadInstance(); }

        /// <summary>Global Instance: writes this reference's value to the Global variable, so every Global user sees it</summary>
        public void WriteGlobalInstance() { if (Variable != null && m_LocalOverride) Variable.Value = m_Override; }

        public static implicit operator float(FloatReference reference) => reference.Value;

        public static implicit operator FloatReference(float reference) => new(reference);

        public static implicit operator FloatReference(FloatVar reference) => new(reference);
    }

#if UNITY_EDITOR
    [UnityEditor.CanEditMultipleObjects, UnityEditor.CustomEditor(typeof(FloatVar))]
    public class FloatVarEditor : VariableEditor
    {
        public override void OnInspectorGUI() => PaintInspectorGUI("Float Variable");
    }
#endif
}