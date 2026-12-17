// Last Change: 12/12/2026 12:37pm
using MalbersAnimations.Events;
using MalbersAnimations.Scriptables;
using MalbersAnimations.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;


namespace MalbersAnimations.IK
{
    [System.Serializable]
    public class IKSet
    {
        public StringReference name;

        public string Name => name.Value;


        public bool active = true;

        [Tooltip("Smoothly Enable the IK Set Weight")]
        [Min(0)] public float EnableTime = 0.0f;

        [Tooltip("Smoothly Disable the IK Set Weight")]
        [Min(0)] public float DisableTime = 0.25f;

        [Tooltip("Draw the Gizmos and Scene View handles of every IK and Weight Processor of this Set. Global switch for the whole Set")]
        public bool Gizmos = false;

        [Range(0f, 1f)]
        [Tooltip("Weight of the IK Set")]
        [SerializeField] private float weight = 1f;

        /// <summary>Multiplier applied on top of the IK Manager Scale Multiplier to every position offset of this Set's Processors</summary>
        [Min(0.0001f), Tooltip("Multiplies every position offset of this Set's IK Processors, on top of the IK Manager Scale Multiplier.\n" +
            "E.g. a Carry Box Set can use the scale of the box so the hands adjust to smaller or bigger boxes.\nRotation offsets are not affected")]
        public float ScaleMultiplier = 1f;

        [Tooltip("Use this Targets array to assign IK goals, Targets or Transform References to the IK Processors")]
        public TransformReference[] Targets;


        [Tooltip("Clears all Targets on the Set if the Set gets disabled")]
        public bool ClearTargetsOnDisable = false;

        ////Cache the values of the Targets right after animation and before IK
        //public TransformValues[] CacheTargets { get; set; }

        [Tooltip("Reference for the Aimer Component to get Directions")]
        public Aim aimer;

        [SerializeReference]
        public List<IKProcessor> IKProcesors = new();


        [SerializeReference]//, SubclassSelector]
        public List<WeightProcessor> weightProcessors = new();

        [HideInInspector] public int SelectedIKProcessor; // Inspector Only!!


        [Tooltip("Lerp the Weight of the IK Set. Set the value to zero to ignore lerping")]
        [Min(0)] public float LerpWeight = 5f;

        public FloatEvent OnWeightChanged = new();
        public UnityEvent OnSetEnable = new();
        public UnityEvent OnSetDisable = new();

        public float FinalWeight { get; private set; }

        public int CurrentState { get; private set; }

        public int CurrentStance { get; private set; }

        ///// <summary> Reference for the Animator component </summary>
        //public Animator Animator { get; set; }

        /// <summary>  Reference for Setting the Owner to do Coroutine stuffs</summary>
        public IKManager Owner { get; set; }

        public AnimationCurve EnterLerp = new(new Keyframe(0, 0), new Keyframe(1, 1));
        public AnimationCurve ExitLerp = new(new Keyframe(0, 0), new Keyframe(1, 1));

        /// <summary> Shader Variables between IK Processors</summary>
        public Dictionary<string, object> sharedVars { get; set; } = new();

        public List<IKProcessor> Processors => IKProcesors;

        public float Weight
        {
            get => weight;
            set
            {
                weight = value;
                // Debug.Log($"weight: {weight}"); 
            }
        }

        public virtual void OnEnable(Animator anim, HashSet<int> animParams)
        {
            for (int i = 0; i < weightProcessors.Count; i++)
            {
                weightProcessors[i].OnEnable(this, anim);
            }


            for (int i = 0; i < Processors.Count; i++)
            {
                Processors[i].OnEnable(this, anim, i);
            }
        }

        public virtual void OnDisable(Animator anim, HashSet<int> animParams)
        {
            IsFading = false; //The IK Manager stops every coroutine right after, so no fade survives this


            for (int i = 0; i < weightProcessors.Count; i++)
            {
                weightProcessors[i].OnDisable(this, anim);
            }

            for (int i = 0; i < Processors.Count; i++)
            {
                Processors[i].OnDisable(this, anim, i);
            }
        }


        public virtual void Initialize(IKManager owner)
        {
            Targets ??= new TransformReference[0]; //Make sure the Target list is not Null
            Owner = owner; //Cache the Owner for Coroutines

            if (aimer == null) aimer = owner.GetComponent<Aim>(); //Cache the Aimer Reference

            FinalWeight = 0; //Initialize the Cache Weight on zero

            for (int i = 0; i < Processors.Count; i++)
            {
                var processor = Processors[i];

                if (processor != null)
                {
                    processor.MigrateAnimParameter(); //MWC — pull the legacy single Anim Parameter into the array
                    processor.AnimParameterHashes = TryAnimParameters(processor.AnimParameters, owner.animatorHashParams); //MWC — Store which anim Params can be found.
                    processor.Start(this, owner.animator, i);
                    processor.FadeWeight = Weight; //Local fades start where the Set Weight is
                    processor.FinalWeight = 0;
                }
            }
        }


