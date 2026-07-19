# Jungle Adventure – Project Development Report

**Course:** Game Development  
**Engine:** Unity 6 (2D)  
**Language:** C#  
**Author:** Tudor Antohi

---

## 1. Project Overview

Jungle Adventure is a 2D ball-matching game inspired by the classic arcade title *Zuma*. The player controls a rotating shooter placed at the centre of the screen and fires coloured balls into a chain that crawls along a curved path. The goal is to clear all balls before any of them reach the exit at the end of the path. The project was built entirely from scratch in Unity 6, with all game logic, visual rendering, and UI implemented in custom C# scripts — no third-party gameplay libraries were used.

---

## 2. Core Technical Systems

### 2.1 Path and Movement — Distance-Based Positioning

One of the first architectural decisions was how to store and move balls along the path. A naive approach would be to store each ball's world position and move it by following the curve manually every frame. Instead, every ball stores a single `float distanceOnPath` — a scalar value representing how far along the path it has travelled. The `PathManager` component converts that distance to a world position on demand via `GetPosition(float distance)`.

The path itself is a **Catmull-Rom spline** built from a set of designer-placed waypoints. At startup the spline is sampled into a lookup table of evenly-spaced points and cumulative distances. `GetPosition` then performs a binary search into that table and linearly interpolates between the two nearest samples. This gives smooth, curve-following movement at constant speed without any per-frame integration errors.

The benefit of the distance system is that operations like reversals, gap detection, and speed scaling reduce to simple arithmetic on floats rather than 2D vector math.

### 2.2 Gap Tracking

When a group of balls is removed from the middle of the chain (by a match or a bomb), a gap opens. The chain segment in front of the gap should continue advancing, while the segment behind should stop and wait — this is the authentic Zuma "reverse-and-close" feel.

This was solved with a `List<int> gapFrontIndices` — a sorted list where each entry is the index of the first ball in a segment that has a gap behind it. On every frame, only balls below the first gap index are advanced. When the gap closes (the distance between the two segments drops to `ballDiameter`), that index is removed and the next gap, if any, becomes active. This correctly handles multiple simultaneous gaps from chain reactions.

### 2.3 Chain State Machine

The `BallChain` class runs a three-state machine:

- **Advancing** — normal forward movement, new balls spawn at the entrance.
- **Reversing** — after any match, the chain moves backward for a short time. A normal match triggers 0.35 seconds of fast recoil; a special *Reverse Ball* in the chain triggers 3 seconds of slower reversal, rewarding the player for targeting it.
- **Paused** — a brief 0.25-second pause after reversal before advancing resumes, giving the player a moment to react.

### 2.4 Runtime Sprite Generation

No external art assets were used for the balls or special markers. Both the circle (ball body) and the triangle (reverse-ball marker) sprites are generated at runtime by writing directly to `Texture2D` pixel arrays:

- The **circle sprite** uses a per-pixel distance-from-centre calculation with diffuse shading, a specular highlight, and rim darkening to produce a convincing 3D-lit sphere entirely in code.
- The **triangle sprite** uses a sign-of-cross-product test (the standard point-in-triangle algorithm) to fill the correct pixels. Both sprites are cached in static fields so they are only generated once per session.

The reverse-ball triangle colour is derived from the host ball's colour using Unity's `Color.RGBToHSV` / `HSVToRGB` functions: the hue is preserved exactly while the Value channel is pinned to 0.28, producing a clearly readable dark variant of whatever colour the ball is.

---

## 3. Gameplay Design Decisions

### 3.1 Manual Match Trigger

In the original Zuma, three or more adjacent same-colour balls pop automatically. In this project the mechanic was deliberately changed: balls never pop on their own — the player must shoot a matching colour into the group. This increases the skill ceiling and prevents passive wins where the chain self-destructs without player input.

### 3.2 Intro Animation

Each level begins with a pre-placed set of balls rushing from the path entrance to their starting positions. The shooter is locked during this animation. The distance each ball travels is capped to a fixed constant (`IntroTravelDistance = 8` units) rather than a timer, ensuring the chain always stops at a consistent position regardless of frame rate. A fill function runs every frame during the intro to prevent any visual gap at the path entrance.

### 3.3 Level Progression and Difficulty

| | Level 2 | Level 3 |
|---|---|---|
| Chain speed | 0.9 | 1.05 |
| Pre-placed balls (intro) | 60 | 40 |
| Total balls | 135 | 66 |
| Insert behaviour | Balls push backward | Balls push forward |
| Reverse balls | No | Yes (every ~10 spawns) |

Level 3 introduces the forward-push insert mode: when a ball is fired into the chain, it pushes the balls ahead of it forward rather than compressing those behind. This changes the player's spatial reasoning about where to aim.

---

## 4. Challenges and Solutions

| Challenge | Solution |
|---|---|
| Multiple gaps breaking chain movement | Replaced single `int gapFrontIndex` with a sorted `List<int>`, allowing independent gap segments to be tracked and closed in order |
| Balls piling up at path origin during reversal | Updated `ReverseChain` to enforce `ballDiameter` spacing while moving backward, preventing overlap at distance 0 |
| Firing at the very back of the chain teleporting ball to origin | `InsertBall` was placing the new ball at `0f` in `insertPushesForward` mode; fixed to use `chain[0].distanceOnPath - ballDiameter` as in the standard branch |
| Triangle tint colour always rendering black | Unity SpriteRenderer tint is multiplicative — a black-pixel sprite multiplied by any colour stays black. Fixed by generating white pixels in the triangle texture so the tint colour shows correctly |
| Unity overwriting external YAML scene edits on save | Created a Unity Editor script (`MainMenuUISetup.cs`) that applies all UI configuration through the Unity API from inside the editor; running it and pressing Ctrl+S makes the changes permanent |

---

## 5. Tools and Editor Utilities

Two editor-only utilities were written under `Assets/Editor/`:

- **MainMenuUISetup** — configures the main menu with one click: hides unused level buttons, applies semi-transparent gold button colours, and removes the audio settings panel.
- **MainMenuBackgroundSetup** — imports the background image as a sprite and creates a full-screen UI image behind the canvas, along with a darkening overlay to improve button readability.

Both are accessible from the **Zuma** menu in the Unity editor toolbar.

---

## 6. Conclusion

This project provided hands-on experience with several important areas of game development: spline mathematics and distance-based movement, state machine design for game feel, procedural sprite generation, Unity UI architecture, and the challenges of managing mutable ordered data structures (the ball chain) under concurrent operations like insertions, deletions, and gap tracking. The result is a functional, playable game with two distinct levels and a polished main menu.
