// Last Change: 12/3/2026 12:15pm
using MalbersAnimations.Scriptables;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MalbersAnimations.IK
{
    [System.Serializable]
    [AddTypeMenu("Humanoid/IK Goal RayCast")]
    public class HumanIKGoalRayCast : IKProcessorOnAnimIK
    {
        [Tooltip("Target to to lock any of the limbs ")]
        public AvatarIKGoal goal;

        public RangedFloat RayDistance = new(0.5f, 2);
        public LayerReference HitMask = new(1);
        public AxisDirection direction = AxisDirection.Forward;
        public override bool RequireTargets => false;

        [Tooltip("Use the Target assigned as the Origin of the RayCast")]
        public bool UseTagAsOrigin = false;

        [Hide(nameof(UseTagAsOrigin))]
        public IKTag Origin;

        public bool position = true;
        [Hide(nameof(position))]
        public float NormalOffset;
        public bool rotation = true;
        [Hide(nameof(rotation))]
        public Vector3 Offset;

        private Transform RootBone;

        public Vector3 Direction(Animator anim)
        {
            return direction switch
            {
                AxisDirection.None => Vector3.zero,
                AxisDirection.Right => anim.transform.right,
                AxisDirection.Left => -anim.transform.right,
                AxisDirection.Up => anim.transform.up,
                AxisDirection.Down => -anim.transform.up,
                AxisDirection.Forward => anim.transform.forward,
                AxisDirection.Backward => -anim.transform.forward,
                _ => Vector3.zero,
            };
        }

        public Vector3 NormalFromDirection(Animator anim)
        {
            return direction switch
            {
                AxisDirection.None => Vector3.up,
                AxisDirection.Right => anim.transform.forward,
                AxisDirection.Left => -anim.transform.forward,
                AxisDirection.Up => anim.transform.right,
                AxisDirection.Down => -anim.transform.right,
                AxisDirection.Forward => anim.transform.up,
                AxisDirection.Backward => -anim.transform.up,
                _ => Vector3.up,
            };
        }
        public override void Start(IKSet set, Animator anim, int index)
        {
            //Cache the RootBone in the Local Vars 
            switch (goal)
            {
                case AvatarIKGoal.LeftFoot:
                    Bone = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                    RootBone = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                    break;
                case AvatarIKGoal.RightFoot:
                    Bone = anim.GetBoneTransform(HumanBodyBones.RightFoot);
                    RootBone = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                    break;
                case AvatarIKGoal.LeftHand:
                    Bone = anim.GetBoneTransform(HumanBodyBones.LeftHand);
                    RootBone = anim.GetBoneTransform(HumanBodyBones.LeftShoulder);
                    break;
                case AvatarIKGoal.RightHand:
                    Bone = anim.GetBoneTransform(HumanBodyBones.RightHand);
                    RootBone = anim.GetBoneTransform(HumanBodyBones.RightShoulder);
                    break;
                default: break;
            }
        }

        /// <summary>Aligns the IK Goal to the surface the Ray hits, weighted by the hit distance inside the Ray Distance range</summary>
        public override void OnAnimatorIK(IKSet set, Animator anim, int index, float weight)
        {
            if (Bone == null) return;

            var Dir = this.Direction(anim);
            var MinDistDir = Dir * RayDistance.Min;

            // var NormalV = NormalFromDirection(anim); //Get the Normal Vector

            Vector3 StartPoint;

            if (UseTagAsOrigin)
            {
                //Was set.Targets[TargetIndex], which ignored the Origin Tag (and went out of range: this Processor needs no Targets).
                //Resolved every pass, not cached in Start: the Origin is a Global Target that IK Reactions can set or clear at runtime
                var origin = GetTarget(set, Origin);
                if (origin == null) return;
                StartPoint = origin.position;
            }
            else
            {
                if (RootBone == null) return;
                StartPoint = MTools.ClosestPointOnPlane(RootBone.position, Dir, Bone.position);
            }

            MDebug.DrawWireSphere(StartPoint, Color.magenta, 0.025f);
            MDebug.DrawWireSphere(Bone.position, Color.white, 0.025f);
            MDebug.DrawRay(StartPoint, MinDistDir, Color.green);
            MDebug.DrawRay(StartPoint + MinDistDir, Dir * RayDistance.Difference, Color.red);

            Vector3 Hit;
            Quaternion Normal;

            if (Physics.Raycast(StartPoint, Dir, out var hit, RayDistance.maxValue, HitMask, QueryTriggerInteraction.Ignore))
            {
                Hit = hit.point;
                MDebug.DrawWireSphere(StartPoint, Color.green, 0.04f);

                weight *= hit.distance.CalculateRangeWeight(RayDistance.Min, RayDistance.Max); //Get the Average Hit

                MDebug.DrawRay(Hit, hit.normal * 0.2f, Color.yellow);

                Quaternion AlignRot = Quaternion.FromToRotation(-Dir, hit.normal);  //Calculate the orientation to Terrain 
                AlignRot = Quaternion.Inverse(Bone.rotation) * AlignRot; //Convert the rotation to Local
                                                                         // AlignRot = Quaternion.Inverse(AlignRot); //Convert the rotation to Local
                Quaternion Target = anim.rootRotation * Bone.rotation * AlignRot * Quaternion.Euler(Offset);


                Normal = Target;

                Hit += (hit.normal * (NormalOffset * OffsetScale(set))); //IK Manager Scale Multiplier
            }
            else
            {
                return;
            }

            if (position)
            {
                anim.SetIKPositionWeight(goal, weight);
                anim.SetIKPosition(goal, Hit);
            }
            if (rotation)
            {
                anim.SetIKRotationWeight(goal, weight);
                anim.SetIKRotation(goal, Normal);
            }
        }

        public override void Verify(IKManager manager, IKSet set, Animator animator, int index)
        {
            if (UseTagAsOrigin)
            {
                if (Origin == null)
                    Debug.LogWarning($"The IK Set <B>[{set.Name}]</B> has no Origin Tag set for the [IK Processor: {name}]" +
                        $"Please add a Tag in Origin and a reference in the [Targets Global] list .", animator);
            }
            else
                Debug.Log($"<B>[IK Processor: {name}][HumanIK Goal RayCast]</B>  <color=yellow>[OK]</color>");
        }

        public override void OnDrawGizmos(IKManager manager, IKSet IKSet, Animator anim, float weight)
        {
            if (IKSet.Gizmos)
            {
                var Dir = this.Direction(anim);

                if (!Application.isPlaying)
                {
                    //Same Ray start as OnAnimatorIK, so the Gizmo and the Scene handles sit on the Ray that is cast
                    if (!TryGetRayStart(IKSet, anim, Dir, out var StartPosition)) return;

                    Gizmos.color = Color.green;
                    MDebug.GizmoRay(StartPosition, Dir * RayDistance.Min, 2);
                    Gizmos.DrawSphere(StartPosition, 0.02f);
                    Gizmos.color = Color.red;
                    MDebug.GizmoRay(StartPosition + Dir * RayDistance.Min, Dir * (RayDistance.Difference), 2);
                    Gizmos.DrawSphere(StartPosition + Dir * RayDistance.Max, 0.02f);
                }
            }
        }

        /// <summary>Bone the Ray is projected from: the Upper Leg for the feet, the Shoulder for the hands (same as Start)</summary>
        private static Transform GetRootBone(Animator anim, AvatarIKGoal goal) => goal switch
        {
            AvatarIKGoal.LeftFoot => anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
            AvatarIKGoal.RightFoot => anim.GetBoneTransform(HumanBodyBones.RightUpperLeg),
            AvatarIKGoal.LeftHand => anim.GetBoneTransform(HumanBodyBones.LeftShoulder),
            AvatarIKGoal.RightHand => anim.GetBoneTransform(HumanBodyBones.RightShoulder),
            _ => null,
        };

        /// <summary>Bone driven by the IK Goal</summary>
        private static Transform GetGoalBone(Animator anim, AvatarIKGoal goal) => goal switch
        {
            AvatarIKGoal.LeftFoot => anim.GetBoneTransform(HumanBodyBones.LeftFoot),
            AvatarIKGoal.RightFoot => anim.GetBoneTransform(HumanBodyBones.RightFoot),
            AvatarIKGoal.LeftHand => anim.GetBoneTransform(HumanBodyBones.LeftHand),
            AvatarIKGoal.RightHand => anim.GetBoneTransform(HumanBodyBones.RightHand),
            _ => null,
        };

        /// <summary>World point the Ray starts from, mirroring OnAnimatorIK. False when a bone or the Origin is missing</summary>
        private bool TryGetRayStart(IKSet set, Animator anim, Vector3 dir, out Vector3 start)
        {
            start = default;

            if (UseTagAsOrigin)
            {
                //Play Mode reads the live Global Targets (same lookup as OnAnimatorIK); Edit Mode has no dictionary yet, so it reads the list
                var origin = set.Owner == null ? null
                    : Application.isPlaying ? GetTarget(set, Origin) : set.Owner.List_GlobalTarget_GetTagValue(Origin);

                if (origin == null) return false;
                start = origin.position;
                return true;
            }

            var root = GetRootBone(anim, goal);
            var bone = GetGoalBone(anim, goal);
            if (root == null || bone == null) return false;

            start = MTools.ClosestPointOnPlane(root.position, dir, bone.position);
            return true;
        }

#if UNITY_EDITOR
        /// <summary>World rotation the drag started from (see the Rotation Offset handle)</summary>
        private Quaternion m_RotateStartWorld = Quaternion.identity;

        /// <summary>Rotation fed to Handles.RotationHandle: the gizmo frame while idle, the handle's own last result during a drag</summary>
        private Quaternion m_HandleRot = Quaternion.identity;

        /// <summary>World rotation that, multiplied by [Offset], is the IK Goal rotation. Mirrors OnAnimatorIK</summary>
        private static Quaternion GetAlignBase(Animator anim, Vector3 dir, Vector3 normal)
        {
            //OnAnimatorIK: rootRotation * Bone * Inverse(Bone) * FromTo * Offset. Edit Mode has no evaluated root, the transform stands in
            var root = Application.isPlaying ? anim.rootRotation : anim.transform.rotation;
            return root * Quaternion.FromToRotation(-dir, normal);
        }

        /// <summary>Euler angles wrapped to -180..180 so the inspector shows -10 instead of 350</summary>
        private static Vector3 WrapAngles(Vector3 e) => new(Mathf.DeltaAngle(0, e.x), Mathf.DeltaAngle(0, e.y), Mathf.DeltaAngle(0, e.z));

        /// <summary>Slider along the Ray for one of the Ray Distances. Returns the new distance, clamped to [min, max]</summary>
        private static float DistanceSlider(Object target, string label, Vector3 start, Vector3 dir, float value, Color color, float min, float max)
        {
            var pos = start + dir * value;
            Handles.color = color;
            Handles.Label(pos, $"  {label} {value:F2}");

            using (var cc = new EditorGUI.ChangeCheckScope())
            {
                var newPos = Handles.Slider(pos, dir, HandleUtility.GetHandleSize(pos) * 0.08f, Handles.SphereHandleCap, 0f);

                if (!cc.changed) return value;

                Undo.RecordObject(target, $"Change Ray {label} Distance");
                EditorUtility.SetDirty(target);
                return Mathf.Clamp(Vector3.Dot(newPos - start, dir), min, max);
            }
        }

        /// <summary>Scene handles: Move tool = Min/Max Distance and Normal Offset sliders, Rotate tool = Rotation Offset</summary>
        internal override void OnSceneGUI(IKSet set, Animator anim, Object Target, int index)
        {
            if (!set.Gizmos || anim == null || !anim.isHuman) return;

            var dir = Direction(anim);
            if (dir == Vector3.zero || !TryGetRayStart(set, anim, dir, out var start)) return;

            //Surface the Ray finds right now. Without one the Goal is previewed at Max Distance, facing back along the Ray
            var found = Physics.Raycast(start, dir, out var hit, RayDistance.Max, HitMask, QueryTriggerInteraction.Ignore);
            var surface = found ? hit.point : start + dir * RayDistance.Max;
            var normal = found ? hit.normal : -dir;

            //Normal Offset is scaled by the IK Manager/Set Scale Multiplier; the handle shows it scaled and a drag divides it back
            var scale = OffsetScale(set);
            var goalPoint = position ? surface + normal * (NormalOffset * scale) : surface;

            Handles.color = found ? Color.yellow : Color.gray;
            Handles.DrawWireDisc(surface, normal, HandleUtility.GetHandleSize(surface) * 0.15f);
            if (position) Handles.DrawDottedLine(surface, goalPoint, 4f);

            if (Tools.current == Tool.Move)
            {
                RayDistance.Min = DistanceSlider(Target, "Min", start, dir, RayDistance.Min, Color.green, 0f, RayDistance.Max);
                RayDistance.Max = DistanceSlider(Target, "Max", start, dir, RayDistance.Max, Color.red, RayDistance.Min, float.MaxValue);

                if (position)
                {
                    Handles.color = Color.cyan;
                    Handles.Label(goalPoint, $"  Normal Offset {NormalOffset:F3}");

                    using (var cc = new EditorGUI.ChangeCheckScope())
                    {
                        var newPos = Handles.Slider(goalPoint, normal, HandleUtility.GetHandleSize(goalPoint) * 0.06f, Handles.CubeHandleCap, 0f);

                        if (cc.changed && scale > 0f)
                        {
                            Undo.RecordObject(Target, "Change Normal Offset");
                            NormalOffset = Vector3.Dot(newPos - surface, normal) / scale;
                            EditorUtility.SetDirty(Target);
                        }
                    }
                }
            }
            else if (Tools.current == Tool.Rotate && rotation)
            {
                var Base = GetAlignBase(anim, dir, normal);
                var currentWorld = Base * Quaternion.Euler(Offset);

                // The axis rings return the TOTAL rotation since the drag began, the free-rotate center the INCREMENT.
                // Feeding the handle its own last result during a drag makes both accumulate into "total since drag start",
                // applied to the rotation captured when the drag began. While idle the frame re-syncs every repaint.
                var local = Tools.pivotRotation == PivotRotation.Local;

                if (GUIUtility.hotControl == 0)
                {
                    m_RotateStartWorld = currentWorld;
                    m_HandleRot = local ? currentWorld : Quaternion.identity;
                }

                using (var cc = new EditorGUI.ChangeCheckScope())
                {
                    var NewRotation = Handles.RotationHandle(m_HandleRot, goalPoint);

                    if (cc.changed)
                    {
                        m_HandleRot = NewRotation;

                        Undo.RecordObject(Target, "Change Rotation Offset");
                        var delta = local ? NewRotation * Quaternion.Inverse(m_RotateStartWorld) : NewRotation; //World-space total since drag start
                        Offset = WrapAngles((Quaternion.Inverse(Base) * (delta * m_RotateStartWorld)).eulerAngles);
                        EditorUtility.SetDirty(Target);
                    }
                }
            }
        }
#endif
    }
}
