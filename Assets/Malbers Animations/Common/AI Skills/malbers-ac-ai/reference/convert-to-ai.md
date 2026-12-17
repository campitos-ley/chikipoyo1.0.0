# Converting a player character to an AI character

## Target shape

This matches the shipped `Animal Controller/Human/Human AI (Super Item).prefab` and `Steve AI (Super Item).prefab`:

```
Character Root            MAnimal, Stats, Tags [Enemy], (MDamageable, SuperItemManager / MWeaponManager ...)
├── AI Control            MAnimalAIControl + MAnimalBrain + NavMeshAgent   (sibling index 0)
│   └── Eyes              Transform looking FORWARD at head height (HumanoidParent → Head bone on humans)
├── Internal Components   (colliders, triggers ...)
└── ...rig / mesh         NO "Player Core" node, NO MInputLink, NO camera / UI listeners
```

Why each part is there:

- **NavMeshAgent on a child GameObject.** If it is on the root you get a warning and the agent fights the Animal Controller transform. The AI Control snaps the agent child back to its local offset every frame.
- **One AI Control and one Brain on the same child.** The Brain finds the AI Control with `FindInterface<IAIControl>()`.
- **Eyes.**
  - The Look decision measures range and cone from `Eyes.position` and `Eyes.forward`.
  - The Play Mode task measures `ModeAngle` from it.
  - Put it at the head and face it forward.
  - Humans: `HumanoidParent` parents it to the Head bone, so it follows head animation.
  - Animals: place it by hand at the snout.
- **Brain `Current State`.** Assign the first AI State, for example Patrol. With it empty the Brain logs a warning and disables itself.
- **Animal-only AI with no decisions.** Use MAnimalAIControl alone, as the Horse AI prefab does. Omit the Brain; waypoints or PointClick drive it.

Older demo prefabs use other names for the AI node: `--AI--` (Wolf Lite), `AI` (Horse), and `AI Core / AI Control and Brain` (Human AI Weapon Manager). The node name does not matter to the code.

## The menu tool: Convert To AI Character

Editor script: `Assets/Malbers Animations/Common/Scripts/Editor/Menu/ConvertToAICharacter.cs`.

| Menu | Works on | Undo |
|---|---|---|
| `Tools ▸ Malbers Animations ▸ Editor ▸ Convert To AI Character` | Selected **prefab assets** in the Project window, plus selected scene objects | Prefab assets: **no Undo**. A confirmation dialog lists the prefabs first; on **Convert** each prefab file is rewritten in place. Scene objects: yes. |
| Hierarchy right-click `GameObject ▸ Malbers Animations ▸ Convert To AI Character` | The clicked scene object, prefab instance or prefab-stage root | Yes (one Ctrl+Z). |

**Never run it on the shipped player prefab asset.** Duplicate the prefab first, or create a **Prefab Variant** of the player, then convert the copy. On a prefab instance, the changes are stored as instance overrides.

The root must have an `MAnimal`. Otherwise it logs `[skip] '<name>' has no MAnimal on its root - not a Malbers character.`

It prints one report block to the Console, starting with `=== Convert To AI Character :: <path>`. It runs these steps in order:

| Step | What it does | Report lines |
|---|---|---|
| 1 | Lists every reference from outside `Player Core` into `Player Core`, because those references break when the node is deleted. | `[Player Core] n incoming reference(s) will break on delete.` |
| 2 | Removes every **MInputLink**. | `[remove] MInputLink on <path>` |
| 3 | Removes every **MEventListener**. The player's UI, camera and input listeners are among them. | `[remove] MEventListener on ...` |
| 4 | Deletes the **Player Core** child (camera rig, UI and input node on the player prefabs). | `[delete] Player Core (n child node(s))` |
| 5 | Strips every persistent **UnityEvent call that targets an MEvent**, plus empty (None) calls, from every component. | `[MEvent] stripped n MEvent call(s) and m null call(s).` |
| 6 | Sets every `Aim` component's **Use Camera** to false, so an AI never aims through the player camera. | `[Aim] n component(s) switched off the camera.` |
| 7 | `ModeAligner2`: sets the tags to Player, Companion and Animal, and sets a Layers condition to Animal and Player. | `[Aligner] ...` |
| 8 | Creates `AI Control` (sibling 0) and `AI Control/Eyes` at local (0, 1.61, 0.29), with a `HumanoidParent` to the Head. | `[create] AI Control`, `[create] AI Control/Eyes at ...` |
| 9 | Adds a **NavMeshAgent** (humanoid values: radius 0.4, height 1.8, stopping 0.6, base offset 0). Adds **MAnimalAIControl**: Air Destination State = Fly, Stop Agent On = Fall, Fly, Jump, LedgeGrab, Climb. Adds **MAnimalBrain**: Eyes wired, Cool Down 0.2, Disable AI On Death on. **Current State is left empty.** | `[Brain] Eyes wired, CoolDown 0.2, DisableAIOnDeath true, currentState left null.` |
| 10 | In the root `Tags`, replaces Player with **Enemy** (or appends Enemy). | `[Tags] Player -> Enemy at index i.` |
| 11 | Adds an "AI" entry at index 0 of the root `ComponentSelector`. | `[Selector] inserted 'AI' entry at index 0.` |
| 12 | Hit layers. Every `MAttackTrigger` and `SuperItem` hit layer is set to **Default + Item + Animal**. So is the `SuperItemManager` **Override Item Layer** and the `MWeaponManager` **Override Weapon Layer**. | `[layers] n hit-layer field owner(s) set.` |
| 13 | Puts the whole hierarchy on the **Enemy** layer, then `Internal Components` on **Ignore Raycast**. | `[layer] 'Enemy' layer does not exist - skipped.` when the layer is missing |
| 14 | Flags an empty `Events` node. It does not delete it. | `[flag] '<path>' is now empty ...` |

