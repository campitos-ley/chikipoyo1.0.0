// Last Change: 12/6/2026 6:30pm
using System;
using UnityEngine;

namespace MalbersAnimations.Scriptables
{
    ///<summary>  Prefab Scriptable Variable. Based on the Talk - Game Architecture with Scriptable Objects by Ryan Hipple </summary>
    [CreateAssetMenu(menuName = "Malbers Animations/Variables/Sprite Var", order = 2000)]
    public class SpriteVar : ScriptableVar
    {
        [SerializeField] private Sprite value;


        /// <summary>Invoked when the value changes </summary>
        public Action<Sprite> OnValueChanged;


        /// <summary> Value of the Bool variable</summary>
        public virtual Sprite Value
        {
            get { return value; }
            set
            {
                if (this.value != value)                  //If the value is diferent change it
                {
                    this.value = value;
                    OnValueChanged?.Invoke(value);         //If we are using OnChange event Invoked

#if UNITY_EDITOR
                    if (debug) Debug.Log($"<B>{name} -> [<color=red> {value} </color>] </B>", this);
#endif
                }
            }
        }

        public virtual void SetValue(SpriteVar var) { Value = var.Value; }
        public virtual void SetValue(Sprite var) { Value = var; }

    }

    [System.Serializable]
    public class SpriteReference : ReferenceVar
    {
        public Sprite ConstantValue;
        [RequiredField] public SpriteVar Variable;

        public SpriteReference() => UseConstant = true;
        public SpriteReference(Sprite value) => Value = value;

        public SpriteReference(SpriteVar value) => Value = value.Value;

        public Sprite Value
        {
            get => UseMember ? Member.GetObject(ConstantValue) : //MWC — Use Reference mode reads the member; ConstantValue is the fallback
                m_LocalOverride ? m_Override : IsInstance(Variable != null) ? ReadInstance() :
                UseConstant ? ConstantValue : (Variable != null ? Variable.Value : null);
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
        [System.NonSerialized] private Sprite m_Override;

        /// <summary>Writes this reference only: the constant when local, otherwise a runtime copy that leaves the Global variable untouched</summary>
        public void SetLocal(Sprite value)
        {
            if (BlockedByMember()) return;
            if (WritesOverride(Variable != null)) { m_Override = value; m_LocalOverride = true; }
            else ConstantValue = value;
        }

        /// <summary>Reset for this reference: a constant takes the given value, a Global variable is read again</summary>
        public void ResetLocal(Sprite constantValue)
        {
            if (UseConstant || Variable == null) ConstantValue = constantValue;
            ClearOverride();
        }

        /// <summary>Copies the Global variable into the runtime copy and returns it (first read of a Global Instance)</summary>
        private Sprite ReadInstance() { m_Override = Variable.Value; m_LocalOverride = true; return m_Override; }

        /// <summary>Global Instance: copies the current Global value into this reference, dropping its local changes</summary>
        public void ReadGlobalInstance() { if (Variable != null && (m_LocalOverride || IsInstance(true))) ReadInstance(); }

        /// <summary>Global Instance: writes this reference's value to the Global variable, so every Global user sees it</summary>
        public void WriteGlobalInstance() { if (Variable != null && m_LocalOverride) Variable.Value = m_Override; }

    }
}
