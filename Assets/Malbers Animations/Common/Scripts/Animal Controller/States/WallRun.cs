// Last Change: 12/7/2026 10:45pm
using MalbersAnimations.Scriptables;
using System.Collections.Generic;
using UnityEngine;

namespace MalbersAnimations.Controller
{
    [HelpURL("https://malbersanimations.gitbook.io/animal-controller/main-components/manimal-controller/states/wallrun")]
    [AddTypeMenu("WallRun/Wall Run Horizontal")]
    public class WallRun : State
    {
        //public override string StateName => "WallRun/Wall-Run Sides";
        public override string StateIDName => "WallRun";

        [Header("Wall Run Parameters")]
        [Tooltip("Find Walls to run automatically, without the need of an Input")]
        public BoolReference Automatic = new();
        [Tooltip("Keep Pressing the input to maintain Wall Run")]
        public BoolReference InputPressed = new(true);

        [Header("Pivot Center")]
        [Tooltip("Pivot to cast rays from the Animal, to find walls left and right")]
        public Vector3Reference Center = new(0, 1, 0);

        [Header("Wall Parameters")]
        [Tooltip("Max Distance to find walls left and Right.")]
        public FloatReference WallCheck = new(1);

        [Tooltip("Distance to align the Character to the Wall")]
        public FloatReference WallDistance = new(0.01f);

        [Tooltip("Minimun Height required to activate the Wall Run")]
        public FloatReference StartHeight = new(0);

        [Tooltip("What layers can be Wallrunned")]
        public LayerReference Layer = new(1);

        [Tooltip("Another Filter to the walls")]
        public StringReference WallTag = new("WallRun");

        [Header("Smoothness and Lerping")]
        [Tooltip("Lerp value to Orient the Animal to the wall")]
        public FloatReference AlignLerp = new(10);

        [Tooltip("Lerp value to rotate the Animal to the wall")]
        public FloatReference RotationLerp = new(10);

        [Tooltip("Rotation Angle")]
        public FloatReference Bank = new(0);

        [Header("Exit Impulse")]
        [Tooltip("Exit Rotation Angle")]
        public FloatReference ExitAngle = new(30);
        [Tooltip("Time to rotate the animal to the Exit Angle ")]
        public FloatReference ExitAngleTime = new(0.2f);
        [Tooltip("Next State to apply the exit push")]
        public List<StateID> PushStates;

        [Tooltip("Time after the wall jump the character keeps moving on the Exit Angle direction, ignoring the movement input (pressing forward does not steer it back to the wall). Zero disables it")]
        public FloatReference ExitPushTime = new(0.4f);
        [Tooltip("Time to give the steering back to the movement input, after the Exit Push Time")]
        public FloatReference ExitPushBlend = new(0.3f);
        [Tooltip("How much the movement input steers the character during the Exit Push Time. 0 = No steering. 1 = Full steering (same as Exit Push Time zero)")]
        [Range(0, 1)] public float ExitPushSteer = 0f;

        //[Tooltip("X: Force. Y: Enter Aceleration. Z Exit Drag")]
        //public Vector3 ForceValues;


        [Header("Intertia and Gravity")]
        [Tooltip("Wall Running pushing")]
        public FloatReference GravityPush = new(0.5f);
        [Tooltip("Decrease the Vertical Impulse when entering the Fall State")]
        public float UpDrag = 1;

        private RaycastHit WallHit;
        private bool RightSide;

        /// <summary>Level direction of the wall jump (Forward rotated by the Exit Angle away from the wall)</summary>
        private Vector3 PushDirection;
        /// <summary>Time the Exit Push started</summary>
        private float PushStartTime;
        /// <summary>The Exit Push is replacing the movement input of the next states (Jump, Fall)</summary>
        private bool Pushing;

        public Vector3 UpImpulse { get; private set; }
        public bool Has_UP_Impulse { get; private set; }



        public override float GravityMultiplier => GravityPush;

        /// <summary> Is the Animal on a Valid Wall</summary>
        public Transform WallFound { get; private set; }

