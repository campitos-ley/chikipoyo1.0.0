// Last Change: 12/6/2026 6:30pm
using System.Globalization; //MWC — invariant parsing/formatting for the text serialization API
using UnityEngine;

namespace MalbersAnimations.Scriptables
{
    ///<summary> Layer Scriptable Variable. Based on the Talk - Game Architecture with Scriptable Objects by Ryan Hipple</summary>
    [CreateAssetMenu(menuName = "Malbers Animations/Variables/Layer Mask", order = 2000)]
    public class LayerVar : ScriptableVar
    {
        /// <summary>The current value</summary>
        [SerializeField] private LayerMask value = 0;

        /// <summary>Value of the Layer Scriptable variable </summary>
        public virtual LayerMask Value
        {
            get => value;
            set
            {
                this.value = value;
#if UNITY_EDITOR
                if (debug) Debug.Log($"<B>{name} -> [<color=black> {value} </color>] </B>", this);
#endif
            }
        }

        public static implicit operator int(LayerVar reference) => reference.Value;

        /// <summary>Layer masks can be stored as text.</summary>
        public override bool CanSerialize => true;

        /// <summary>Writes the mask as an invariant-culture integer.</summary>
        public override string GetSerializedValue() => value.value.ToString(CultureInfo.InvariantCulture);

        /// <summary>Restores the mask from an invariant-culture integer; assigns through [Value] so the debug log runs.</summary>
        public override bool SetSerializedValue(string data)
        {
            if (!int.TryParse(data, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) return false;
            Value = result;
            return true;
        }
    }



    [System.Serializable]
    public class LayerReference : ReferenceVar
    { 
        public LayerMask ConstantValue = ~0;
        [RequiredField] public LayerVar Variable;

        public LayerReference() => Value = ~0;

        public LayerReference(LayerMask value)
        {
            UseConstant = true;
            Value = value;
        }

        /// <summary>Creates a reference that uses the given Global layer variable</summary>
        public LayerReference(LayerVar value)
        {
            UseConstant = false;
            Variable = value; // MWC — the variable was never assigned: the value went to ConstantValue while UseConstant was false
        }

        public LayerMask Value
        {
            get => m_LocalOverride ? m_Override : IsInstance(Variable != null) ? ReadInstance() : UseConstant || Variable == null ? ConstantValue : Variable.Value;
            set
            {
                if (WritesInstance(Variable != null)) { m_Override = value; m_LocalOverride = true; return; } // MWC — Global Instance (or a SetLocal copy): writes stay on this reference

                if (UseConstant || Variable == null)
                    ConstantValue = value;
                else
                    Variable.Value = value;
            }
        }

        /// <summary>Runtime value used while this instance overrides its Global variable</summary>
        [System.NonSerialized] private LayerMask m_Override;

        /// <summary>Writes this instance only: the constant when local, otherwise a runtime override that leaves the Global variable untouched</summary>
        public void SetLocal(LayerMask value)
        {
            if (WritesOverride(Variable != null)) { m_Override = value; m_LocalOverride = true; }
            else ConstantValue = value;
        }

        /// <summary>Reset for this instance: a constant takes the given value, a Global variable is read again</summary>
        public void ResetLocal(LayerMask constantValue)
        {
            if (UseConstant || Variable == null) ConstantValue = constantValue;
            ClearOverride();
        }

        /// <summary>Copies the Global variable into the runtime copy and returns it (first read of a Global Instance)</summary>
        private LayerMask ReadInstance() { m_Override = Variable.Value; m_LocalOverride = true; return m_Override; }

        /// <summary>Global Instance: copies the current Global value into this reference, dropping its local changes</summary>
        public void ReadGlobalInstance() { if (Variable != null && (m_LocalOverride || IsInstance(true))) ReadInstance(); }

        /// <summary>Global Instance: writes this reference's value to the Global variable, so every Global user sees it</summary>
        public void WriteGlobalInstance() { if (Variable != null && m_LocalOverride) Variable.Value = m_Override; }

        public static implicit operator int(LayerReference reference) => reference.Value;
        public static implicit operator LayerMask(LayerReference reference) => reference.Value;
    }

#if UNITY_EDITOR
    [UnityEditor.CanEditMultipleObjects, UnityEditor.CustomEditor(typeof(LayerVar))]
    public class LayerVarEditor : VariableEditor
    {
        public override void OnInspectorGUI() { PaintInspectorGUI("LayerMask Variable"); }
    }
#endif
}