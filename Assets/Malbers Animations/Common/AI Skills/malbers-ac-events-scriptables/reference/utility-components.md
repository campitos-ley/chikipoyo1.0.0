# Utility components worth knowing

All under `Assets/Malbers Animations/Common/Scripts/`. Menu paths are `Add Component ▸ ...` unless noted.

## Local Vars (per-object blackboard)

Folder `Local Vars/`. Use when a value belongs to one character (no global asset) but must be readable by conditions, reactions and AI.

| Component | Menu | Notes |
|---|---|---|
| `MLocalVars` | Malbers/Runtime Vars/Local Variables [BlackBoard] | `localVars.variables` list of `LocalVar` (`name`, `type`, value, change events). Dictionary built in **`Start`**. API: `GetVar<T>(name)`, `SetVar<T>(name, value)` (adds the var if missing), `HasVar(name)`, `GetInt/GetFloat/GetBool/GetString(name)`, `SetInt/SetFloat/SetBool/SetString(name, value)`, `Var_Set_True(name)`, `Var_Set_False(name)`, `Pin_Var(name)` + `Pin_SetValue(int/float/bool/string/Vector2/Vector3/GameObject/Transform/Material/Object)` (UnityEvent friendly), `Subscribe(name, Action<string>)`, `Unsubscribe`, `Compare(LocalVar, ComparerNumber)` |
| `MLocalVarsBlackboard` | Malbers/Runtime Vars/Local Variables 2 [BlackBoard] | Typed `[SerializeReference] BlackboardVar` list (`BlackFloat`, `BlackInt`, `BlackBool`, `BlackString`, `BlackVector3`, `BlackVector2`, `BlackColor`, `BlackIntVar`, `BlackFloatVar`, `BlackBoolVar`, `BlackStringVar`, `BlackObject`), lookup by name or id: `TryGet<T>(name|id, out T)`, `Get<T>`, `Set<T>(name, value)`, `RebuildRegistry()`. Registry built in `Awake`; `OnEnable` pushes every value through its events |

`LocalVar.VarType`: Int, Float, Bool, String, Vector3, Vector2, GameObject, Transform, Material, UnityObject, IntVar, FloatVar, BoolVar, StringVar.
Names are case sensitive; missing names log `[Owner] does not contain the var <X>. Vars are Case sensitive!!`. Duplicate names at start log `Duplicate variable name detected: <X>. Skipping.`
Hooks elsewhere: condition `General/Local MVariable` (`C2_LocalVar`), reaction `Malbers/Variables/Local Variable` (`MLocalVarsReaction`, sets only existing vars), AI `Set Local Var` task and `Check Local Var` decision (`Create ▸ Malbers Animations ▸ Pluggable AI ▸ Tasks ▸ Set Local Var` / `Decision ▸ Check Local Var`, see `malbers-ac-ai`). These target `MLocalVars`, not the Blackboard variant.

## Animator state behaviours (Animator window ▸ state ▸ Add Behaviour)

| Behaviour | Fields | Use |
|---|---|---|
| `Reaction2Behaviour` | `reactionsOnAnimator` (`Time` 0-1, `reactions`, `ExecuteOnExit`, `ExitInTransition`, `IgnoreInTransition`) | Run Reaction2 lists at a normalized time; target = the Animator's GameObject (reactions search parents/children for their component) |
| `Reaction2RangeBehaviour` | | Reactions over a time range |
| `MessagesBehavior` | `onEnterMessage`, `onExitMessage`, `onTimeMessage` (MessageItem[]), `OnEnter`/`OnExit`/`OnTime`, `UseSendMessage`, `SendToChildren`, `NormalizeTime`, `debug` | Call methods by name on components implementing `IAnimatorListener` (MAnimal, MPickUp, weapon/item managers...). Message name = method name; `TypeMessage`: Bool, Int, Float, String, Void, IntVar, Transform, GameObject, Component. Debug prints `Anim Message: [Method->value] T:time` when the listener accepted it |
| `EventBehaviour` | `_mEvent`, `_time`, `_animalEvent` (typed value) | Invoke an MEvent at a normalized time |
| `UnityEventBehaviour` | `_time`, `Invoke` (AnimatorEvent) | Invoke a UnityEvent at a normalized time |