        //Send 0 if the Animator does not contain
        public int TryAnimParameter(string param, HashSet<int> animParams)
        {
            var AnimHash = Animator.StringToHash(param);
            return animParams.Contains(AnimHash) ? AnimHash : 0;
        }

        // MWC — array version. Empty names and names the Animator does not have become 0, which the Processor skips.
        /// <summary> Resolves every Anim Parameter name of a Processor into its Animator hash </summary>
        public int[] TryAnimParameters(string[] parameters, HashSet<int> animParams)
        {
            if (parameters == null || parameters.Length == 0) return new int[0];

            var hashes = new int[parameters.Length];

            for (int i = 0; i < parameters.Length; i++)
                hashes[i] = string.IsNullOrEmpty(parameters[i]) ? 0 : TryAnimParameter(parameters[i], animParams);

            return hashes;
        }

        public void CacheValues(Animator anim)
        {
            if (active)
            {
                for (int i = 0; i < IKProcesors.Count; i++)
                {
                    var processor = Processors[i];
                    processor.CacheValue(this, anim, i);
                }

                //for (int i = 0; i < Targets.Length; i++)
                //{
                //    if (Targets[i] != null && Targets[i].Value != null)
                //        CacheTargets[i] = new TransformValues(Targets[i].Value);
                //}
            }
        }

        public void OnAnimatorIK(Animator anim, float GlobalWeight, float deltaTime, int LayerIndex)
        {
            DoProcessor(anim, GlobalWeight, deltaTime, true, LayerIndex);
        }

        public void LateUpdate(Animator anim, float GlobalWeight, float deltaTime)
        {
            DoProcessor(anim, GlobalWeight, deltaTime, false, 0);
        }

        protected virtual void DoProcessor(Animator anim, float GlobalWeight, float deltaTime, bool OnAnimatorIK, int LayerIndex)
        {
            if (active && anim != null)
            {
                InAnimatorIKPass = OnAnimatorIK; //MWC — phase of this pass, read by the Processors' per tick Condition cache

                float preWeight = GetWeightProcessor(GlobalWeight, anim);

                //MWC — snap the tails ONCE, before any Processor reads the weight. It used to happen inside the loop
                //(and only when a Processor already had weight), so the first Processor of a pass ran with the
                //un-snapped value while the ones after it got the snapped one.
                if (FinalWeight > 0.999f) FinalWeight = 1;
                else if (FinalWeight < 0.001f) FinalWeight = 0;

                for (int i = 0; i < Processors.Count; i++)
                {
                    var processor = Processors[i];

                    if (processor.Active)
                    {
                        //A Processor with its own Enable/Disable Time uses its own smoothed weight instead of the Set one
                        var IKProcessorWeight = (processor.HasLocalFadeTime ? processor.FinalWeight : FinalWeight) * processor.Weight;

                        IKProcessorWeight *= processor.GetProcessorAnimWeight(anim); //Process Local Weight

                        IKProcessorWeight *= processor.GetProcessorConditionWeight(this, anim); //MWC — Local Conditions of the Processor (cached per tick + phase)

                        if (IKProcessorWeight > 0)
                        {
                            if (OnAnimatorIK)
                                processor.OnAnimatorIK(this, anim, i, IKProcessorWeight, LayerIndex); // Process first the IK Logic after the weight
                            else
                                processor.LateUpdate(this, anim, i, IKProcessorWeight); // Process first the IK Logic after the weight
                        }
                    }
                }

                //MWC — advance the Set weight ONCE per tick. This used to sit inside the loop, so the lerp ran once per
                //ACTIVE Processor: a Set with 4 Processors reached its target ~4x faster than its authored [Lerp Weight]
                //(and the ramp changed speed whenever a Processor was toggled). A Set whose Processors were all
                //inactive never advanced at all, so its weight stayed frozen at the last value.
                //DoProcessor also runs TWICE per tick (the OnAnimatorIK pass and the LateUpdate pass), hence the guard:
                //without it the ramp still took two steps per tick and stayed twice as fast as authored.
                if (m_LastWeightTick != CurrentTick)
                {
                    m_LastWeightTick = CurrentTick;
                    GetFinalWeight(preWeight, deltaTime);
                    UpdateLocalFadeWeights(GlobalWeight, anim, deltaTime);
                }
            }
        }