A `[Convert To AI Character] <Type> asset '<name>' not found.` warning (for example `Tag asset 'Enemy'` or a `StateID asset`) means that ID asset is missing from the project.

## After running the tool (it does not do these)

1. **Assign `Current State`** on the Brain. Copy a demo AI State folder first, for example `Animal Controller/Super Item/AI States` or `-- 02 AI Demos (Super Item) --/01 Player vs Human Enemy (SI)/AI States`. Do not edit the shipped assets.
2. **Resize the NavMeshAgent** for non-human animals: radius and height. The agent **type** must match a NavMesh that was baked for it (see SKILL.md, NavMesh setup).
3. **Check Reactions.** The tool strips UnityEvent calls only. `Reaction2` entries that raise an MEvent (for example an `MEventReaction` on Stats, Super Item equip points or Modes) still fire, and they reach the player's UI and camera. Remove them, or make the listener filter by owner. For the listener owner filter see `malbers-ac-events-scriptables`.
4. **Disable states the AI must not use**: Fly and Glide on a humanoid AI, and any state activated only by input. An AI with Fly enabled can take off toward a target it cannot reach when a Look decision uses `MoveToTarget`.
5. **Check the hit layers** against your project:
   - The AI's weapons need the layer the **player** is on. The demos use Animal.
   - They must not include the AI's own layer (Enemy), or the AIs hit each other.
   - Player weapons need the **Enemy** layer.
6. **Remove the player camera, Cinemachine target and UI** nodes if your player prefab keeps them outside `Player Core`.
7. **Tag the player.** The player needs the **Player** Malbers Tag (a `Tags` component). Look decisions set to `MalbersTag = Player` find it through that tag. `Tools ▸ Malbers Animations ▸ Tools ▸ Add Player Tag to Players (Open Scenes / Selected)` adds it in bulk.
8. **Optional:**
   - Add an `AITarget` to the AI root so other AIs stop at its radius and share limited spots around it. Add one to the player root too, for the same reason.
   - Set the AI item manager to not auto-equip, so the Brain owns equipping. See `malbers-ac-super-item`.

## Doing it by hand (no tool, or for animals)

1. Create a Prefab Variant of the player prefab.
2. Delete `Player Core`, every `MInputLink`, the camera, and the UI listeners (`MEventListener`) on it.
3. Add a child `AI Control`. Add `NavMeshAgent`, `MAnimalAIControl` (it auto-finds the Animal and the Agent) and `MAnimalBrain`.
4. Add a child `Eyes` at head height, facing forward, and assign it to the Brain.
5. Stop Agent On: right-click the list, then **Set Default** (Fall, Jump, Fly, Climb). Add LedgeGrab if the character has it.
6. Sweep every UnityEvent and Reaction for MEvent targets and remove them.
7. Set the hit layers, the root Tag (Enemy) and the GameObject layer (Enemy).
8. Assign Current State, a Target (a waypoint or wander area), and bake the NavMesh.

## Why MEvents must not be raised by an AI

MEvents (`MalbersAnimations.Events.MEvent` ScriptableObjects) are **global channels**. The player prefabs raise them to drive the HUD (stamina and health bars), the equipped-weapon icon, reticles and the Cinemachine aim state. An AI clone that keeps those calls updates the **player's** UI and camera whenever it sprints, gets hurt, equips or aims. Symptoms:

- the player's stamina bar moves while standing still;
- the weapon icon changes when an enemy draws;
- the camera zooms to aim when an enemy archer aims.

Keep `MEventListener` components that the AI itself needs, and non-MEvent calls such as `MAnimal.UseSprint` on stamina empty.

## Editing prefabs from an agent

If you have Unity Editor access (for example an MCP for Unity server):

- Inspect the live prefab or scene values before changing anything.
- Edit through `PrefabUtility.LoadPrefabContents` / `SaveAsPrefabAsset` and `SerializedObject`.
- You can also call `MalbersAnimations.ConvertToAICharacter.Convert(prefabPath)` or `ConvertGameObject(go)`, which are public static and editor-only. `Convert(prefabPath)` does not ask for confirmation (only the menu does) and saves the prefab immediately.
- Never hand-edit prefab YAML.
- UnityEvent persistent listeners only run in Play Mode, so edit-time tests of those calls always appear to fail.
