// Last Change: 12/7/2026 11:20pm
using MalbersAnimations.Scriptables;
using UnityEngine;

namespace MalbersAnimations.IK
{
    /// <summary>Keeps a hand or foot out of a surface: sphere casts from the body to the final limb pose and pulls the limb back with a two bone solve in LateUpdate</summary>
    /// <remarks>
    /// Works on the FINAL bones (after the Animator, every layer and the Avatar IK), never on the Avatar IK Goals:
    /// a retargeted humanoid clip stores its goals at the SOURCE rig's hand, which can sit 10cm away from where this
    /// character's hand really is, so driving the goal moved the whole hand instead of only pushing it out.
    /// </remarks>
    [System.Serializable]
    [AddTypeMenu("Humanoid/IK Goal Push Out (Surface)")]
    public class HumanIKGoalPushOut : IKProcessor
    {
        /// <summary>Limb kept out of the surface</summary>
        [Tooltip("Limb kept out of the surface")]
        public AvatarIKGoal goal = AvatarIKGoal.LeftHand;

        /// <summary>Layers of the surfaces the limb cannot go through</summary>
        [Tooltip("Layers of the surfaces the limb cannot go through")]
        public LayerReference HitMask = new(1);

        /// <summary>Direction from the body toward the surface, relative to the character</summary>
        [Tooltip("Direction from the body toward the surface, relative to the character (Forward for a wall the character is facing)")]
        public AxisDirection direction = AxisDirection.Forward;

        /// <summary>Minimum distance kept between the wrist (or ankle) and the surface</summary>
        [Tooltip("Minimum distance kept between the wrist (or ankle) and the surface. Scaled by the IK Manager/Set Scale Multiplier")]
        [Min(0.001f)] public float Thickness = 0.04f;

        /// <summary>Also keep the fingers (or toes) out of the surface</summary>
        [Tooltip("Also keep the middle finger (or the toes) out of the surface. The whole hand is moved back by the deepest of the two")]
        public bool CheckFingers = true;

        /// <summary>Minimum distance kept between the middle finger (or toes) and the surface</summary>
        [Tooltip("Minimum distance kept between the middle finger (or the toes) and the surface. Scaled by the IK Manager/Set Scale Multiplier")]
        [Hide(nameof(CheckFingers))]
        [Min(0.001f)] public float FingerThickness = 0.015f;

        /// <summary>Extra distance the casts start behind the shoulder (or hip) plane, so they never start inside the surface</summary>
        [Tooltip("Extra distance the casts start behind the shoulder (or hip) plane, so they never start inside the surface. Scaled by the IK Manager/Set Scale Multiplier")]
        [Min(0f)] public float BackDistance = 0.1f;

        public override bool RequireTargets => false;

        /// <summary>Upper arm (or upper leg): root of the two bone chain, and the plane the casts start from</summary>
        private Transform m_Upper;
        /// <summary>Forearm (or lower leg): middle of the two bone chain</summary>
        private Transform m_Lower;
        /// <summary>Middle finger (or toes): extra probe point</summary>
        private Transform m_Finger;

        /// <summary>Cast direction in world space</summary>
        public Vector3 Direction(Animator anim) => direction switch
        {
            AxisDirection.Right => anim.transform.right,
            AxisDirection.Left => -anim.transform.right,
            AxisDirection.Up => anim.transform.up,
            AxisDirection.Down => -anim.transform.up,
            AxisDirection.Forward => anim.transform.forward,
            AxisDirection.Backward => -anim.transform.forward,
            _ => Vector3.zero,
        };

        /// <summary>Caches the limb chain of the goal</summary>
        public override void Start(IKSet set, Animator anim, int index)
        {
            GetChain(anim, goal, out m_Upper, out m_Lower, out var end, out m_Finger);
            Bone = end;
        }

        /// <summary>Measures how deep the final limb pose is in the surface and pulls the limb back by that much</summary>
        public override void LateUpdate(IKSet set, Animator anim, int index, float weight)
        {
            if (weight <= 0f || m_Upper == null || m_Lower == null || Bone == null) return;

            var dir = Direction(anim);
            if (dir == Vector3.zero) return;

            var scale = OffsetScale(set);
            var back = BackDistance * scale;

            var push = Penetration(Bone.position, Thickness * scale, dir, back);

            if (CheckFingers && m_Finger != null)
                push = Mathf.Max(push, Penetration(m_Finger.position, FingerThickness * scale, dir, back));

            if (push <= 0f) return;

            //Continuous at the contact (push 0 = no change), so the full weight never pops
            SolveTwoBone(m_Upper, m_Lower, Bone, Bone.position - dir * (push * weight));
        }

        /// <summary>How far a point must move back (against dir) to keep [radius] off the surface. 0 when it is clear</summary>
        private float Penetration(Vector3 point, float radius, Vector3 dir, float back)
        {
            //Start on the shoulder (hip) plane, level with the point: the body is always outside the surface
            var start = MTools.ClosestPointOnPlane(m_Upper.position, dir, point) - dir * back;
            var dist = Vector3.Dot(point - start, dir);
            if (dist <= 0f) return 0f;

            if (Physics.SphereCast(start, radius, dir, out var hit, dist, HitMask, QueryTriggerInteraction.Ignore))
            {
                MDebug.DrawWireSphere(start + dir * hit.distance, Color.yellow, radius);
                MDebug.DrawRay(hit.point, hit.normal * 0.1f, Color.yellow);
                return dist - hit.distance;
            }

            MDebug.DrawRay(start, dir * dist, Color.green);
            return 0f;
        }

