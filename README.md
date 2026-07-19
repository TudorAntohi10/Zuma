# Zuma – Jungle Adventure

A 2D ball-matching game built in Unity 6, inspired by the classic Zuma arcade game.

---

## How to Play

A chain of coloured balls crawls along a curved path toward the exit. If any ball reaches the end, you lose a life. Clear all balls before that happens to win the level.

| Input | Action |
|---|---|
| Move mouse | Aim the shooter |
| Left click | Fire a ball |
| Right click | Swap current ball with the next ball |

**Scoring** – every ball popped scores 100 points. Chain reactions (matches triggered by a gap closing) multiply your score quickly.

**Lives** – you start with 3 lives. Each ball that reaches the exit costs one life. Lose all three and the level ends.

**Progression** – completing a level unlocks the next one. Progress is saved automatically via Unity PlayerPrefs.

---

## Match Mechanic

Balls do **not** pop automatically when three or more of the same colour line up. You must shoot a matching colour into the group to trigger the pop. This keeps the player actively engaged rather than watching passive chain reactions.

---

## Special Balls

Every 8 shots the shooter loads a special ball (shown by a pulsing colour on the barrel).

| Ball | Colour | Effect |
|---|---|---|
| **Slow** | Cyan | Slows the entire chain to 40% speed for 4 seconds |
| **Bomb** | Orange | Explodes and removes up to 5 balls around the impact point |

In addition, **Reverse balls** appear naturally inside the chain (every ~10 spawned balls in Level 3). They look like a normal coloured ball with a right-pointing triangle. Popping one as part of a 3+ match sends the entire chain rolling backward for 3 seconds, giving you breathing room.

---

## Levels

| Level | Chain Speed | Pre-placed balls | Total balls | Notes |
|---|---|---|---|---|
| **Level 2** | 0.9× | 60 | 135 | Standard curved path, moderate difficulty |
| **Level 3** | 1.05× | 40 | 66 | Faster chain, insert pushes balls forward, contains Reverse balls |

Both levels open with an **intro animation**: the pre-placed balls rush in from the path entrance over roughly 2 seconds. The shooter is locked during this animation.

---

## Code Architecture

| Script | Responsibility |
|---|---|
| `BallChain.cs` | Core simulation – spawning, advancing, gap tracking, match detection, special effects, intro animation |
| `Ball.cs` | Per-ball data (colour, path distance, reverse marker visual) |
| `Shooter.cs` | Rotates toward the mouse, fires projectiles, manages current/next ball queue and special ball rotation |
| `ProjectileBall.cs` | Moves the fired ball, detects collision with the chain, calls `InsertProjectile` |
| `PathManager.cs` | Catmull-Rom spline – converts a distance value to a world position and tangent direction |
| `GameManager.cs` | State machine (Playing / Won / Lost), score, lives, level unlock on win |
| `UIManager.cs` | Score display, lives display, progress counter, floating score popups |
| `GameData.cs` | PlayerPrefs wrapper for level unlock state and volume settings |
| `AudioManager.cs` | Singleton audio source manager for music and SFX |
| `MainMenuManager.cs` | Wires up level buttons and the exit button on the main menu |

### Key design notes

- **Path distance system** – balls are never stored as world positions. Each ball holds a single `float distanceOnPath`. `PathManager.GetPosition()` converts that to a world position every frame. This makes reversals, gap tracking, and speed scaling trivial.
- **Gap tracking** – a sorted `List<int> gapFrontIndices` records where gaps exist in the chain. The front segment advances normally; segments behind a gap wait until the gap closes before they move.
- **Chain states** – `BallChain` runs a small state machine: `Advancing → Reversing → Paused → Advancing`. A normal match triggers a 0.35 s recoil; a Reverse ball triggers a 3 s full reversal at reduced speed.

---

## Editor Tools (Unity Menu → Zuma)

| Menu item | What it does |
|---|---|
| **Zuma / Setup Main Menu UI** | Disables level buttons 4–6, applies semi-transparent gold colours to buttons 1–3, removes the settings panel, makes LevelPanelBorder transparent. Run this if the MainMenu scene ever reverts, then press Ctrl+S. |
| **Zuma / Setup Main Menu Background** | Imports `Assets/Images/MainMenuBackground.png` as a sprite and adds it as a full-screen background image behind the canvas. |
