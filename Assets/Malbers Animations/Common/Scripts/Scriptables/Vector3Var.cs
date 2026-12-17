// Last Change: 12/6/2026 10:43am
using System;
using UnityEngine;

namespace MalbersAnimations.Scriptables
{
    ///<summary> V3 Scriptable Variable. Based on the Talk - Game Architecture with Scriptable Objects by Ryan Hipple  </summary>
    [CreateAssetMenu(menuName = "Malbers Animations/Variables/Vector3", order = 1000)]
    public class Vector3Var : ScriptableVar
    {
        /// <summary>The current value</summary>
        [SerializeField] private Vector3 value = Vector3.zero;

        /// <summary>Invoked when the value changes </summary>
        public Action<Vector3> OnValueChanged;


        /// <summary> Value of the Float Scriptable variable</summary>
        public virtual Vector3 Value
        {
            get => value;
            set
            {
                this.value = value;
                OnValueChanged?.Invoke(value);
#if UNITY_EDITOR
                if (debug) Debug.Log($"<B>{name} -> [<color=gray> {value} </color>] </B>", this);
#endif
            }
        }
        public float x { get => value.x; set => this.value.x = value; }
        public float y { get => value.y; set => this.value.y = value; }
        public float z { get => value.z; set => this.value.z = value; }

        public void SetValue(Vector3Var var) => Value = var.Value;
        public void SetValue(Vector3 var) => Value = var;

        public void SetValuePosition(Transform var) => Value = var.position;
        public void SetValuePosition(Component var) => Value = var.transform.position;
        public void SetValuePosition(GameObject var) => Value = var.transform.position;

        public void SetValuePositionLocal(Transform var) => Value = var.localPosition;
        public void SetValuePositionLocal(Component var) => Value = var.transform.localPosition;
        public void SetValuePositionLocal(GameObject var) => Value = var.transform.localPosition;

        public void SetValueRotation(Transform var) => Value = var.rotation.eulerAngles;
        public void SetValueRotation(Component var) => Value = var.transform.rotation.eulerAngles;
        public void SetValueRotation(GameObject var) => Value = var.transform.rotation.eulerAngles;

        public void SetValueRotationLocal(Transform var) => Value = var.localRotation.eulerAngles;
        public void SetValueRotationLocal(Component var) => Value = var.transform.localRotation.eulerAngles;
        public void SetValueRotationLocal(GameObject var) => Value = var.transform.localRotation.eulerAngles;

        public void SetValueScale(Transform var) => Value = var.lossyScale;
        public void SetValueScale(Component var) => Value = var.transform.lossyScale;
        public void SetValueScale(GameObject var) => Value = var.transform.lossyScale;

        public void SetValueScaleLocal(Transform var) => Value = var.localScale;
        public void SetValueScaleLocal(Component var) => Value = var.transform.localScale;
        public void SetValueScaleLocal(GameObject var) => Value = var.transform.localScale;


        public void SetPosition(Transform var) => var.position = Value;
        public void SetPositionLocal(Transform var) => var.localPosition = Value;
        public void SetFromTransform_Up(Transform var) => Value = var.transform.up;
        public void SetFromTransform_Down(Transform var) => Value = -var.transform.up;
        public void SetFromTransform_Forward(Transform var) => Value = var.transform.up;
        public void SetFromTransform_Backward(Transform var) => Value = -var.transform.forward;
        public void SetFromTransform_Right(Transform var) => Value = var.transform.right;
        public void SetFromTransform_Left(Transform var) => Value = -var.transform.right;

        public void SetX(float var) => value.x = var;
        public void SetY(float var) => value.y = var;
        public void SetZ(float var) => value.z = var;

        public static implicit operator Vector3(Vector3Var reference) => reference.Value;

        public static implicit operator Vector2(Vector3Var reference) => reference.Value;

        /// <summary>Vector3 values can be stored as text.</summary>
        public override bool CanSerialize => true;

        /// <summary>Writes the stored value as JSON, which is culture invariant by specification.</summary>
        public override string GetSerializedValue() => JsonUtility.ToJson(value);

        /// <summary>Restores the value from JSON; assigns through [Value] so listeners are notified.</summary>
        public override bool SetSerializedValue(string data)
        {
            if (!TryFromJson<Vector3>(data, out var result)) return false;
            Value = result;
            return true;
        }
    }

    [System.Serializable]
    public class Vector3Reference : ReferenceVar
    {
        public Vector3 ConstantValue = Vector3.zero;
        [RequiredField] public Vector3Var Variable;

        public Vector3Reference()
        {
            UseConstant = true;
            ConstantValue = Vector3.zero;
        }

