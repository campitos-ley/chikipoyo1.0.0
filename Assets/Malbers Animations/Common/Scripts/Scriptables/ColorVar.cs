// Last Change: 12/6/2026 6:30pm
using UnityEngine;

namespace MalbersAnimations.Scriptables
{
    ///<summary>  Float Scriptable Variable. Based on the Talk - Game Architecture with Scriptable Objects by Ryan Hipple </summary>
    [CreateAssetMenu(menuName = "Malbers Animations/Variables/Color", order = 2000)]
    public class ColorVar : ScriptableVar
    {
        /// <summary>The current value </summary>
        [SerializeField] private Color value = Color.white;

        /// <summary>Value of the Float Scriptable variable</summary>
        public virtual Color Value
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

        public virtual void SetValue(ColorVar var) => Value = var.Value;

        public static implicit operator Color(ColorVar reference) => reference.Value;

        /// <summary>Color values can be stored as text.</summary>
        public override bool CanSerialize => true;

        /// <summary>Writes the stored value as JSON, which keeps HDR channels intact and is culture invariant.</summary>
        public override string GetSerializedValue() => JsonUtility.ToJson(value);

        /// <summary>Restores the value from JSON; assigns through [Value] so listeners are notified.</summary>
        public override bool SetSerializedValue(string data)
        {
            if (!TryFromJson<Color>(data, out var result)) return false;
            Value = result;
            return true;
        }
    }

    [System.Serializable]
    public class ColorReference : ReferenceVar
    {  
        public Color ConstantValue = Color.white;
        public ColorVar Variable;

        public ColorReference()
        {
            UseConstant = true;
            ConstantValue = Color.white;
        }

        public ColorReference(bool variable = false)
        {
            UseConstant = !variable;

            if (!variable)
            {
                ConstantValue = Color.white;
            }
            else
            {
                Variable = ScriptableObject.CreateInstance<ColorVar>();
                Variable.Value = Color.white;
            }
        }

        public ColorReference(Color value) => Value = value;

        public Color Value
        {
            get => UseMember ? Member.GetColor(ConstantValue) : //MWC — Use Reference mode reads the member; ConstantValue is the fallback
                m_LocalOverride ? m_Override : IsInstance(Variable != null) ? ReadInstance() :
                UseConstant || Variable == null ? ConstantValue : Variable.Value;
            set
            {
                if (BlockedByMember()) return; //MWC — read-only while using a member reference

                if (WritesInstance(Variable != null)) { m_Override = value; m_LocalOverride = true; return; } // MWC — Global Instance (or a SetLocal copy): writes stay on this reference

                if (UseConstant || Variable == null) // MWC — a Global with no variable assigned threw a NullReference; fall back to the constant
                    ConstantValue = value;
                else
                    Variable.Value = value;
            }
        }

        /// <summary>Runtime copy used by Global Instance (and SetLocal) instead of the Global variable</summary>
        [System.NonSerialized] private Color m_Override;

        /// <summary>Writes this reference only: the constant when local, otherwise a runtime copy that leaves the Global variable untouched</summary>
        public void SetLocal(Color value)
        {
            if (BlockedByMember()) return;
            if (WritesOverride(Variable != null)) { m_Override = value; m_LocalOverride = true; }
            else ConstantValue = value;
        }

        /// <summary>Reset for this reference: a constant takes the given value, a Global variable is read again</summary>
        public void ResetLocal(Color constantValue)
        {
            if (UseConstant || Variable == null) ConstantValue = constantValue;
            ClearOverride();
        }

        /// <summary>Copies the Global variable into the runtime copy and returns it (first read of a Global Instance)</summary>
        private Color ReadInstance() { m_Override = Variable.Value; m_LocalOverride = true; return m_Override; }

        /// <summary>Global Instance: copies the current Global value into this reference, dropping its local changes</summary>
        public void ReadGlobalInstance() { if (Variable != null && (m_LocalOverride || IsInstance(true))) ReadInstance(); }

        /// <summary>Global Instance: writes this reference's value to the Global variable, so every Global user sees it</summary>
        public void WriteGlobalInstance() { if (Variable != null && m_LocalOverride) Variable.Value = m_Override; }

        #region Operators
        public static implicit operator Color(ColorReference reference) => reference.Value;
        #endregion
    }

#if UNITY_EDITOR
    [UnityEditor.CanEditMultipleObjects, UnityEditor.CustomEditor(typeof(ColorVar))]
    public class ColorVarEditor : VariableEditor
    {
        public override void OnInspectorGUI() { PaintInspectorGUI("Color Variable"); }
    }
#endif


}