        /// <summary>Two bone solve that moves [end] to [target], keeping the bend plane of the pose and the end bone's world rotation</summary>
        private static void SolveTwoBone(Transform upper, Transform lower, Transform end, Vector3 target)
        {
            var endRot = end.rotation;

            var a = upper.position;
            var b = lower.position;
            var c = end.position;

            float upperLen = Vector3.Distance(a, b);
            float lowerLen = Vector3.Distance(b, c);
            if (upperLen < 0.0001f || lowerLen < 0.0001f) return;

            float d = Mathf.Clamp(Vector3.Distance(a, target), Mathf.Abs(upperLen - lowerLen) + 0.0001f, upperLen + lowerLen - 0.0001f);

            //1. Elbow (knee): open or close it to the angle that gives the wanted reach, around the pose's own bend axis
            var ba = a - b;
            var bc = c - b;
            var bendAxis = Vector3.Cross(ba, bc);

            if (bendAxis.sqrMagnitude > 0.000001f)
            {
                float current = Vector3.Angle(ba, bc);
                float wanted = Mathf.Acos(Mathf.Clamp((upperLen * upperLen + lowerLen * lowerLen - d * d) / (2f * upperLen * lowerLen), -1f, 1f)) * Mathf.Rad2Deg;
                lower.rotation = Quaternion.AngleAxis(wanted - current, bendAxis.normalized) * lower.rotation;
            }

            //2. Shoulder (hip): swing the chain so the end lands on the target
            var toEnd = end.position - a;
            var toTarget = target - a;
            if (toEnd.sqrMagnitude > 0.000001f && toTarget.sqrMagnitude > 0.000001f)
                upper.rotation = Quaternion.FromToRotation(toEnd, toTarget) * upper.rotation;

            //3. Keep the hand (foot) as animated
            end.rotation = endRot;
        }

        /// <summary>Upper, lower, end and finger bones of a limb</summary>
        private static void GetChain(Animator anim, AvatarIKGoal goal, out Transform upper, out Transform lower, out Transform end, out Transform finger)
        {
            upper = lower = end = finger = null;
            if (anim == null || !anim.isHuman) return;

            switch (goal)
            {
                case AvatarIKGoal.LeftHand:
                    upper = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                    lower = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                    end = anim.GetBoneTransform(HumanBodyBones.LeftHand);
                    finger = anim.GetBoneTransform(HumanBodyBones.LeftMiddleDistal) ?? anim.GetBoneTransform(HumanBodyBones.LeftMiddleIntermediate);
                    break;
                case AvatarIKGoal.RightHand:
                    upper = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    lower = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                    end = anim.GetBoneTransform(HumanBodyBones.RightHand);
                    finger = anim.GetBoneTransform(HumanBodyBones.RightMiddleDistal) ?? anim.GetBoneTransform(HumanBodyBones.RightMiddleIntermediate);
                    break;
                case AvatarIKGoal.LeftFoot:
                    upper = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                    lower = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                    end = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                    finger = anim.GetBoneTransform(HumanBodyBones.LeftToes);
                    break;
                case AvatarIKGoal.RightFoot:
                    upper = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                    lower = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                    end = anim.GetBoneTransform(HumanBodyBones.RightFoot);
                    finger = anim.GetBoneTransform(HumanBodyBones.RightToes);
                    break;
            }
        }

        /// <summary>Logs the processor check</summary>
        public override void Verify(IKManager manager, IKSet set, Animator animator, int index)
        {
            GetChain(animator, goal, out var upper, out var lower, out var end, out _);

            if (upper == null || lower == null || end == null)
                Debug.LogWarning($"<B>[IK Processor: {name}][HumanIK Goal Push Out]</B> The Animator is not Humanoid or the limb bones are missing", animator);
            else
                Debug.Log($"<B>[IK Processor: {name}][HumanIK Goal Push Out]</B>  <color=yellow>[OK]</color>");
        }

        /// <summary>Draws the casts from the shoulder (hip) plane to the wrist and finger, with their thickness spheres</summary>
        public override void OnDrawGizmos(IKManager manager, IKSet IKSet, Animator anim, float weight)
        {
            if (!IKSet.Gizmos) return;

            GetChain(anim, goal, out var upper, out _, out var end, out var finger);
            if (upper == null || end == null) return;

            var dir = Direction(anim);
            if (dir == Vector3.zero) return;

            var scale = OffsetScale(IKSet);
            var back = BackDistance * scale;

            Gizmos.color = Color.green;
            Gizmos.DrawLine(MTools.ClosestPointOnPlane(upper.position, dir, end.position) - dir * back, end.position);
            Gizmos.DrawWireSphere(end.position, Thickness * scale);

            if (CheckFingers && finger != null)
            {
                Gizmos.DrawLine(MTools.ClosestPointOnPlane(upper.position, dir, finger.position) - dir * back, finger.position);
                Gizmos.DrawWireSphere(finger.position, FingerThickness * scale);
            }
        }
    }
}
