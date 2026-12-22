# Whisper on the Rails

A 2D top-down stealth-delivery game made in **Unity 6.3 LTS (6000.3.31f1)** for CSE 4213 Game Programming.
**Track: 2D.**

Pip, a little hedgehog postman, steps off the night mail train and has until midnight to deliver the
Lantern Festival invitations to shy forest friends. **Sound is light:** every step lights up the dark
forest a little, but it also tells Hazel the fox where Pip is. Sneak, hide in bushes, throw acorns to
lure enemies away, and get back on the train before it leaves.

## Team
| Member | Main areas |
|---|---|
| Ikranur Kara | Player (Pip), game feel, UI and HUD, train station and level flow, level zones, core events and game state |
| Sema Nur Yagci | NPC and enemy AI (state machines, perception, A* pathfinding), NPC data, NPC art and animation tools |

## Controls
| Action | Keyboard | Gamepad |
|---|---|---|
| Move | Arrow keys or WASD | Left stick |
| Run | Left Shift | Right trigger |
| Sneak (silent steps) | C | Left trigger |
| Hop | Space | South button |
| Dash | Left Ctrl | East button |
| Whisper | F | North button |
| Throw acorn (at the cursor ring) | Q | Right bumper |
| Give the letter | E | West button |
| Pause | Esc | Start |

## How to play
1. The train arrives and Pip steps off. Read the intro cards (Space).
2. Follow the NEXT line, the lantern path and the minimap to each recipient: Mino, Grandpa Turtle, Mother Owl.
3. Stand at the mailbox and press **E**. Pip whispers and the shy friend comes to take the letter.
4. Keep the noise meter low. Hazel hears loud steps, steals a letter if she catches Pip and runs to her
   burrow; touch the burrow to get it back. The owl wakes up on noise and calls Hazel.
5. When all letters are delivered, board the train at the glowing sign before the clock reaches midnight.

**Win:** board the train after the last delivery. **Lose:** the train leaves (timer runs out) or Pip's health reaches zero.

## Levels
- **L1 Lantern Woods**: three sections with rising difficulty: Lantern Village (safe, learn to deliver),
  Willow Stream (stepping stones, water is slow and noisy), Whisper Grove (dark, Hazel on guard, a sleeping owl).
- **L2 Midnight Snow**: the same woods at midnight in the first snow: darker night, 2:30 instead of 3:00, steps are 35% louder on crunchy snow, a second Hazel near the village and a second owl.

## Features mapped to the rubric (2D track)
| Criterion | What we built | Where |
|---|---|---|
| NPC and enemy AI (25) | **Hazel** (enemy): Patrol, Investigate (noise), Chase, Attack (steals a letter), Flee to burrow. **Mino / Turtle / Mother Owl** (shy recipients): Idle, Alert, Hide, Approach. **Owl**: Sleep, Awake, Alarm (alerts Hazel). Detection: range + line of sight with `Physics2D.Raycast`, plus hearing through noise events. Grid A* pathfinding around obstacles. All values in `NPCData` ScriptableObjects. Debug: press F1 in game for the AI overlay (state, sight ray, A* path); scene `Level/Sandbox_Sema` + T runs 16 automated AI checks | `Assets/_Project/AI`, `Data/NPC` |
| Player control and game feel (15) | New Input System, acceleration curve, **coyote time** and **hop buffer**, dash buffer, screen shake, squash and stretch, dust and noise rings, wading in water, controls explained in game (cards, key bar) | `Player/Scripts/PipMotor.cs`, `PipInput.cs`, `PipData.asset` |
| Core loop and game state (10) | Clear goal, win (board the train) and lose (time out / health), main menu, pause, game over, restart, next level, central `GameStateManager` | `Core/Runtime/GameStateManager.cs`, `UI` |
| Level design (10) | Two levels; L1 has three sections with rising difficulty; ground built on a **Tilemap**; guided by the lantern path, signs and the minimap | `Scenes/L1.unity`, `Scenes/L2.unity`, `Player/Editor/ZonesSetup.cs` |
| 2D physics and interaction (8) | Rigidbody2D, colliders, triggers and layers; interactive objects: acorns (throw and pick up), bushes (hide), water zones, mailboxes, burrow (get letters back), train door | `Player/Scripts`, `Delivery` |
| UI and HUD (8) | Health, acorns, invitations, train clock, noise meter, minimap, prompts; text updates through events (`OnTimerTick`, `OnDeliveryCompleted`, acorn `CountChanged`); keyboard and gamepad menus | `Player/Scripts/TopBar.cs`, `UI` |
| Visuals and animation (7) | Animator with transitions for Pip (idle, walk, run, sneak, hop, dash, hit); NPC frame animation; particles for dust, steam, hearts, falling leaves and snow; URP 2D lights and post-processing | `Art/Characters`, `Player/Data` |
| Audio (5) | Music, ambience and sound effects for steps (per surface), hop, dash, splash, whisper, acorns, delivery and train whistle; volume sliders in the settings menu | `Audio` |
| Code architecture (7) | Small single-purpose components, ScriptableObject data and event channels between systems, interfaces (`IStationRecipient`, `IInteractable`), meaningful Git history through feature branches and pull requests | whole project |
| Build, stability and performance (5) | Windows standalone build, no Console errors | `Builds/` (not in Git) |

## Credits
| Asset | Author / source | License |
|---|---|---|
| Music "Iced Village" | TAD (OpenGameArt) | CC0 / CC-BY (see asset page) |
| Jump sounds | 0f9ran, EZduzziteh (OpenGameArt) | CC0 |
| Tiny Town tiles | Kenney | CC0 |
| Font Liberation Sans | Red Hat | SIL Open Font License |
| Other sprites and sound effects | made for this project by the team (see the AI note) | - |

## AI note
We used AI tools as assistants during development: to draft pixel-art sprites and synthesized sound
effects, to suggest and review code, and to help write editor tools and this README. All gameplay and AI
code was reviewed, tested and integrated by us, and we can explain every part of it.
