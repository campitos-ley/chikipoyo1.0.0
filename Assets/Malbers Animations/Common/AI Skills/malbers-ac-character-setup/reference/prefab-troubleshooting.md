# Prefab variant troubleshooting (character prefabs)

AC characters are deep variant chains (`Human Base (Super Item)` → `Human Player (Super Item)` → your variant → your AI variant, plus scene instances). MAnimal Modes/States, Conditions2, Reactions2 and Super Item processors use `[SerializeReference]`, which makes prefab overrides fragile after package updates or type changes. Symptoms usually appear as console errors **when saving or editing a prefab**, often with no stack trace, and grepping the prefab you saved finds nothing because the bad data lives in a **descendant** (variant or scene instance).

Always fix overrides through the Editor (inspector right-click ▸ *Revert*, Overrides dropdown, or `PrefabUtility.GetPropertyModifications` / `SetPropertyModifications`), then save. Editing the `.prefab`/`.unity` YAML while the scene is open is overwritten by the next save. Back up first.

## Error → cause → fix

| Console message | Cause | Fix |
|---|---|---|
| `Unsupported type <SomeClass>` (native, no stack trace) on every prefab edit/save | A variant or scene instance still overrides a field at its **bare path** (e.g. `autoEquip = 1`) after an update changed that field from a simple value (bool/enum/int) to a class such as `BoolReference`. Unity cannot apply a leaf value to a class property. Searching for the class name finds nothing: the error names the *new* type | `Tools ▸ Malbers Animations ▸ Tools ▸ Stale Prefab Overrides ▸ Scan Open Scene(s)` / `Scan Selection` / `Scan Project (Scenes + Prefabs)`, then the matching `Clean ...` item. By hand: find `propertyPath: <field>` rows whose field is now a class and remove them |
| `Unsupported type <X>` that the stale-override scan does not find | A `[SerializeReference]` entry whose class no longer exists (renamed/removed Reaction, Condition, processor) | `Tools ▸ Malbers Animations ▸ Tools ▸ Missing Managed References ▸ Scan Open Scene(s)` / `Scan Selection` / `Scan Project (Prefabs + Assets)`, then `Clean Open Scene(s)` / `Clean Selection`. Logs are tagged `[Missing Managed Refs]` |
| `Could not update a managed instance value at property path 'managedReferences[<rid>]', with value '<asm> <OldClass>'` on scene load | A scene instance overrides fields of a `[SerializeReference]` object (identified by its rid) whose class was renamed or whose entry was re-created in the prefab under a new rid | Select the instance root; remove every property modification whose path contains that rid (`GetPropertyModifications` → filter → `SetPropertyModifications`), mark the scene dirty, save. The prefab asset itself is fine |
| `The serialized array of [SerializeReference] objects is missing entry for Refid <rid>` each time a **base** prefab is saved; at runtime conditions log `[Null] Condition [<i>] not Allowed. Please Check your conditions.` | A variant inserted an element into an inherited `[SerializeReference]` array (e.g. a `Conditions2` list), which bakes the base's rid values into `Array.data[i]` overrides. Later the base array was rebuilt with new rids | Search the project for the rid: it appears as a `value:` under `propertyPath: '...Array.data[i]'` in a descendant. Remove that whole array override on the variant (size + every `data[i]` + its own inserted `managedReferences[...]` rows) and re-express the change as a field override on the inherited element. Overrides on a missing rid are otherwise dropped **silently** |
| `Broken text PPtr in file(...)` on a `.controller` | Orphaned controller sub-assets | `animator-and-import.md` §6 |
| Changes to the base prefab do not reach your character | Your variant (or scene instance) overrides that field | Inspector: bold fields = overrides; right-click ▸ *Revert*; or Overrides dropdown ▸ Revert All |
| New list element on a variant shows the previous element's values | Unity copies the last element when an array grows (`arraySize++`); `UseConstant` flags and UnityEvent call lists are duplicated too | Reset the new element's fields explicitly (by hand or in your editor code) |

## Good practice for character prefabs

- Keep changes in the **lowest** variant that needs them: body/rig fixes on your base variant, input/camera on the player variant, brain/layers on the AI variant.
- Avoid inserting into inherited `[SerializeReference]` lists (States' Enter Conditions, Mode conditions, Reactions) on variants; add at the end or change fields of the inherited entries.
- After a package update: run the two scans above on the project, then open each character prefab once and save.
- AI variants must not carry player-only wiring (Player Core, `MInputLink`, UnityEvents that raise global MEvents such as camera or UI events) — see `malbers-ac-ai`.
