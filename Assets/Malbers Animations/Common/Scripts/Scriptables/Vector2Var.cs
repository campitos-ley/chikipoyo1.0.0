// Last Change: 12/6/2026 6:30pm
using System;
using UnityEngine;

namespace MalbersAnimations.Scriptables
{
    ///<summary>  Vector2 Scriptable Variable. Based on the Talk - Game Architecture with Scriptable Objects by Ryan Hipple </summary>
    [CreateAssetMenu(menuName = "Malbers Animations/Variables/Vector2", order = 1000)]
    public class Vector2Var : ScriptableVar
    {
        /// <summary>The current value</summary>
        [SerializeField] private Vector2 value = Vector2.zero;

        /// <summary>Invoked when the value changes </summary>
        public Action<Vector2> OnValueChanged;

        /// <summary> Value of the Float Scriptable variable</summary>
        public virtual Vector2 Value
        {
            get => value;
            set
            {
                this.value = value;
                OnValueChanged?.Invoke(value);
#if UNITY_EDITOR
                if (debug) Debug.Log($"<B>{name} -> <color=green> {value} </color> </B>", this);
#endif
            }
        }
        public float x { get => value.x; set => this.value.x = value; }
        public float y { get => value.y; set => this.value.y = value; }

        public void SetValue(Vector2Var var) => Value = var.Value;
        public void SetX(float var) => value.x = var;
        public void SetY(float var) => value.y = var;

        public static implicit operator Vector2(Vector2Var reference) => reference.Value;

        /// <summary>Vector2 values can be stored as text.</summary>
        public override bool CanSerialize => true;

        /// <summary>Writes the stored value as JSON, which is culture invariant by specification.</summary>
        public override string GetSerializedValue() => JsonUtility.ToJson(value);

        /// <summary>Restores the value from JSON; assigns through [Value] so listeners are notified.</summary>
        public override bool SetSerializedValue(string data)
        {
            if (!TryFromJson<Vector2>(data, out var result)) return false;
            Value = result;
            return true;
        }
    }

    [System.Serializable]
    public class Vector2Reference : ReferenceVar
    {
        public Vector2 ConstantValue = Vector2.zero;
        [RequiredField] public Vector2Var Variable;

        public Vector2Reference()
        {
            UseConstant = true;
            ConstantValue = Vector2.zero;
        }

        public Vector2Reference(bool variable)
        {
            UseConstant = !variable;

            if (!variable)
            {
                ConstantValue = Vector2.zero;
            }
            else
            {
                Variable = ScriptableObject.CreateInstance<Vector2Var>();
                Variable.Value = Vector2.zero;
            }
        }

        public Vector2Reference(Vector2 value) => Value = value;

        public Vector2Reference(float x, float y)
        {
            UseConstant = true;
            Value = new Vector2(x, y);
        }

        public Vector2 Value
        {
            get => UseMember ? Member.GetVector2(ConstantValue) : //MWC — Use Reference mode reads the member; ConstantValue is the fallback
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

        public float x
        {
            get => m_LocalOverride || IsInstance(Variable != null) ? Value.x : UseConstant || Variable == null ? ConstantValue.x : Variable.Value.x;
            set
            {
                if (WritesInstance(Variable != null)) { var v = Value; v.x = value; m_Override = v; m_LocalOverride = true; return; }
                if (UseConstant || Variable == null)
                    ConstantValue.x = value;
                else
                    Variable.x = value;
            }
        }

        public float y
        {
            get => m_LocalOverride || IsInstance(Variable != null) ? Value.y : UseConstant || Variable == null ? ConstantValue.y : Variable.Value.y;
            set
            {
                if (WritesInstance(Variable != null)) { var v = Value; v.y = value; m_Override = v; m_LocalOverride = true; return; }
                if (UseConstant || Variable == null)
                    ConstantValue.y = value;
                else
                    Variable.y = value;
            }
        }

        /// <summary>Runtime copy used by Global Instance (and SetLocal) instead of the Global variable</summary>
        [System.NonSerialized] private Vector2 m_Override;

        /// <summary>Writes this reference only: the constant when local, otherwise a runtime copy that leaves the Global variable untouched</summary>
        public void SetLocal(Vector2 value)
        {
            if (BlockedByMember()) return;
            if (WritesOverride(Variable != null)) { m_Override = value; m_LocalOverride = true; }
            else ConstantValue = value;
        }

        /// <summary>Reset for this reference: a constant takes the given value, a Global variable is read again</summary>
        public void ResetLocal(Vector2 constantValue)
        {
            if (UseConstant || Variable == null) ConstantValue = constantValue;
            ClearOverride();
        }

        /// <summary>Copies the Global variable into the runtime copy and returns it (first read of a Global Instance)</summary>
        private Vector2 ReadInstance() { m_Override = Variable.Value; m_LocalOverride = true; return m_Override; }

        /// <summary>Global Instance: copies the current Global value into this reference, dropping its local changes</summary>
        public void ReadGlobalInstance() { if (Variable != null && (m_LocalOverride || IsInstance(true))) ReadInstance(); }

        /// <summary>Global Instance: writes this reference's value to the Global variable, so every Global user sees it</summary>
        public void WriteGlobalInstance() { if (Variable != null && m_LocalOverride) Variable.Value = m_Override; }

        #region Operators
        public static implicit operator Vector2(Vector2Reference reference) => reference.Value;
        public static implicit operator Vector2Reference(Vector2 reference) => new Vector2Reference(reference);

        #endregion
    }

#if UNITY_EDITOR

    [UnityEditor.CanEditMultipleObjects, UnityEditor.CustomEditor(typeof(Vector2Var))]
    public class Vector2VarEditor : VariableEditor
    {
        public override void OnInspectorGUI() => PaintInspectorGUI("Vector2 Variable");
    }
#endif
}