// Last Change: 11/30/2026 3:13pm
#if !UNITY_6000_0_OR_NEWER
using AudioResource = UnityEngine.AudioClip;
#endif
using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using UnityEngine.Audio;
using MalbersAnimations.Scriptables;


#if UNITY_EDITOR
using UnityEditorInternal;
using UnityEditor;
#endif

namespace MalbersAnimations.Utilities
{
    [AddComponentMenu("Malbers/Utilities/Effects - Audio/Animator Event Sound")]
    [DisallowMultipleComponent]
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] //Reset by ResetStatics()
#endif
    public class AnimatorEventSounds : MonoBehaviour, IAnimatorListener
    {
        public static List<AnimatorEventSounds> AnimEventSounds;

        /// <summary>Registry of all the active AnimatorEventSounds grouped by the Animator they belong to.</summary>
        private static readonly Dictionary<Animator, List<AnimatorEventSounds>> Registry = new();

        /// <summary>Increases every time the Registry changes, so cached lookups know when to revalidate.</summary>
        public static int Version { get; private set; }

        /// <summary>Identifier used to filter which AnimatorEventSounds should play a sound.</summary>
        [Tooltip("Identifier used to filter which AnimatorEventSounds should play a sound.\n" +
                 "E.g. 0 = Character Body, 1 = Equipped Weapon, 2 = Holstered Weapon.\n" +
                 "Used by the [Animator Event Sound Behaviour] StateMachineBehaviour")]
        public IntReference Index = new(0);

        public List<EventSound> m_EventSound;
        public AudioSource _audioSource;

        /// <summary>How many sounds this component can play at the same time (size of the AudioSource pool).</summary>
        [Tooltip("How many sounds can play at the same time. The extra AudioSources are created on Awake, copying the Global Source settings.\n" +
                 "Increase it when sounds are called too close to each other (e.g. fast steps) and some of them are not heard")]
        [Min(1)] public int Voices = 1;

        /// <summary>Pool of AudioSources used to play the sounds. The first one is always the Global Source.</summary>
        protected AudioSource[] voices;

        /// <summary>Time each voice started playing, used to find the oldest one when all of them are busy.</summary>
        protected float[] voiceStart;

        /// <summary>EventSound that played last on each voice.</summary>
        protected EventSound[] voiceOwner;

        protected Animator anim;

        public bool debug;

        /// <summary>Animator this component is currently linked to (found on this GameObject or any of its parents).</summary>
        public Animator Anim => anim;

        /// <summary>Animator this component was registered on, kept so it can unregister from the right list.</summary>
        private Animator registeredOn;

        /// <summary>Clears the static caches when entering Play Mode with Domain Reload disabled.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Registry.Clear();
            AnimEventSounds?.Clear();
            Version = 0;
        }

        /// <summary>Builds the AudioSource pool and resets the sound weights.</summary>
        void Awake() // MWC - moved from Start() so the AudioSource is ready before any Animator callback
        {
            BuildVoices();

            foreach (var item in m_EventSound)
            {
                item.VolumeWeight = 1f;
            }
        }

        /// <summary>Creates the Global Source if missing, plus the extra voices copying its settings.</summary>
        protected virtual void BuildVoices()
        {
            if (_audioSource == null)                           //if there's no audio source add one..
                _audioSource = gameObject.AddComponent<AudioSource>();

            _audioSource.volume = 0;

            int count = Mathf.Max(1, Voices);
            voices = new AudioSource[count];
            voiceStart = new float[count];
            voiceOwner = new EventSound[count];
            voices[0] = _audioSource;

            for (int i = 1; i < count; i++)
            {
                voices[i] = _audioSource.gameObject.AddComponent<AudioSource>(); //Same GameObject so the 3D position matches
                CopySettings(_audioSource, voices[i]);
            }
        }

        /// <summary>Copies the playback settings (mixer, 3D, rolloff...) of one AudioSource to another.</summary>
        private static void CopySettings(AudioSource from, AudioSource to)
        {
            to.playOnAwake = false;
            to.loop = false;
            to.volume = 0;
            to.outputAudioMixerGroup = from.outputAudioMixerGroup;
            to.mute = from.mute;
            to.bypassEffects = from.bypassEffects;
            to.bypassListenerEffects = from.bypassListenerEffects;
            to.bypassReverbZones = from.bypassReverbZones;
            to.priority = from.priority;
            to.panStereo = from.panStereo;
            to.spatialBlend = from.spatialBlend;
            to.reverbZoneMix = from.reverbZoneMix;
            to.dopplerLevel = from.dopplerLevel;
            to.spread = from.spread;
            to.spatialize = from.spatialize;
            to.rolloffMode = from.rolloffMode;
            to.minDistance = from.minDistance;
            to.maxDistance = from.maxDistance;
            to.ignoreListenerPause = from.ignoreListenerPause;
            to.ignoreListenerVolume = from.ignoreListenerVolume;

            if (from.rolloffMode == AudioRolloffMode.Custom)
                to.SetCustomCurve(AudioSourceCurveType.CustomRolloff, from.GetCustomCurve(AudioSourceCurveType.CustomRolloff));
        }

        /// <summary>Finds the AudioSource a sound should play on, following its Play Mode. Null when the sound is skipped.</summary>
        protected virtual AudioSource GetVoice(EventSound sound, bool checkWeight)
        {
            if (sound.source != null) return sound.source;      //The sound has its own Internal Source

            if (voices == null) BuildVoices();

            if (sound.mode == SoundPlayMode.Interrupt)          //Restart on the voice this same sound is still playing on
            {
                int own = -1;
                for (int i = 0; i < voices.Length; i++)
                    if (voiceOwner[i] == sound && voices[i].isPlaying && (own == -1 || voiceStart[i] > voiceStart[own])) own = i;

                if (own != -1) return voices[own];
            }

            int oldest = 0;
            for (int i = 0; i < voices.Length; i++)
            {
                if (!voices[i].isPlaying) return voices[i];     //Free voice
                if (voiceStart[i] < voiceStart[oldest]) oldest = i;
            }

            var steal = voices[oldest];                         //All voices are busy

            //Weight Mode (Legacy): only replace the oldest sound if this one is louder
            if (checkWeight && sound.mode == SoundPlayMode.Weight && sound.VolumeWeight * sound.volume <= steal.volume)
                return null;

            return steal;
        }

        /// <summary>Plays a sound on the voice its Play Mode picks. Returns false when it was skipped.</summary>
        protected virtual bool Play(EventSound sound, bool checkWeight)
        {
            if (enabled == false || gameObject.activeInHierarchy == false || sound == null || sound.Clips == null || sound.Clips.Length == 0) return false;

            var voice = GetVoice(sound, checkWeight);

            if (voice == null || !sound.PlayAudio(voice)) return false;

            int index = System.Array.IndexOf(voices, voice);

            if (index >= 0)
            {
                voiceStart[index] = Time.unscaledTime;
                voiceOwner[index] = sound;
            }
            return true;
        }

        private void OnEnable()
        {
            AnimEventSounds ??= new();
            AnimEventSounds.Add(this);
            Register();
        }

        private void OnDisable()
        {
            AnimEventSounds?.Remove(this);
            UnRegister();
        }

        private void OnTransformParentChanged()
        {
            if (!isActiveAndEnabled) return; // MWC - OnEnable will take care of the registration when it comes back

            UnRegister();                    // MWC - leave the old Animator
            Register();                      // MWC - join the new Animator and bump the Version
        }

        /// <summary>Finds the Animator on this hierarchy and adds this component to its Registry list.</summary>
        private void Register()
        {
            anim = GetComponentInParent<Animator>(true);
            registeredOn = anim;

            if (registeredOn == null) return;

            if (!Registry.TryGetValue(registeredOn, out var list))
                Registry[registeredOn] = list = new List<AnimatorEventSounds>();

            if (!list.Contains(this)) list.Add(this);

            Version++;

            if (debug) Debug.Log($"[{name}] Registered on Animator [{registeredOn.name}] with Index [{Index}]", this);
        }

        /// <summary>Removes this component from the Registry list of the Animator it joined.</summary>
        private void UnRegister()
        {
            if (registeredOn != null && Registry.TryGetValue(registeredOn, out var list))
            {
                list.Remove(this);
                if (list.Count == 0) Registry.Remove(registeredOn);
                Version++;
            }

            registeredOn = null;
        }

        /// <summary>All the active AnimatorEventSounds linked to an Animator. Returns null when there are none.</summary>
        public static List<AnimatorEventSounds> GetAll(Animator animator)
            => animator != null && Registry.TryGetValue(animator, out var list) ? list : null;

        /// <summary>First active AnimatorEventSounds linked to an Animator that matches an Index. Null when not found.</summary>
        public static AnimatorEventSounds Get(Animator animator, int index)
        {
            var list = GetAll(animator);

            if (list == null) return null;

            for (int i = 0; i < list.Count; i++)
                if (list[i].Index == index) return list[i];

            return null;
        }

        /// <summary>Changes the Index at runtime (e.g. when a weapon is equipped or holstered).</summary>
        public virtual void SetIndex(int index) => Index = index;


        public virtual void DisableSoundEvent(string SoundName)
        {
            EventSound SoundEvent = m_EventSound.Find(item => item.name == SoundName);
            if (SoundEvent != null) SoundEvent.active = false;
        }

        public virtual void EnableSoundEvent(string SoundName)
        {
            EventSound SoundEvent = m_EventSound.Find(item => item.name == SoundName);
            if (SoundEvent != null) SoundEvent.active = true;
        }

        public virtual void PlaySound(AnimationEvent e)
        {
            if (e.animatorClipInfo.weight < 0.1) return; // if is too small the weight of the animation clip do nothing

            if (debug) Debug.Log($"Play Audio: Clip - [{e.animatorClipInfo.clip.name}]", e.animatorClipInfo.clip);

            var SoundEvent = m_EventSound.Find(item => item.name == e.stringParameter && item.active == true);

            if (SoundEvent != null)
            {
                SoundEvent.VolumeWeight = e.animatorClipInfo.weight;

                var played = Play(SoundEvent, true);                           //Weight Mode skips it if a louder sound is playing on every voice

                if (debug && !played) Debug.Log($"[{name}] - Skipped Audio: [{SoundEvent.name}]. All voices are busy with louder sounds", this);
            }
        }

        /// <summary>Plays an EventSound by name. It never checks the weight, so it always plays.</summary>
        public virtual void PlaySound(string sound)
        {
            var SoundEvent = m_EventSound.Find(item => item.name == sound && item.active == true);

            if (SoundEvent != null)
            {
                if (debug) Debug.Log($"[{name}] - Play Audio: [{sound}]", _audioSource);
                Play(SoundEvent, false);
            }
        }

        public virtual void PlaySoundForever(string sound)
        {
            var SoundEvent = m_EventSound.Find(item => item.name == sound && item.active == true);

            if (SoundEvent != null)
            {
                SoundEvent.VolumeWeight = 1;

                StartCoroutine(C_Playforever(SoundEvent));
            }
        }

        /// <summary>Stops every voice playing a sound and the Play Forever loops.</summary>
        public virtual void StopPlaying(string sound)
        {
            var SoundEvent = m_EventSound.Find(item => item.name == sound && item.active == true);

            if (SoundEvent != null)
            {
                if (SoundEvent.source != null && SoundEvent.source.isPlaying)
                    SoundEvent.source.Stop();

                if (voices != null)
                    for (int i = 0; i < voices.Length; i++)
                        if (voiceOwner[i] == SoundEvent && voices[i].isPlaying) voices[i].Stop();
            }

            StopAllCoroutines();
        }

        IEnumerator C_Playforever(EventSound E_sound)
        {
            if (E_sound.interval <= 0)
            {
                yield return null;
            }
            else
            {
                var timeInterval = new WaitForSeconds(E_sound.interval);
                while (true)
                {
                    Play(E_sound, false);
                    yield return timeInterval;
                }
            }

            yield return null;
        }


        public virtual bool OnAnimatorBehaviourMessage(string message, object value) => this.InvokeWithParams(message, value);
    }

    /// <summary>What an EventSound does when it is called while other sounds are still playing.</summary>
    public enum SoundPlayMode
    {
        /// <summary>Uses a free voice, or replaces the oldest one only if this sound is louder (Legacy).</summary>
        Weight,
        /// <summary>Stops the previous playback of this same sound and plays it again.</summary>
        Interrupt,
        /// <summary>Uses a free voice, or replaces the oldest one.</summary>
        Overlap,
    }

    [System.Serializable]
    public class EventSound
    {
        [Tooltip("Name of the Sound you will call on the Animation Event")]
        public string name = "Name Here";

        /// <summary>What this sound does when it is called while other sounds are still playing.</summary>
        [Tooltip("What this sound does when it is called while other sounds are still playing:\n\n" +
                 "Weight: uses a free voice. If all are busy, it replaces the oldest one only if this sound is louder (Legacy behaviour).\n\n" +
                 "Interrupt: stops the previous playback of this same sound and plays it again.\n\n" +
                 "Overlap: uses a free voice. If all are busy, it replaces the oldest one.\n\n" +
                 "Increase [Voices] to let sounds overlap")]
        public SoundPlayMode mode = SoundPlayMode.Weight;

        public float volume = 1;

        public float pitch = 1;
        public bool active = true;
        [Tooltip("Interval Time to play a sound forever. Remember to call [PlaySoundForever]")]
        public float interval = 0f;
        public AudioSource source;
        public AudioResource[] Clips;

        /// <summary>Weight of the sound depeding of the Animation Weight</summary>
        public float VolumeWeight { get; internal set; }

        /// <summary>Plays a random clip on the Internal Source, or on the given voice when there's none. False if nothing played.</summary>
        public bool PlayAudio(AudioSource voice)
        {
            var target = source != null ? source : voice;           //Never cache the voice on [source]: it is a serialized field
            if (target == null) return false;                       //Do nothing if the audio is empty
            if (Clips == null || Clips.Length == 0) return false;   //Do nothing if there's no clips

            target.spatialBlend = 1;                                 //Set the sound to 3D

            var clip = Clips[Random.Range(0, Clips.Length)];
            target.Stop();
            target.SetResource(clip); //Set a random clip to the audio Source
            target.pitch = pitch;
            target.volume = Mathf.Clamp01(volume * VolumeWeight);   //Depending the weight of the animation clip modify the volume
            target.Play();                                          //Play the Audio
            return true;
        }
    }