        private bool CheckWallRay()
        {
            var t = animal.transform;
            var ScaleFactor = animal.ScaleFactor;
            var Right = t.right * ScaleFactor;
            var WoldPos = t.TransformPoint(Center);


            Debug.DrawRay(WoldPos, Right * WallCheck, Color.green);
            Debug.DrawRay(WoldPos, -Right * WallCheck, Color.green);
            Debug.DrawRay(WoldPos, Right * WallDistance, Color.red);
            Debug.DrawRay(WoldPos, -Right * WallDistance, Color.red);

            //Do not activate if the animal is to close to the ground
            if (StartHeight > 0 &&
                Physics.Raycast(WoldPos, animal.Gravity, out _, animal.Height + StartHeight * ScaleFactor, animal.GroundLayer))
                return false;


            WallHit = new RaycastHit();

            if (Physics.Raycast(WoldPos, Right, out WallHit, WallCheck * ScaleFactor, Layer))
            {
                var newWall = WallHit.transform;

                if (m_debug) MDebug.DrawWireSphere(WallHit.point, Color.green, 0.05f, 0.5f);

                if (newWall != WallFound)
                {
                    WallFound = newWall;

                    if (WallTag.Empty || WallFound.CompareTag(WallTag)) //Check Wall Filter
                    {
                        RightSide = true; //Wall on the RIght Side
                        animal.SetPlatform(WallFound);
                        Debugging("[Try Activate] Wall detected on the Right");
                        return true;
                    }
                }
            }
            else if (Physics.Raycast(WoldPos, -Right, out WallHit, WallCheck * ScaleFactor, Layer))
            {
                var newWall = WallHit.transform;
                if (m_debug) MDebug.DrawWireSphere(WallHit.point, Color.green, 0.05f, 0.5f);

                if (newWall != WallFound)
                {
                    WallFound = newWall;
                    if (WallTag.Empty || WallFound.CompareTag(WallTag)) //Check Wall Filter
                    {
                        RightSide = false; //Wall on the Left Side
                        animal.SetPlatform(WallFound);
                        Debugging("[Try Activate] Wall detected on the Left");
                        return true;
                    }
                }
            }
            else
            {
                WallFound = null; //Clean wall, no wall was found
            }

            return false;
        }


        /// <summary>Casts the wall rays when Automatic, from an Auto Activate From State, or with the Input (no Input set: always, unless Auto Activate From State is On)</summary>
        public override bool TryActivate()
        {
            var RealInput = string.IsNullOrEmpty(Input) ? !HasAutoActivate : InputValue;
            return (Automatic.Value || AutoActivate || RealInput) && CheckWallRay();
        }

        public override void Activate()
        {
            base.Activate();
            StopExitPush(); //A new wall was found, the last wall jump is over
            SetEnterStatus(RightSide ? 1 : -1); //Set the correct Animatino
            animal.Gravity_ResetValues();
            UpImpulse = Vector3.Project(animal.DeltaPos, animal.UpVector);   //Clean the Vector from Forward and Horizontal Influence    
            Has_UP_Impulse = Vector3.Dot(UpImpulse, animal.UpVector) > 0;
        }


        public override void OnStatePreMove(float deltatime)
        {
            animal.DeltaRootMotion = Vector3.zero;  //Remove any Movement Residual.
            animal.DeltaAngle = 0;  //Remove any horizontal value.
            animal.MovementAxisRaw = new Vector3(0, 0, 1);
            animal.MovementAxis = new Vector3(0, 0, 1);
            animal.HorizontalSmooth = 0; //Remove any horizontal value.
        }




        public override void OnStateMove(float deltatime)
        {
            if (InCoreAnimation)
            {
                var t = animal.transform;
                var ScaleFactor = animal.ScaleFactor;
                var Dir = RightSide ? 1 : -1;
                var Right = Dir * t.right * ScaleFactor;
                var WoldPos = t.TransformPoint(Center);

                Debug.DrawRay(WoldPos, Right * WallCheck, Color.green);
                Debug.DrawRay(WoldPos, Right * WallDistance, Color.red);

                //  WallFound = null;


                if (Has_UP_Impulse)
                {
                    animal.AdditivePosition += UpImpulse;
                    UpImpulse = Vector3.Lerp(UpImpulse, Vector3.zero, deltatime * UpDrag); //Clean the Up impulse with air Drag
                }


                if (Physics.Raycast(WoldPos, Right, out WallHit, WallCheck * ScaleFactor, Layer))
                {
                    var newWall = WallHit.transform;

                    if (m_debug) MDebug.DrawWireSphere(WallHit.point, Color.green, 0.05f, 0.5f);

                    if (newWall != WallFound)
                    {
                        WallFound = WallHit.transform;

                        if (!WallTag.Empty && !WallFound.CompareTag(WallTag)) //Check Wall Filter
                        {
                            WallFound = null; //No wall found so skip
                            return;
                        }
                    }

                    OrientToWall(Right, WallHit.normal, deltatime);
                    AlignToWall(Right, WallHit.distance, deltatime);
                }
                else
                {
                    WallFound = null; //No wall found so skip
                    return;
                }

                //Do Wall Bank
                animal.Bank = Mathf.Lerp(animal.Bank, Dir * Bank, deltatime * animal.CurrentSpeedSet.BankLerp);

                //Debug.Log(Vector3.SignedAngle(animal.Forward,animal.DeltaVelocity,-animal.Right));

                var Pich = Vector3.SignedAngle(animal.Forward, animal.DeltaVelocity, animal.Right);
                animal.PitchAngle = Mathf.Lerp(animal.PitchAngle, Pich, deltatime * animal.CurrentSpeedSet.PitchLerpOn);

                animal.State_SetFloat(animal.PitchAngle);

                animal.CalculateRotator(); //Calculate the Rotator Rotation.
            }
        }



