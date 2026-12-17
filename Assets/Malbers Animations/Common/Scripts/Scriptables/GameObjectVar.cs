// Last Change: 12/6/2026 10:43am
using System;
using UnityEngine;

namespace MalbersAnimations.Scriptables
{
    ///<summary>  Prefab Scriptable Variable. Based on the Talk - Game Architecture with Scriptable Objects by Ryan Hipple </summary>
    [CreateAssetMenu(menuName = "Malbers Animations/Variables/Game Object", order = 3000)]
    public class GameObjectVar : ScriptableVar
    {
        [SerializeField, HideInInspector]
        private GameObject value;

        /// <summary>Invoked when the value changes </summary>
        public Action<GameObject> OnValueChanged;

        public Transform transform => Value != null ? Value.transform : null;

        /// <summary> Value of the Bool variable</summary>
        public virtual GameObject Value
        {
            get => value;
            set
            {
                this.value = value;
                OnValueChanged?.Invoke(value);         //If we are using OnChange event Invoked
#if UNITY_EDITOR
                if (debug) Debug.Log($"<B>{name} -> [<color=cyan> {value} </color>] </B>");
#endif
            }
        }

        public virtual void SetValue(GameObjectVar var) => Value = var.Value;
        public virtual void SetNull(GameObjectVar var) => Value = null;
        public virtual void SetValue(GameObject var) => Value = var;
        public virtual void SetValue(Component var) => Value = var.gameObject;

    }

    [System.Serializable]
    public class GameObjectReference : ReferenceVar
    {
        public GameObject ConstantValue;
        [RequiredField] public GameObjectVar Variable;

        public GameObjectReference() => UseConstant = true;
        public GameObjectReference(GameObject value) => Value = value;

        public GameObjectReference(GameObjectVar value)
        {
            Variable = value;
            UseConstant = false;
        }

        public GameObject Value
        {
            get => UseMember ? Member.GetGameObject(ConstantValue) : //MWC — Use Reference mode reads the member; ConstantValue is the fallback
                m_LocalOverride ? m_Override : IsInstance(Variable != null) ? ReadInstance() :
                UseConstant ? ConstantValue : (Variable != null ? Variable.Value : null);
            set
            {
                if (BlockedByMember()) return; //MWC — read-only while using a member reference

                if (WritesInstance(Variable != null)) { m_Override = value; m_LocalOverride = true; return; } // MWC — Global Instance (or a SetLocal copy): writes stay on this reference

                if (UseConstant || Variable == null)
                {
                    ConstantValue = value;
                    UseConstant = true;
                }
                else
                {
                    Variable.Value = value;
                }
            }
        }

        public Transform transform => Value != null ? Value.transform : null;

        /// <summary>Runtime value used while this instance overrides its Global variable</summary>
        [System.NonSerialized] private GameObject m_Override;

        /// <summary>Writes this instance only: the constant when local, otherwise a runtime override that leaves the Global variable untouched</summary>
        public void SetLocal(GameObject value)
        {
            if (BlockedByMember()) return;
            if (WritesOverride(Variable != null)) { m_Override = value; m_LocalOverride = true; }
            else ConstantValue = value;
        }

        /// <summary>Reset for this instance: a constant takes the given value, a Global variable is read again</summary>
        public void ResetLocal(GameObject constantValue)
        {
            if (UseConstant || Variable == null) ConstantValue = constantValue;
            ClearOverride();
        }

        /// <summary>Copies the Global variable into the runtime copy and returns it (first read of a Global Instance)</summary>
        private GameObject ReadInstance() { m_Override = Variable.Value; m_LocalOverride = true; return m_Override; }

        /// <summary>Global Instance: copies the current Global value into this reference, dropping its local changes</summary>
        public void ReadGlobalInstance() { if (Variable != null && (m_LocalOverride || IsInstance(true))) ReadInstance(); }

        /// <summary>Global Instance: writes this reference's value to the Global variable, so every Global user sees it</summary>
        public void WriteGlobalInstance() { if (Variable != null && m_LocalOverride) Variable.Value = m_Override; }

        public static implicit operator GameObject(GameObjectReference reference) => reference.Value;
    }

#if UNITY_EDITOR
    [UnityEditor.CanEditMultipleObjects, UnityEditor.CustomEditor(typeof(GameObjectVar))]
    public class GameObjectVarEditor : VariableEditor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            MalbersEditor.DrawDescription("GameObject/Prefab Variable");
            using (new GUILayout.VerticalScope(UnityEditor.EditorStyles.helpBox))
            {
                var go = value.objectReferenceValue as GameObject;

                using (new GUILayout.HorizontalScope())
                {
                    if (go == null || go.IsPrefab())
                    {
                        UnityEditor.EditorGUILayout.PropertyField(value, new GUIContent("Prefab", "The current value"));
                    }
                    else
                    {
                        if (Application.isPlaying)
                        {
                            UnityEditor.EditorGUILayout.ObjectField("Value ", go, typeof(GameObject), false);
                        }
                    }

                    MalbersEditor.DrawDebugIcon(debug);
                }

                UnityEditor.EditorGUILayout.PropertyField(Description, GUIContent.none);
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
#endif
}