`IAnimatorListener.OnAnimatorBehaviourMessage(string message, object value)` is the interface to implement if your own component should receive `MessagesBehavior` messages; the package components forward it to `this.InvokeWithParams(message, value)`.

## Messages component

`Messages` (Malbers/Events/Messages): `messages` (MessageItem[]), `UseSendMessage` (default true), `SendToChildren` (default true), `nextFrame`, `Pinned`; `SendMessage(Component|GameObject)`, `SendMessage(int index)`, `SendMessageByIndex(int)`, `Pin_Receiver(...)`. Same payload types as `MessagesBehavior`, but triggered from UnityEvents. Reaction equivalent: `Unity/Messages`.

## Event helpers

| Component | Menu | Fields |
|---|---|---|
| `UnityEventRaiser` | Malbers/Events/Unity Event Raiser [On Enable] | `onEnable`, `Delayed`, `Repeat`, `RepeatTime`, `Description`; `StartEvent()`, `Restart()` |
| `EnableDisableEvent` | Malbers/Events/On [Enable-Disable] Event | `OnActive`, `OnDeactive` |
| `UnityEventExit` | Malbers/Events/Unity Event Exit | `OnDisableEvent` |
| `UnityEventParentChildren` | Malbers/Events/Unity Event [Parent Child Change] | `OnParentChanged`, `OnChildrenChanged` |
| `MReactions2` | Malbers/Animal Controller/Reactions 2 | See reactions-catalogue.md |
| `MConditions2`, `MConditionsMultiple` | Malbers/Interactions/Conditions2, Conditions Multiple | See conditions-catalogue.md |

Malbers typed UnityEvents (namespace `MalbersAnimations.Events`, `Core/MalbersEvents.cs`): `GameObjectEvent`, `TransformEvent`, `ComponentEvent`, `FloatEvent`, `IntEvent`, `BoolEvent`, `StringEvent`, `Vector3Event`, `Vector2Event`, `SpriteEvent`, `ColliderEvent`, ... Use them for public event fields in your own scripts so they draw like the package's.

## Zones (brief)

Two components detect an `MAnimal` inside a trigger and act on it. Both implement `IZone`, detect animals on the `Layer` (default the Animal layer), filter by `m_Tags`, and raise `OnEnter`, `OnExit`, `OnZoneActivation`, `OnZoneFailed` (AnimalEvent). Condition `Animal/In Zone` checks either one by Zone ID.

| Component | Menu | What it does |
|---|---|---|
| `Zone2` | Malbers/Animal Controller/Zone2 (Reaction Zone); `GameObject ▸ Malbers Animations ▸ Create New Zone` creates one | Reactions only: `ActivationReaction`, `EnterReaction`, `ExitReaction`, `FailedReaction` (Reaction2) run on the animal. A Mode / State / Stance / Force zone is the matching reaction in the Activation list. Full reference and the `Zone` to `Zone2` migrator: [zone2.md](zone2.md) |
| `Zone` | Malbers/Animal Controller/Zone | The older component with a preset `zoneType` (Mode, State, Stance, Force, ReactionsOnly) plus `EnterReaction`, `ExitReaction`, `ActivationReaction`. Full set-up: `malbers-ac-core` |

## Other small tools

| Component | Menu | Use |
|---|---|---|
| `ScriptableVarToPlayerPref` | Malbers/Utilities/Managers/Scriptable Var to Player Pref (Save\|Load) | Persist settings vars |
| `ResetScriptableVars` | Malbers/Variables/Reset Scriptable Vars | Reset vars on enable/disable |
| `FloatLerp` | Malbers/UI/Float Lerp | Smooth a float for UI |
| `UnityUtils` | Malbers/Utilities/Tools/Unity [Tools] Utilities | Grab-bag of UnityEvent-callable helpers (destroy, parent, time scale...) |
| `MScriptableCoroutine` | Malbers/Scriptable Coroutines | Runs scriptable coroutines |
| `Tags` | Malbers/Utilities/Tools/Tags | Malbers Tags on a GameObject |
