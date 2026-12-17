// Last Change: 12/3/2026 8:29pm
#if UNITY_EDITOR
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MalbersAnimations
{
    [CustomPreview(typeof(AnimatorState))]
    public class AnimatorStateObjectPreview : ObjectPreview
    {
        private Editor _preview;
#if UNITY_6000_4_OR_NEWER
        EntityId _animationClipId;
#else
        private int _animationClipId = 0;
#endif


        /// <summary>Unity's built-in AnimationClip editor type. Other packages (e.g. Animancer) replace the default editor for AnimationClips</summary>
        private static System.Type _cachedClipEditorType;
        private static FieldInfo _cachedAvatarPreviewField;
        private static FieldInfo _cachedTimeControlField;
        private static FieldInfo _cachedStopTimeField;

        private float stateSpeed;

        public override void Initialize(Object[] targets)
        {
            base.Initialize(targets);
            if (targets.Length > 1 || Application.isPlaying) return;


            SourceAnimationClipEditorFields();

            var state = target as AnimatorState;

            stateSpeed = state.speed;

            AnimationClip clip = GetAnimationClip(state);

            if (clip != null)
            {
                _preview = CreateClipEditor(clip);
#if UNITY_6000_4_OR_NEWER
                _animationClipId = clip.GetEntityId(); //MWC: GetInstanceID obsolete in Unity 6000.4+
#else
                _animationClipId = clip.GetInstanceID();
#endif
            }
        }

        /// <summary>Creates Unity's built-in AnimationClip editor, skipping any custom editor another package registered for AnimationClips</summary>
        private static Editor CreateClipEditor(AnimationClip clip)
        {
            return _cachedClipEditorType != null ? Editor.CreateEditor(clip, _cachedClipEditorType) : Editor.CreateEditor(clip);
        }

        private AnimationClip GetAnimationClip(AnimatorState state)
        {
            return state?.motion as AnimationClip;
        }

        public override void Cleanup()
        {
            base.Cleanup();
            CleanUpPreviewEditor();
        }

        public override bool HasPreviewGUI()
        {
            return _preview?.HasPreviewGUI() ?? false;
        }


        public override void OnPreviewGUI(Rect r, GUIStyle background)
        {
            GUI.Label(r, target.name);
        }


        public override void OnInteractivePreviewGUI(Rect r, GUIStyle background)
        {
            base.OnInteractivePreviewGUI(r, background);

            AnimationClip clip = GetAnimationClip(target as AnimatorState);

#if UNITY_6000_4_OR_NEWER
            if (clip != null && clip.GetEntityId() != _animationClipId) //MWC: GetInstanceID obsolete in Unity 6000.4+
#else
            if (clip != null && clip.GetInstanceID() != _animationClipId)
#endif
            {
                CleanUpPreviewEditor();
                _preview = CreateClipEditor(clip);
#if UNITY_6000_4_OR_NEWER
                _animationClipId = clip.GetEntityId();
#else
                _animationClipId = clip.GetInstanceID();
#endif
                return;
            }


            if (_preview != null)
            {
                UpdateClipEditor(_preview, clip);
                _preview.OnInteractivePreviewGUI(r, background);
            }
        }

        /// <summary>Sets the preview stop time to the clip length. Skipped when the editor is not Unity's built-in AnimationClip editor</summary>
        private void UpdateClipEditor(Editor preview, AnimationClip clip)
        {
            if (clip == null) return;
            if (_cachedAvatarPreviewField == null || _cachedTimeControlField == null || _cachedStopTimeField == null) return;
            if (!_cachedAvatarPreviewField.DeclaringType.IsInstanceOfType(preview)) return; //Not Unity's editor: the reflected fields do not exist on it

            var avatarPreview = _cachedAvatarPreviewField.GetValue(preview);
            if (avatarPreview == null) return;

            var timeControl = _cachedTimeControlField.GetValue(avatarPreview);
            if (timeControl == null) return;

            _cachedStopTimeField.SetValue(timeControl, clip.length);
        }

        private void CleanUpPreviewEditor()
        {
            if (_preview != null)
            {
                UnityEngine.Object.DestroyImmediate(_preview);
                _preview = null;
                _animationClipId = default;
            }
        }



        /// <summary>Caches Unity's internal AnimationClip editor type and the reflected fields used to drive its preview</summary>
        private void SourceAnimationClipEditorFields()
        {
            if (_cachedClipEditorType != null && _cachedAvatarPreviewField != null) return;

            var editorAssembly = typeof(Editor).Assembly;

            _cachedClipEditorType = editorAssembly.GetType("UnityEditor.AnimationClipEditor");

            _cachedAvatarPreviewField = _cachedClipEditorType?.GetField("m_AvatarPreview", BindingFlags.NonPublic | BindingFlags.Instance);

            _cachedTimeControlField = editorAssembly.GetType("UnityEditor.AvatarPreview")?.GetField("timeControl", BindingFlags.Public | BindingFlags.Instance);

            _cachedStopTimeField = editorAssembly.GetType("UnityEditor.TimeControl")?.GetField("stopTime", BindingFlags.Public | BindingFlags.Instance);
        }
    }
}
#endif