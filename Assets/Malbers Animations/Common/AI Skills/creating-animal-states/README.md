# creating-animal-states

An AI-agent skill for **Malbers Animal Controller (AC) 1.5.x** in Unity. It teaches an agent (Claude Code or any agent that reads skills) to create new **States** — Dash, Hover, Crawl, Vault, Grapple, Wall Cling... — and to tune the built-in ones, without the usual "stuck in `[Pending]`" or "never exits" mistakes.

A State in AC is three things that must agree: a **C# script** (a `State` ScriptableObject subclass), a **StateID asset**, and an **Animator sub-state machine** whose animations are tagged with the StateID name. This skill walks the agent through all three, plus adding the State to the character.

**You bring the animations.** A State cannot work without at least one animation clip, and the agent does not make or guess clips: it builds the State around the clips you give it. That can be a single looping clip (hover, stunned, hang), a one-shot (vault), a set of directions for a blend tree (crawl), or a full enter / loop / exit set with variants and IK like the shipped Free Climb and Ladder. If you do not have the clips yet, the agent gives you the exact list to make or buy.

## What's inside

| File | What it is |
|---|---|
| [SKILL.md](SKILL.md) | The skill the agent loads: when to use it, the workflows, the rules AC enforces, common mistakes, verification |
| [EXAMPLE-PROMPTS.md](EXAMPLE-PROMPTS.md) | Prompts you can copy, from "just do it" to fully specified |
| [reference/animation-sets.md](reference/animation-sets.md) | Which clips a State needs, in six tiers from one loop to Ladder-style sets, with the shipped layouts and a clip list to send to an animator |
| [reference/intake-questions.md](reference/intake-questions.md) | The questions the agent asks before building (animations, activation, exit, priority...) and the **State Design Sheet** it fills in |
| [reference/animator-recipe.md](reference/animator-recipe.md) | Animator layouts per animation set, exact transition settings, Animator behaviours, manual and scripted build steps |
| [reference/state-lifecycle.md](reference/state-lifecycle.md) | How MAnimal drives a State every frame: activation gate, exit, Limits, Speed Sets |
| [reference/state-api.md](reference/state-api.md) | Every overridable hook, call, flag and inspector field |
| [reference/built-in-states.md](reference/built-in-states.md) | The shipped States, their settings, and which one to copy for a new idea |
| [templates/Dash.cs.txt](templates/Dash.cs.txt) | A complete, commented custom State (input, additive movement, three exits, Speed Set, editor defaults) |
| [templates/Editor/StateAnimatorSetup.cs.txt](templates/Editor/StateAnimatorSetup.cs.txt) | Editor helper: reports a controller, lists clips in a folder, builds a State's sub-state machine with the right tags and transitions, and adds blend trees, entry variants and exit variants |

## Install

Copy the whole `creating-animal-states` folder into your project's `.claude/skills/` folder (or your agent's skills folder). Nothing goes into `Assets/` until the agent creates the State.

The agent works best when it can see your Unity Editor (for example through an MCP for Unity server): it can then read your character, Animator controller and clips itself and ask you fewer questions. Without Editor access it writes the files and gives you step-by-step instructions for the Animator and inspector parts.

## How a session goes

1. **You describe the State** — see [EXAMPLE-PROMPTS.md](EXAMPLE-PROMPTS.md).
2. **The agent checks it should be a State** and not a Mode (attack, emote) or a Stance (crouch, aim).
3. **The agent asks what it can't find out** — first your **animations** (which clips, their role: enter / loop / exit, root motion or in place), then how it starts, how it ends and what it should beat. Answer "you decide" to anything except the animations and it uses sensible defaults.
4. **The agent shows a State Design Sheet** — one page with every decision. Confirm or correct it.
5. **The agent builds**: StateID asset → script → compile → Animator sub-state machine → adds the State to the character at the right priority → Speed Set and input.
6. **You test** (the agent will not enter Play Mode unless you ask). The SKILL.md Verification section tells you which console lines to expect.

## Have these ready

- The character prefab (or scene object) that gets the State.
- The animation clips (required): where they are, what each one is for, which ones loop, whether they have root motion, and for clips that travel (vault, climb cycle) the height or distance they were made for.
- The button that triggers it, if any (and whether it is press or hold).
- What should stop it, and what it should go to afterwards.

## Requirements and limits

- Animal Controller 1.5.x, Unity 6. Uses the AC Animator parameter contract (`State`, `StateOn`, `LastState`, `StateEnterStatus`, `StateExitStatus`, `StateFloat`).
- Custom State scripts should live **inside the `MalbersAnimations` assembly** (under `Assets/Malbers Animations/Common/Scripts/`, not `Editor/`). Some members a State overrides, such as `Reset()`, are `internal`.
- Things that play *on top of* a State (attacks, hit reactions, emotes) are Modes; things that change posture inside a State are Stances. Those have their own skill (`malbers-ac-modes`).
- Related skills in the same suite: `malbers-ac-core` (how MAnimal moves, IDs, input), `malbers-ac-modes`, `malbers-ac-ai` (making AI use the State), `malbers-ac-character-setup`.