        public Vector3Reference(bool variable)
        {
            UseConstant = !variable;

            if (!variable)
            {
                ConstantValue = Vector3.zero;
            }
            else
            {
                Variable = ScriptableObject.CreateInstance<Vector3Var>();
                Variable.Value = Vector3.zero;
            }
        }

        public Vector3Reference(Vector3 value) => Value = value;
        public Vector3Reference(float x, float y, float z) => Value = new Vector3(x, y, z);

        public Vector3 Value
        {
            get => UseMember ? Member.GetVector3(ConstantValue) : //MWC — Use Reference mode reads the member; ConstantValue is the fallback
                m_LocalOverride ? m_Override : IsInstance(Variable != null) ? ReadInstance() :
                (UseConstant || Variable == null) ? ConstantValue : Variable.Value;
            set
            {
                if (BlockedByMember()) return; //MWC — read-only while using a member reference

                if (WritesInstance(Variable != null)) { m_Override = value; m_LocalOverride = true; return; } // MWC — Global Instance (or a SetLocal copy): writes stay on this reference

                if (UseConstant)
                    ConstantValue = value;
                else
                    Variable.Value = value;
            }
        }

        public float x
        {
            get => UseMember || m_LocalOverride || IsInstance(Variable != null) ? Value.x : UseConstant ? ConstantValue.x : Variable.x; //MWC — member mode and the runtime override read through Value
            set
            {
                if (BlockedByMember()) return; //MWC — read-only while using a member reference

                if (WritesInstance(Variable != null)) { var v = Value; v.x = value; m_Override = v; m_LocalOverride = true; return; }

                if (UseConstant)
                    ConstantValue.x = value;
                else
                    Variable.x = value;
            }
        }

        public float y
        {
            get => UseMember || m_LocalOverride || IsInstance(Variable != null) ? Value.y : UseConstant ? ConstantValue.y : Variable.y; //MWC — member mode and the runtime override read through Value
            set
            {
                if (BlockedByMember()) return; //MWC — read-only while using a member reference

                if (WritesInstance(Variable != null)) { var v = Value; v.y = value; m_Override = v; m_LocalOverride = true; return; }

                if (UseConstant)
                    ConstantValue.y = value;
                else
                    Variable.y = value;
            }
        }

        public float z
        {
            get => UseMember || m_LocalOverride || IsInstance(Variable != null) ? Value.z : UseConstant ? ConstantValue.z : Variable.z; //MWC — member mode and the runtime override read through Value
            set
            {
                if (BlockedByMember()) return; //MWC — read-only while using a member reference

                if (WritesInstance(Variable != null)) { var v = Value; v.z = value; m_Override = v; m_LocalOverride = true; return; }

                if (UseConstant)
                    ConstantValue.z = value;
                else
                    Variable.z = value;
            }
        }

        /// <summary>Runtime value used while this instance overrides its Global variable</summary>
        [System.NonSerialized] private Vector3 m_Override;

        /// <summary>Writes this instance only: the constant when local, otherwise a runtime override that leaves the Global variable untouched</summary>
        public void SetLocal(Vector3 value)
        {
            if (BlockedByMember()) return;
            if (WritesOverride(Variable != null)) { m_Override = value; m_LocalOverride = true; }
            else ConstantValue = value;
        }

        /// <summary>Reset for this instance: a constant takes the given value, a Global variable is read again</summary>
        public void ResetLocal(Vector3 constantValue)
        {
            if (UseConstant || Variable == null) ConstantValue = constantValue;
            ClearOverride();
        }

        /// <summary>Copies the Global variable into the runtime copy and returns it (first read of a Global Instance)</summary>
        private Vector3 ReadInstance() { m_Override = Variable.Value; m_LocalOverride = true; return m_Override; }

        /// <summary>Global Instance: copies the current Global value into this reference, dropping its local changes</summary>
        public void ReadGlobalInstance() { if (Variable != null && (m_LocalOverride || IsInstance(true))) ReadInstance(); }

        /// <summary>Global Instance: writes this reference's value to the Global variable, so every Global user sees it</summary>
        public void WriteGlobalInstance() { if (Variable != null && m_LocalOverride) Variable.Value = m_Override; }

        #region Operators
        public static implicit operator Vector3(Vector3Reference reference) => reference.Value;

        public static implicit operator Vector2(Vector3Reference reference) => reference.Value;
        #endregion
    }


#if UNITY_EDITOR
    [UnityEditor.CanEditMultipleObjects, UnityEditor.CustomEditor(typeof(Vector3Var))]
    public class Vector3VarEditor : VariableEditor
    {
        public override void OnInspectorGUI() => PaintInspectorGUI("Vector3 Variable");
    }
#endif
}