        /// <summary>Advances the smoothed weight of every Processor that has its own Enable/Disable Time.</summary>
        private void UpdateLocalFadeWeights(float GlobalWeight, Animator anim, float deltaTime)
        {
            float baseWeight = -1f; //Set weight without the Set Weight (fade) part. Only computed when a Processor needs it

            for (int i = 0; i < Processors.Count; i++)
            {
                var processor = Processors[i];

                if (processor == null || !processor.HasLocalFadeTime) continue;

                if (!IsFading) processor.FadeWeight = Weight; //Outside a fade the local fade follows the Set Weight

                if (baseWeight < 0) baseWeight = GetWeightProcessor(GlobalWeight, anim, 1f);

                var target = baseWeight * processor.FadeWeight;
                var result = LerpWeight > 0 ? Mathf.Lerp(processor.FinalWeight, target, deltaTime * LerpWeight) : target;

                if (result > 0.999f) result = 1;
                else if (result < 0.001f) result = 0;

                processor.FinalWeight = result;
            }
        }

        protected virtual float GetWeightProcessor(float GlobalWeight, Animator anim) => GetWeightProcessor(GlobalWeight, anim, Weight);

        /// <summary>Runs the Weight Processors starting from [startWeight] × [GlobalWeight].</summary>
        protected virtual float GetWeightProcessor(float GlobalWeight, Animator anim, float startWeight)
        {
            float preWeight = startWeight * GlobalWeight;

            if (weightProcessors != null)
            {
                for (int i = 0; i < weightProcessors.Count; i++)
                {
                    if (weightProcessors[i].Active)
                    {
                        var result = weightProcessors[i].Process(this, anim, preWeight);
                        //Invert the weight
                        if (weightProcessors[i].Invert) result = (1 - result);

                        preWeight *= result;

                        if (preWeight <= 0.001f) return 0; //If the weight is too low then return 0 and don't continue processing the IK Processors (this is to avoid unnecessary calculations)
                    }
                }
            }
            return preWeight;
        }

        //MWC — Tick the Set weight was last advanced on. A tick is the render frame in the Normal update mode, and the
        //physics step when the Animator solves on FixedUpdate: several physics steps can share one render frame and
        //each of them is a full IK pass, so Time.frameCount would swallow all but the first of them.
        private double m_LastWeightTick = -1;

        /// <summary>Id of the IK tick in progress (render frame, or physics step when the Animator is Fixed)</summary>
        internal double CurrentTick => Owner != null && Owner.AnimatePhysics ? Time.fixedTimeAsDouble : Time.frameCount;

        //MWC — Phase of the pass in progress, so the Processors can cache per tick WITHOUT reusing the answer of the
        //Animator update in LateUpdate (other components' LateUpdate runs in between and can change what a Condition reads).
        /// <summary>True while the pass in progress is an Animator IK-Pass, false while it is the LateUpdate pass.</summary>
        internal bool InAnimatorIKPass { get; private set; }

        private void GetFinalWeight(float finalWeight, float deltaTime)
        {
            if (FinalWeight == finalWeight) return; //If the final weight is the same as the current weight then ignore the rest

            //finalWeight *= processor.GetProcessorAnimWeight(anim); //Process the Anim Weight

            FinalWeight = LerpWeight > 0 ? Mathf.Lerp(FinalWeight, finalWeight, deltaTime * LerpWeight) : finalWeight; //Lerp when the LerpWeight is higher than 0

            OnWeightChanged.Invoke(FinalWeight);
        }

        public virtual void Enable(bool value)
        {
            //Clear the Coroutine it one was enabled
            if (C_EnableSmooth != null) Owner.StopCoroutine(C_EnableSmooth);

            C_EnableSmooth = value ? EnableSmooth() : DisableSmooth(); //Set Enable or Disable Smooth Coroutine

            if (Owner.gameObject.activeInHierarchy && Owner.enabled)
                Owner.StartCoroutine(C_EnableSmooth);
            else
                IsFading = false; //The coroutine never runs, so no fade is in progress
        }

        /// <summary>True while the Enable or Disable fade of the Set is running.</summary>
        public bool IsFading { get; private set; }

        /// <summary>Value of a [time] long fade from [from] to [to] after [elapsed] seconds.</summary>
        private static float FadeStep(float from, float to, float elapsed, float time, AnimationCurve curve)
            => (time <= 0 || elapsed >= time) ? to : Mathf.Lerp(from, to, curve.Evaluate(elapsed / time));

        /// <summary>Fade time of a Processor: its own Enable/Disable Time, or the Set one when it is 0.</summary>
        private float ProcessorFadeTime(IKProcessor processor, bool enable)
        {
            var local = enable ? processor.EnableTime : processor.DisableTime;
            return local > 0 ? local : (enable ? EnableTime : DisableTime);
        }

