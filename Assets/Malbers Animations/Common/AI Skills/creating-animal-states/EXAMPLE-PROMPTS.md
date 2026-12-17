# Example Prompts

Copy one, replace the parts in `<angle brackets>`. The more of the [intake questions](reference/intake-questions.md) a prompt answers, the fewer questions the agent asks back. Any answer can be "you decide", except the animations: every State needs clips, and you provide them (see [which clips each kind of State needs](reference/animation-sets.md)).

## 1. Minimal — let the agent ask

```text
Create a new Animal Controller state called <Dash> for <my horse prefab>.
Ask me what you need first.
```

The agent looks at the character, then asks one grouped list of questions (animations, how it starts, how it ends, priority) and shows a design sheet before building anything.

## 2. Typical — animations and behaviour

```text
Add a Dash state to Assets/Characters/Horse/Horse Player.prefab.

Animations (Assets/Characters/Horse/Anims/Dash.fbx):
- Horse_Dash: loop, in place
- Horse_DashStop: one-shot, plays when the dash is stopped by a wall

Starts: "Dash" button (press), only from Idle or Locomotion, 0.5 s cooldown.
While active: fast forward burst, no steering, stays on the ground.
Ends: after 0.4 s, when hitting a wall (play DashStop), or when the ground disappears (go to Fall).
Priority: above Locomotion and Jump, below Fall and Death.
Build the Animator part too. Don't enter Play Mode.
```

## 3. Hold-to-stay state with enter / loop / exit clips

```text
Create a Hover state for my dragon (Assets/Dragon/Dragon.prefab, controller Dragon AC.controller).
Clips are in Assets/Dragon/Animations/Hover/: Hover_Start, Hover_Loop, Hover_Land.
They are root motion for Start and Land, in place for Loop.
Hold the "Hover" input to stay, release to drop into Fall. Only usable while Fly is active.
Allow the Bite attack mode while hovering. Slow up/down movement with the camera.
```

## 4. Automatic (world-triggered) state

```text
I need a WallCling state for the human: when the character is falling and touches a wall
on the "Climbable" layer it grabs it and slides down slowly. Jump input jumps off the wall.
Clips: WallCling_Enter (one-shot), WallCling_Loop, WallCling_JumpOff. Humanoid, in place.
No input to enter — it should start on its own. Copy whatever built-in state is closest.
```

## 5. One-shot state driven by the animation

```text
Make a Vault state for the human: when running at a low obstacle (under 1.2 m, layer "Vault")
the character vaults over it. One root-motion clip: Human_Vault.
The state should end when the animation is ~85% done. No modes during it.
Smaller capsule while vaulting.
```

## 6. Programmatic state (zone / event / AI)

```text
Create a Captured state (net trap). It only starts from code or a Zone, never from input.
It locks movement and input, plays Captured_Loop, and lasts until something calls
State_Allow_Exit or after 5 seconds. Death must still be able to interrupt it.
AI characters will use it too.
```

## 7. A complex set — ladder / climb style

```text
Create a PoleClimb state for the human (Assets/Characters/Hero/Hero.prefab).
Clips in Assets/Characters/Hero/Anims/Pole/ (Humanoid, all root motion except the idles):
- Pole_Enter_Bottom, Pole_Enter_Top (one-shots)
- Pole_Idle (loop), Pole_Up, Pole_Down (one cycle each, 0.5 m per cycle)
- Pole_Exit_Top (climbs onto the platform), Pole_Exit_Bottom (steps off)
Starts with "Interact" next to a pole (layer "Pole"). Up/Down with the movement input.
Exits at the top or bottom of the pole, or drops into Fall with "Jump".
Use the shipped Ladder state as the model. Hands should stay on the pole (IK).
```

## 8. No animations yet

```text
I want a Crawl state for my soldier but I don't have the animations yet.
Tell me exactly which clips I need (loop / root-motion notes, poses they start and end in)
so I can send the list to my animator. Don't build the Animator part.
If I ask for it later, test the logic with the Locomotion clips as placeholders.
```

## 9. Planning only

```text
I want my wolf to dig a hole when standing on soft ground and pressing "Interact".
Don't build anything yet — tell me whether this should be a State or a Mode,
what animations I need, and show me the State Design Sheet.
```

## 10. Tune a built-in state instead

```text
My human jumps while attacking and can double jump forever.
Fix it on the Jump state of this character only (don't change other characters).
```

## 11. Debug an existing custom state

```text
My custom Slide Kick state activates (console says "Activated") but the animation never plays
and the character is stuck. Here is the script: <paste>. Find the problem.
```

---

### What the agent will ask if you leave it out

- **Animations** (always, and never "you decide"): which clips exist per role (enter / loop / exit / variants), where they are, root motion or in place, which ones loop, and the distance or height travelling clips were made for.
- **Start**: input name and press/hold, or the world condition, or "only from code"; from which states.
- **During**: who moves the character, steering, ground/air/free movement, collider, modes and stances allowed.
- **End**: what ends it and where it goes next; per-reason exit animations.
- **Priority**: which states it beats and which beat it.
- **Who uses it**: player, AI, or both.
- **Testing**: whether it may enter Play Mode.

Full list with defaults: [reference/intake-questions.md](reference/intake-questions.md).
