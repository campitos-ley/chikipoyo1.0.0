# IDs, ID lists and Malbers Tags

Source: `Assets/Malbers Animations/Common/Scripts/ID/`, `Core/IDPair.cs`, `Core/Tags/`. Namespace `MalbersAnimations`.
Shipped ID assets: `Common/Scriptable Assets/IDs/` (`Actions`, `ModeID`, `StanceID`, `StatesID`, `StatID`, `SurfaceID`, `Holsters`, `Weapons`, `Layers`), Tags in `Common/Scriptable Assets/Tags/`.
Browse all: `Tools ▸ Malbers Animations ▸ Show All IDs` (window "All Malbers [ID]").

## IDs (abstract ScriptableObject)

| Member | Notes |
|---|---|
| `string DisplayName` | Name shown in ID pickers; filled from the asset name on validate if empty |
| `int ID` | The value everything compares |
| `implicit operator int(IDs)` | `int x = myStateID;` (null → 0) |
| `Color IDColor` (virtual) | Pill colour in inspectors |
| `Included<T>(ICollection<T>, bool include)`, `Included(ICollection<IDs>)`, `Excluded(...)` | Reference-based membership |
| `protected void FindID<T>()` (editor only) | Assigns the next free int among all assets of type T |
| Context menu `Get ID <Hash>` | `ID = Animator.StringToHash(name)` |
| Inspector buttons **Set Name**, **Find ID** | Find ID calls the subtype's `GetID()` |

ID pickers (any `IDs` field, `IDList`, `IDListCheck`, `MTags`) open a popup that lists every asset of that type sorted by `ID`, with a pinned `＋ Create New <Type>` row: it asks where to save the asset, names it from the file and gives it the next free ID (a `Tag` gets the hash of its name).

### Built-in ID types

| Class | Create menu (`Assets ▸ Create ▸ Malbers Animations ▸ ...`) | Used by |
|---|---|---|
| `StateID` | ID/State | States (see `creating-animal-states`) |
| `ModeID` | ID/Mode | Modes (`malbers-ac-modes`) |
| `StanceID` | ID/Stance | Stances |
| `MAction` | ID/Action | Action mode abilities, Zones |
| `StatID` | ID/Stat | Stats (`malbers-ac-damage-stats`) |
| `StatElement` | ID/Element | Damage elements |
| `SurfaceID` | ID/Surface | Footsteps / surfaces |
| `ProjectileID` | ID/Projectile | Super Item projectiles |
| `HolsterID` | ID/Holster | Super Item holsters (`malbers-ac-super-item`) and legacy Weapon Manager holsters |
| `EquipPointID` | Super Item/Equip Point ID | Super Item |
| `ItemActionID` | Super Item/Item Actions ID | Super Item |
| `IKTag` | IK Tag | IK system (`malbers-ac-ik-aim`) |
| `Tag` | Tag | Malbers Tags (below) |

Rules:
- Comparisons are by `ID` int almost everywhere (`IDList.HasID`, `IDListCheck`, Animator parameters, `MEvent.Invoke(IDs)`). Duplicate ints across two assets of the same type make them interchangeable - use **Find ID** after duplicating an asset.
- Never change the int of a shipped State/Mode/Stance/Action ID: Animator controllers use those values.

## ID containers (Serializable, use as fields)

| Type | Fields | API | Inspector |
|---|---|---|---|
| `IDList<T> where T : IDs` | `List<T> items` | `Count`, `HasItems`, `this[i]`, `Contains(T)`, `Contains(int)`, `HasID(T)`, `HasID(params T[])` (any), `HasID_All(params T[])`, `static MigrateIDList(List<T>, IDList<T>)` | Pill/chip list |
| `IDListCheck<T> where T : IDs` | `List<T> IDs`, `bool include = true` | `Check(T)`, `Check(T, bool TrueIfEmpty)`, `Check(int)`, `Check(int, bool)`, `Contains(T)`, `Empty`, `Valid`, `Count` | Pill list with **Include/Exclude** toggle |
| `IDPair<T1, T2>` | `T1 ID`, `T2 Value` | constructor `(T1, T2)` | One line: ID 40% / value 60%, red when null. `[IDPairRatio(idRatio, objRatio)]` changes the split |
| `IDString<T>` | `bool active`, `T ID`, `StringReference value` | - | ID + string on one line |