#if UNITY_EDITOR
    [CanEditMultipleObjects, CustomEditor(typeof(AnimatorEventSounds))]
    public class AnimEventSoundEditor : Editor
    {
        private ReorderableList list;
        private SerializedProperty m_EventSound, debug;
        private AnimatorEventSounds M;

        protected virtual void OnEnable()
        {
            M = ((AnimatorEventSounds)target);

            m_EventSound = serializedObject.FindProperty("m_EventSound");
            debug = serializedObject.FindProperty("debug");

            list = new ReorderableList(serializedObject, m_EventSound, true, true, true, true)
            {
                drawElementCallback = DrawElementCallback,
                drawHeaderCallback = HeaderCallbackDelegate,
                onAddCallback = OnAddCallBack
            };
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            MalbersEditor.DrawDescription("Play animations events from clips using PlaySound(string Name)");

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("_audioSource"), new GUIContent("Global Source", "AudioSource"), true);
                EditorGUILayout.PropertyField(serializedObject.FindProperty("Voices"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("Index"), new GUIContent("Index", "Identifier used by the [Animator Event Sound Behaviour] to filter which AnimatorEventSounds to play"));
            }

            EditorGUI.BeginChangeCheck();
            {
                // EditorGUILayout.BeginVertical(MTools.StyleGray);
                {
                    list.DoLayoutList();

                    if (list.index != -1)
                    {
                        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                        {
                            SerializedProperty Element = m_EventSound.GetArrayElementAtIndex(list.index);
                            EditorGUILayout.LabelField("[" + M.m_EventSound[list.index].name + "]", EditorStyles.boldLabel);
                            EditorGUI.indentLevel++;
                            EditorGUILayout.PropertyField(Element.FindPropertyRelative("mode"), new GUIContent("Play Mode"));
                            EditorGUILayout.PropertyField(Element.FindPropertyRelative("interval"));
                            EditorGUILayout.PropertyField(Element.FindPropertyRelative("Clips"), new GUIContent("Clips", "AudioClips"), true);
                            EditorGUILayout.PropertyField(Element.FindPropertyRelative("source"), new GUIContent("Internal Source", "AudioSource"));
                            EditorGUI.indentLevel--;
                        }
                        EditorGUILayout.EndVertical();
                    }


                }
                //  EditorGUILayout.EndVertical();
            }
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(target, "Animation Event Sound");
                //  EditorUtility.SetDirty(target);
            }
            serializedObject.ApplyModifiedProperties();
        }

        void HeaderCallbackDelegate(Rect rect)
        {
            Rect R_1 = new(rect.x + 28, rect.y, (rect.width) / 3 + 25, EditorGUIUtility.singleLineHeight);
            EditorGUI.LabelField(R_1, "Name");

            Rect R_2 = new(rect.x + (rect.width) / 3 + 65, rect.y, (rect.width) / 3, EditorGUIUtility.singleLineHeight);
            EditorGUI.LabelField(R_2, "Volume");

            Rect R_3 = new(rect.x + ((rect.width) / 3) * 2 + 40, rect.y, ((rect.width) / 3), EditorGUIUtility.singleLineHeight);
            EditorGUI.LabelField(R_3, "Pitch");


            Rect R_4 = new(rect.width, rect.y, 25, EditorGUIUtility.singleLineHeight);
            MalbersEditor.DrawDebugIcon(R_4, debug);

        }

        void DrawElementCallback(Rect rect, int index, bool isActive, bool isFocused)
        {
            var element = m_EventSound.GetArrayElementAtIndex(index);

            var name = element.FindPropertyRelative("name");
            var active = element.FindPropertyRelative("active");
            var volume = element.FindPropertyRelative("volume");
            var pitch = element.FindPropertyRelative("pitch");
            rect.y += 2;

            Rect R_0 = new(rect.x - 3, rect.y, 10, EditorGUIUtility.singleLineHeight);
            Rect R_1 = new(rect.x + 15, rect.y, (rect.width) / 3 + 55 - 15, EditorGUIUtility.singleLineHeight);
            Rect R_2 = new(rect.x + (rect.width) / 3 + 61, rect.y, (rect.width) / 3 - 30, EditorGUIUtility.singleLineHeight);
            Rect R_3 = new(rect.x + ((rect.width) / 3) * 2 + 35, rect.y, ((rect.width) / 3) - 35, EditorGUIUtility.singleLineHeight);

            EditorGUI.PropertyField(R_0, active, GUIContent.none);
            EditorGUI.PropertyField(R_1, name, GUIContent.none);
            EditorGUI.PropertyField(R_2, volume, GUIContent.none);
            EditorGUI.PropertyField(R_3, pitch, GUIContent.none);
        }

        void OnAddCallBack(ReorderableList list)
        {
            if (M.m_EventSound == null)
            {
                M.m_EventSound = new System.Collections.Generic.List<EventSound>();
            }
            M.m_EventSound.Add(new EventSound());
        }
    }
#endif

}