        /// <summary>Starts a fade: stores the start values and returns the longest fade time of the Set and its Processors.</summary>
        private float BeginFade(bool enable)
        {
            IsFading = true;
            var maxTime = enable ? EnableTime : DisableTime;

            for (int i = 0; i < Processors.Count; i++)
            {
                var processor = Processors[i];
                if (processor == null || !processor.HasLocalFadeTime) continue;

                processor.FadeStart = processor.FadeWeight;
                maxTime = Mathf.Max(maxTime, ProcessorFadeTime(processor, enable));
            }
            return maxTime;
        }

        /// <summary>Moves the Set Weight and every local Processor fade towards [target]. Returns true when all of them reached it.</summary>
        private bool StepFade(float setStart, float target, float elapsed, bool enable)
        {
            var curve = enable ? EnterLerp : ExitLerp;
            Weight = FadeStep(setStart, target, elapsed, enable ? EnableTime : DisableTime, curve);
            bool done = Weight == target;

            for (int i = 0; i < Processors.Count; i++)
            {
                var processor = Processors[i];
                if (processor == null || !processor.HasLocalFadeTime) continue;

                processor.FadeWeight = FadeStep(processor.FadeStart, target, elapsed, ProcessorFadeTime(processor, enable), curve);
                done &= processor.FadeWeight == target;
            }
            return done;
        }

        /// <summary>Ends a fade: snaps the Set Weight and every local Processor fade to [target].</summary>
        private void EndFade(float target)
        {
            Weight = target;

            for (int i = 0; i < Processors.Count; i++)
                if (Processors[i] != null) Processors[i].FadeWeight = target;

            IsFading = false;
        }



        public virtual void SetWeight(bool value)
        {
            if (!active) return; //Ignore if the set is not active

            Weight = value ? 1 : 0;
        }

        /// <summary>Sets the Scale Multiplier of this Set (values of zero or below are ignored)</summary>
        public virtual void SetScaleMultiplier(float value)
        {
            if (value > 0) ScaleMultiplier = value;
        }

        private IEnumerator C_EnableSmooth;

        private IEnumerator EnableSmooth()
        {
            var elapsedTime = 0f;
            var startWeight = Weight;
            active = true;
            var maxTime = BeginFade(true); //Longest of the Set Enable Time and the Processors' local Enable Time

            OnSetEnable.Invoke();

            while (maxTime > 0 && elapsedTime <= maxTime && !StepFade(startWeight, 1, elapsedTime, true))
            {
                elapsedTime += Time.deltaTime;
                yield return null;
            }
            EndFade(1);

            yield return null;
        }


        private IEnumerator DisableSmooth()
        {
            var elapsedTime = 0f;
            var startWeight = Weight;
            var maxTime = BeginFade(false); //Longest of the Set Disable Time and the Processors' local Disable Time

            while (maxTime > 0 && elapsedTime <= maxTime && !StepFade(startWeight, 0, elapsedTime, false))
            {
                elapsedTime += Time.deltaTime;
                yield return null;
            }

            EndFade(0);
            yield return null;

            if (ClearTargetsOnDisable) //Clear all targets if the IK was disabled
            {
                var length = Targets.Length;
                Targets = new TransformReference[length];
            }

            OnSetDisable.Invoke();
            active = false;
        }

        public virtual void SetTarget(Transform target, int index)
        {
            Targets[index] = target;
        }

        public virtual void ClearTarget(int index)
        {
            Targets[index].Value = null;
        }

        public virtual void ClearAllTargets()
        {
            for (int i = 0; i < Targets.Length; i++)
                Targets[i] = null;
        }

        public virtual void SetTargets(Transform[] newTargets)
        {
            Targets = new TransformReference[newTargets.Length];
            // CacheTargets = new TransformValues[newTargets.Length];

            for (int i = 0; i < Targets.Length; i++)
            {
                if (newTargets[i] != null)
                    Targets[i] = new(newTargets[i]);
            }
        }


        internal void Processor_SetEnable(string processor, bool value)
        {
            for (int i = 0; i < Processors.Count; i++)
            {
                if (Processors[i].name.Contains(processor))
                {
                    Processors[i].Active = value;
                    break;
                }
            }
        }

        internal void Verify(IKManager manager, Animator animator)
        {
            for (int i = 0; i < Processors.Count; i++)
                Processors[i]?.Verify(manager, this, animator, i);
        }

        internal void OnValidate(IKManager iKManager)
        {
            for (int i = 0; i < Processors.Count; i++)
            {
                Processors[i]?.OnValidate(iKManager, this);
            }
        }
    }
}