`IDListCheck` semantics: empty list → `Check(x)` is `false`, `Check(x, true)` is `true`. Non-empty: Include → true when contained, Exclude → true when not contained.

Examples in the package: `IDPair<StatID, bool>[]` in the `Stat (Enable-Disable)` reaction, `IDPair<IKTag, TransformReference>` in `IKManager.GlobalTargets` and `IKReaction.targets`, `IDListCheck<StateID>` in the `State Enable-Disable` reaction, Modes and ComboManager, `IDList<StateID>` on `MAnimalAIControl.stopAgentOn`.

## Custom ID type

See [../templates/CustomID.cs.txt](../templates/CustomID.cs.txt). The ID drawer, pickers and **Find ID** button work for any `IDs` subclass automatically.

## Malbers Tags

A `Tag` is an ID that also tracks, at runtime, which GameObjects carry it.

| Piece | Where | Notes |
|---|---|---|
| `Tag` asset | Create ▸ Malbers Animations ▸ Tag | `Color`, runtime `HashSet<GameObject> gameObjects` (never serialized), `IsEmpty`, `Add(GameObject)`, `Remove(GameObject|Transform)`, `Contains(GameObject)`, `Clear()`. Lookups: `FindFirst()`, `FindFirst(Transform parent)`, `FindInHierarchy(Transform)` / `FindInHierarchyT`, `InHierarchy(Transform)` (true when the Transform or a child carries the tag, constant time), `GetItem(TagFindGameObject First|Random|Index|ByName|Closest, index, name, origin)`, `Item_GetRandom()`, `Item_GetClosest(GameObject origin)`. Its `ID` is the hash of the asset name (set on enable), so renaming a Tag changes its ID |
| `Tags` component | Add Component ▸ Malbers ▸ Utilities ▸ Tools ▸ Tags | `List<Tag> tags`; `HasTag(Tag|int|List<Tag>|params Tag[])`, `HasAllTags(...)`, `AddTag(Tag)`, `RemoveTag(Tag)`; registers its GameObject on the Tag assets while enabled and updates the hierarchy lookup when it is reparented. Statics: `Tags.GameObjectbyTag(Tag|int|Tag[]|List<Tag>|MTags)` → `List<GameObject>`, `Tags.GameObjectbyTagFirst(Tag)` |
| Extension methods | on `GameObject` / `Transform` / `Component` | `HasMalbersTag(...)` (the object itself), `HasMalbersTagInParent(...)` (closest enabled `Tags` holder up the hierarchy, itself included), `HasMalbersTagInChildren(...)` (itself or any descendant). Overloads take one `Tag` or a `List<Tag>` (any of them); most also `params Tag[]` |
| `MTags` | field type | Tag list drawn as pills; used as filters on TriggerProxy, Interactor, MPickUp, `MInteract.FocusTags`, Zones |
| `TagReaction` | reaction `Malbers/Tags` | Target `Tags` |
| `C2_MalbersTag` | condition `General/Malbers Tag` | `HasAnyTag`, `HasAnyTagInParent`, `HasAllTags`, `HasTagInChildren` |
| `GetTagObject` | Add Component ▸ Malbers ▸ Get Tag Object [Tags] | Resolve a tagged object |
| `TagsComparer` | Add Component ▸ Malbers ▸ Utilities ▸ Tools ▸ Tags Comparer | |

Players are identified by the **Player** Tag (there is no static "main player"). To find players iterate `playerTag.gameObjects`, or use the `Player` TransformVar hook for a single-player game.

A GameObject added to a Tag from code with `tag.Add(go)` (no `Tags` component) is not tracked when it is reparented: call `tag.Reindex(go)` afterwards so `InHierarchy` / `HasMalbersTagInChildren` stay correct.
