# Malbers Animal Controller — AI Agent Skills

Skills that teach an AI coding agent (Claude Code, or any agent that reads `SKILL.md` skills) how to work with the Animal Controller.

| Skill | Use it for |
|---|---|
| `malbers-ac-core` | MAnimal, States, Modes, Stances, Speeds, IDs, input, scripting |
| `malbers-ac-character-setup` | Setting up a new character prefab, layers, components |
| `creating-animal-states` | Creating a new State from your own animations (single loop up to ladder / climb) |
| `malbers-ac-modes` | Attacks, actions, emotes, combos, Mode animations |
| `malbers-ac-ai` | AI Brain, tasks, decisions, waypoints, converting a character to AI |
| `malbers-ac-damage-stats` | Stats, damage, Damageable, Zones |
| `malbers-ac-events-scriptables` | MEvents, Scriptable Variables, IDs, Conditions, Reactions |
| `malbers-ac-ik-aim` | IK Manager, Aim, Look At |
| `malbers-ac-riding` | Mounting and riding |
| `malbers-ac-super-item` | Weapons and held items (Super Item system) |

## Install

Copy the skill folders (not this README) into your project's agent skills folder, for example:

```text
<YourProject>/.claude/skills/malbers-ac-core/SKILL.md
<YourProject>/.claude/skills/creating-animal-states/SKILL.md
...
```

Copy only the folders; the `.meta` files are not needed there.

## Template scripts

The `templates/` files are saved as `.cs.txt` so Unity does not compile them while they sit inside `Assets`. When an agent (or you) uses a template, save it into the project with the `.cs` extension, for example `templates/Dash.cs.txt` → `Assets/.../States/Custom/Dash.cs`.