        //Align the Animal to the Wall
        private void AlignToWall(Vector3 Direction, float distance, float deltatime)
        {
            float difference = distance - (WallDistance * animal.ScaleFactor);
            Vector3 align = AlignLerp * deltatime * difference * Direction;
            animal.AdditivePosition += align;
        }

        private void OrientToWall(Vector3 Right, Vector3 normal, float deltatime)
        {
            var TRot = transform.rotation;

            Quaternion AlignRot = Quaternion.FromToRotation(Right, -normal) * TRot;  //Calculate the orientation to Terrain 
            Quaternion Inverse_Rot = Quaternion.Inverse(TRot);
            Quaternion Target = Inverse_Rot * AlignRot;
            Quaternion Delta = Quaternion.Lerp(Quaternion.identity, Target, deltatime * RotationLerp); //Calculate the Delta Align Rotation
            animal.AdditiveRotation *= Delta;
        }


        public override void TryExitState(float DeltaTime)
        {
            if (!WallFound)  //If there's no longer a wall Allow Exit  
            {
                Debugging("[Allow Exit] Wall not Found");
                AllowExit();
            }
            else if (!string.IsNullOrEmpty(Input) && InputPressed.Value && InputValue == false)     //If we are using Input and is no longer pressed
            {
                Debugging("[Allow Exit] The Input is no longer Pressed");
                AllowExit();
            }
            else if (animal.CheckIfGrounded())       //If the ground is near   Exit                                 
            {
                Debugging("[Allow Exit] Is near the ground");
                AllowExit(-1, 3);
            }
        }

        public override void AllowStateExit()
        {
            animal.Gravity_ResetValues();
        }

        public override void PostExitState()
        {
            if (animal.LastState == this && ExitAngle > 0 && animal.enabled)
            {
                if (PushStates == null || PushStates.Contains(ActiveState.ID))
                {
                    var Dir = RightSide ? -1 : 1;

                    var PushRotation = transform.rotation * Quaternion.Euler(0, ExitAngle * Dir, 0);

                    animal.StartCoroutine(MTools.AlignTransform_Rotation(transform, PushRotation, ExitAngleTime));
                    StartExitPush(PushRotation * Vector3.forward);
                    Debugging("[Exit Impulse] Push the Animal Away from the Wall");
                }
            }
        }

        /// <summary>Starts replacing the movement input with the wall jump direction on the next states (Jump, Fall)</summary>
        private void StartExitPush(Vector3 direction)
        {
            StopExitPush();

            if (ExitPushTime <= 0) return;

            PushDirection = Vector3.ProjectOnPlane(direction, animal.UpVector).normalized;
            PushStartTime = Time.time;
            Pushing = true;
            animal.PreStateMovement += ExitPushMove;
        }

        /// <summary>Gives the movement input back to the player</summary>
        private void StopExitPush()
        {
            if (!Pushing) return;

            Pushing = false;
            animal.PreStateMovement -= ExitPushMove;
        }

