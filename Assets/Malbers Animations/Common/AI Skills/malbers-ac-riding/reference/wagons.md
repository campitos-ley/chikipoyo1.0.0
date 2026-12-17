# Wagons and carriages

Files: `Common/Scripts/Riding System/Carriage/WagonController.cs`, `PullingHorses.cs`. Demo: `Horse AnimSet Pro/1 - Demos/7 - HAP Wagon.unity`. Prefabs: `Horse AnimSet Pro/4 - Prefabs/Wagon/` — `Single Wagon Horse`, `Double Wagon Horses` (+ `Mobile` variants), `Western Wagon`, `Main Horse Carriage`.

## How it fits together

- The rider mounts the **horse** (its `Mount` has `ID = 100`), so the rider's Animator gets `Stance = 100` and the `Mounted` layer plays the wagon-seat set (`Locomotion Wagon`, Mount/Dismount Wagon or Carriage Left/Right, MountSide 21/22 and 11/12). Locomotion re-sync is skipped for `Mount.ID != 0`.
- The wagon is a physics body (Rigidbody + WheelColliders) hitched to the horse's Rigidbody with a `ConfigurableJoint`.
- `PullingHorses` (on or above the horse Rigidbody) keeps one or two `MAnimal`s turning together and respects the wagon's steering limit.

## WagonController (`Malbers/Riding/Wagon Controller`)
Tabs: **Horse · Wagon · Physics · Audio · Debug**. The inspector runs checks with one-click fixes.

| Field | Default | Notes |
|---|---|---|
| `HorseRigidBody`, `HorseJoint` (ConfigurableJoint) | — | The pulling animal and the hitch |
| `MaxTurnAngle` | 45 | Max angle between the animal and the front axle |
| `CenterOfMass`, `BodyCollider`, `StearCollider` | — | Physics references |
| `WheelColliders[]`, `WheelMeshes[]` | — | Same order |
| `Body`, `StearMesh` | — | Meshes parented to their colliders on Start |
| `SolverIterations` / `SolverVelocityIterations` | 12 / 4 | "The locked Joints cannot converge on the Project default of 1" |
| `BrakeTorque` | 500 | Parking brake, only once stopped |
| `BrakeSpeed` | 0.3 | Moving above it; stopped again under half of it (hysteresis) |
| `HorseMassScale` | 10 | Applied as `connectedMassScale = 1/value`; lets the wagon be dragged instead of stalling the animal. 1 = off |
| `IgnorePullingAnimals` | true | Ignores wagon ↔ animal collisions |
| Audio: `PlaySounds` (true), `WheelSurfaces` (MStepSurfaces), `RollingSound`, `CreakSound` (AudioClipReference), `MaxSpeed` (13), `RollingVolume`/`RollingPitch`/`CreakVolume`/`CreakPitch` curves, `BumpSensitivity` (0.5), `BumpDecay` (4), `FadeTime` (0.35), `SpatialBlend` (1), `MinDistance` (2), `MaxDistance` (30), `MixerGroup`, `SurfaceCheckInterval` (5, 1–30) | | |
| `OnMovingChanged` (BoolEvent) | | Fires on the moving/stopped edge |

Runtime properties: `Speed`, `IsMoving`, `CurrentSurface` (StepSurface), `CurrentGround`. Methods: `UpdateCenterOfMass()`, `ApplyStabilitySettings()`.

Audio notes:
- Sounds come from the **wagon's own speed**, not the horse's (the wagon coasts and lags behind the animal).
- A "Wagon Sounds" child with the AudioSources is created at runtime: a rolling loop (two sources, crossfaded when the surface changes) and a creak loop (speed curve + bump boost from body pitch/roll angular velocity).
- Per-surface rolling uses an `MStepSurfaces` asset (same asset type as footsteps; surface lookup is shared with `StepsManager` through the static `SurfaceResolver`) sampled from `WheelCollider.GetGroundHit`. Shipped: `Horse AnimSet Pro/6 - Audio/Wagon/Wagon Wheel Surfaces.asset` plus loops in the same folder. Swap in your own clips.
- `MaxSpeed` 13 matches the HAP gallop (~12.9 m/s). Set it to the top speed of your pulling animal.
- An Audio Random Container used as a loop must be authored with Trigger **Automatic** and Loop **Infinite** (field tooltip).

Warnings it prints: `[<name>] The Wagon Controller requires a Rigidbody`, `[<name>] No [Pulling Horses] found on [<horse>] or its parents. The Wagon steering is disabled`.

## PullingHorses (`Malbers/Riding/Pulling Horses`)
| Field | Default | Notes |
|---|---|---|
| `MainAnimal` (MAnimal) | — | Required. Warning: `[<name>] [Pulling Horses] has no Main Animal. Disabling the component` |
| `SecondAnimal` (MAnimal) | — | Optional second horse (`HasSecondAnimal`) |
| `RotationOffset` | — | |
| `UseWagonTurnLimit` | true | "Stops the Animals turning further once the Wagon Controller reports its Stear is at the Max Turn Angle" |
| `debug` | true | |
Runtime: `CurrentAngleSide`, `CanRotateInPlace`.

## Driving a wagon from code
Same as any mounted animal: write `MoveAxis` on the rider's and the horse's input sources every frame (see `templates/MountedMoveDriver.cs.txt`). Read `WagonController.Speed`/`IsMoving` (or `OnMovingChanged`) for wagon-side logic.