        /// <summary>Runs after the Input and before the movement of the active state: keeps the wall jump direction, then blends back to the movement input</summary>
        private void ExitPushMove(MAnimal animal)
        {
            var elapsed = Time.time - PushStartTime;
            var active = animal.ActiveState;

            //The push lives on the Push States (Jump) and the Fall that follows them
            var airborne = active != null && (active.ID == StateEnum.Fall || PushStates == null || PushStates.Contains(active.ID));

            if (!airborne || animal.Grounded || elapsed >= ExitPushTime + ExitPushBlend)
            {
                StopExitPush();
                return;
            }

            if (animal.LockMovement) return;

            //Weight of the movement input: Exit Push Steer during the Push Time, then up to 1 during the Blend
            var inputWeight = ExitPushSteer;

            if (elapsed > ExitPushTime)
                inputWeight = ExitPushBlend > 0 ? Mathf.Lerp(ExitPushSteer, 1, (elapsed - ExitPushTime) / ExitPushBlend) : 1;

            var input = animal.Move_Direction;

            var move = input.sqrMagnitude > 0.001f ?
                Vector3.Slerp(PushDirection, input.normalized, inputWeight) :   //Steer from the push to the input
                Vector3.Lerp(PushDirection, Vector3.zero, inputWeight);         //No input: the push fades out

            animal.MoveFromDirection(move);
        }

        public override void ResetStateValues()
        {
            WallFound = null;
            WallHit = new RaycastHit();
            UpImpulse = Vector3.zero;
            Has_UP_Impulse = false;
        }





#if UNITY_EDITOR
        public override void StateGizmos(MAnimal animal)
        {
            if (m_debug && !Application.isPlaying)
            {
                var t = animal.transform;
                var ScaleFactor = animal.ScaleFactor;

                var Right = t.right * ScaleFactor;

                var WoldPos = t.TransformPoint(Center);

                Gizmos.color = Color.green;
                Gizmos.DrawRay(WoldPos, Right * WallCheck);
                Gizmos.DrawRay(WoldPos, -Right * WallCheck);

                Gizmos.color = Color.red;
                Gizmos.DrawRay(WoldPos, Right * WallDistance);
                Gizmos.DrawRay(WoldPos, -Right * WallDistance);
            }
        }

        /// <summary> Wall Run edits the Center pivot, Wall Check, Wall Distance and Start Height with Handles </summary>
        public override bool HasHandles => true;

        /// <summary> Draws the Handles of the side rays (left and right) and the Start Height ray. Click the Center dot to move it </summary>
        public override void StateHandles(MAnimal animal)
        {
            var t = animal.transform;
            var scale = animal.ScaleFactor;
            var right = t.right;
            var center = t.TransformPoint(Center);

            //Wall Check and Wall Distance (left and right)
            MStateHandles.Distance(this, center, right, WallCheck, scale, Color.green, "Wall Check");
            MStateHandles.Distance(this, center, -right, WallCheck, scale, Color.green, "Wall Check");
            MStateHandles.Distance(this, center, right, WallDistance, scale, Color.red, "Wall Distance");
            MStateHandles.Distance(this, center, -right, WallDistance, scale, Color.red, "Wall Distance");

            //Start Height (the ray down is Animal Height + Start Height)
            var gravity = animal.Gravity.normalized;
            var heightEnd = center + (animal.Height * gravity);
            MStateHandles.Ray(center, heightEnd - center, new Color(1, 1, 1, 0.4f));
            MStateHandles.Distance(this, heightEnd, gravity, StartHeight, scale, Color.white, "Start Height");

            MStateHandles.LocalPoint(this, t, Center, Color.green, "Center");
        }

        internal override void Reset()
        {
            base.Reset();

            Duration = new FloatReference(3f);

            EnterCooldown = new FloatReference(1f);
            ExitCooldown = new FloatReference(0.5f);

            sleepFromState = new() { IDs = new() { MTools.GetInstance<StateID>("Idle"), MTools.GetInstance<StateID>("Locomotion") } };
            PushStates = new List<StateID>(1) { MTools.GetInstance<StateID>("Jump") };

            General = new AnimalModifier()
            {
                modify = (modifier)(-1),
                RootMotion = true,
                AdditivePosition = true,
                AdditiveRotation = true,
                Grounded = false,
                Sprint = true,
                OrientToGround = false,
                Gravity = true,
                CustomRotation = true,
                FreeMovement = true,
                IgnoreLowerStates = true,
            };
        }


        public override void SetSpeedSets(MAnimal animal)
        {
            var setName = "Wall Run";

            if (animal.SpeedSet_Get(setName) == null)
            {
                animal.speedSets.Add(
                    new MSpeedSet()
                    {
                        name = setName,
                        StartVerticalIndex = new IntReference(1),
                        TopIndex = new IntReference(1),
                        states = new List<StateID>(1) { MTools.GetInstance<StateID>("WallRun") },
                        Speeds = new List<MSpeed>() { new MSpeed("Wall Run") }
                    }
                    );
            }
        }


#endif
    }
}
