# How the game was made

What we built first, what our instructor said, and what changed because of it. The links go to the pull requests and
commits. Some later pull requests hold work on several parts; section 4 shows where each part is.

## 1. Short version

| When | Step | Where |
|---|---|---|
| 19-21 Dec 2026 | **Version 1: a train game.** The player drove the mail train on rails, with junctions, a brake, a horn and stations. | [#1](https://github.com/ikrakara/WhisperOnTheRails/pull/1), [#2](https://github.com/ikrakara/WhisperOnTheRails/pull/2), [#7](https://github.com/ikrakara/WhisperOnTheRails/pull/7), [#8](https://github.com/ikrakara/WhisperOnTheRails/pull/8), [#10](https://github.com/ikrakara/WhisperOnTheRails/pull/10), [#11](https://github.com/ikrakara/WhisperOnTheRails/pull/11), [#13](https://github.com/ikrakara/WhisperOnTheRails/pull/13), [#14](https://github.com/ikrakara/WhisperOnTheRails/pull/14) |
| 20-21 Dec | First NPC AI: A* on a grid, state machines for Mino and Hazel | [#6](https://github.com/ikrakara/WhisperOnTheRails/pull/6), [#9](https://github.com/ikrakara/WhisperOnTheRails/pull/9), [#15](https://github.com/ikrakara/WhisperOnTheRails/pull/15) |
| 21 Dec | **First feedback, new direction** | section 2 |
| 22 Dec | **Version 2: Pip on foot.** Noise, hiding, throwing, hop, the forest level, then the snow level. | [#18](https://github.com/ikrakara/WhisperOnTheRails/pull/18), [#19](https://github.com/ikrakara/WhisperOnTheRails/pull/19), [#20](https://github.com/ikrakara/WhisperOnTheRails/pull/20), [#21](https://github.com/ikrakara/WhisperOnTheRails/pull/21), [#23](https://github.com/ikrakara/WhisperOnTheRails/pull/23), [#24](https://github.com/ikrakara/WhisperOnTheRails/pull/24) |
| 23 Dec | New Pip and outfits, HUD, sounds, three hearts | [#25](https://github.com/ikrakara/WhisperOnTheRails/pull/25), [#26](https://github.com/ikrakara/WhisperOnTheRails/pull/26), [#27](https://github.com/ikrakara/WhisperOnTheRails/pull/27), [#28](https://github.com/ikrakara/WhisperOnTheRails/pull/28), [#29](https://github.com/ikrakara/WhisperOnTheRails/pull/29), [#30](https://github.com/ikrakara/WhisperOnTheRails/pull/30), [#31](https://github.com/ikrakara/WhisperOnTheRails/pull/31), [#32](https://github.com/ikrakara/WhisperOnTheRails/pull/32) |
| 23 Dec | **Second feedback, harder and richer game** | section 3 |
| 24 Dec | Badger, traps, chests, train ticket, new art and animations | [#33](https://github.com/ikrakara/WhisperOnTheRails/pull/33), [#36](https://github.com/ikrakara/WhisperOnTheRails/pull/36), [#38](https://github.com/ikrakara/WhisperOnTheRails/pull/38), [#39](https://github.com/ikrakara/WhisperOnTheRails/pull/39) |
| 25 Dec | Spider webs, a second hedgehog, more room to walk, NPC balance | [#40](https://github.com/ikrakara/WhisperOnTheRails/pull/40), [#41](https://github.com/ikrakara/WhisperOnTheRails/pull/41), [#42](https://github.com/ikrakara/WhisperOnTheRails/pull/42), [#43](https://github.com/ikrakara/WhisperOnTheRails/pull/43), [#44](https://github.com/ikrakara/WhisperOnTheRails/pull/44), [#45](https://github.com/ikrakara/WhisperOnTheRails/pull/45) |
| 26 Dec | Level map, big map, settings, level end show, more patrols and traps | [`a2db7f4`](https://github.com/ikrakara/WhisperOnTheRails/commit/a2db7f4), [`bc689bb`](https://github.com/ikrakara/WhisperOnTheRails/commit/bc689bb) |
| 26 Dec | Last NPC round: the fox keeps chasing after a miss, a pit hides Pip for a moment, slower badgers in L1 | [`27c42cb`](https://github.com/ikrakara/WhisperOnTheRails/commit/27c42cb), [`04a215b`](https://github.com/ikrakara/WhisperOnTheRails/commit/04a215b), [`4172651`](https://github.com/ikrakara/WhisperOnTheRails/commit/4172651), [`983be75`](https://github.com/ikrakara/WhisperOnTheRails/commit/983be75) |
| 26 Dec | Last fixes: animals no longer get stuck next to each other, solid burrows, footprints only on snow and ice | [`ea13081`](https://github.com/ikrakara/WhisperOnTheRails/commit/ea13081), [`3fa77c2`](https://github.com/ikrakara/WhisperOnTheRails/commit/3fa77c2) |

## 2. First feedback: from driving a train to walking as Pip

Our instructor saw the train version on 21 December. We did not repair it, we changed the game.

| Feedback | What we changed | Where |
|---|---|---|
| Only the train moves, and the movement is very limited | The player walks freely as Pip: sneak, run, hop, throw, hide in bushes | [#18](https://github.com/ikrakara/WhisperOnTheRails/pull/18) |
| The game is too basic | Noise that lights up the forest but wakes the animals, letter theft, an owl, two forest levels | [#18](https://github.com/ikrakara/WhisperOnTheRails/pull/18), [#19](https://github.com/ikrakara/WhisperOnTheRails/pull/19), [#20](https://github.com/ikrakara/WhisperOnTheRails/pull/20), [#23](https://github.com/ikrakara/WhisperOnTheRails/pull/23) |
| The story is not clear | A postman with letters for his friends and a train to catch, told on short cards at the start; now it is Christmas Eve and the letters are invitations to a party | [`01d8ef8`](https://github.com/ikrakara/WhisperOnTheRails/commit/01d8ef8), [`ef79aca`](https://github.com/ikrakara/WhisperOnTheRails/commit/ef79aca) |
| Come and get feedback during the week | We showed the new version two days later, see section 3 | |

What this meant for the game:

| Version 1 | Version 2 |
|---|---|
| The player is a train on fixed rails | The player is Pip, a hedgehog postman who walks freely |
| Brake, horn, junctions | Sneak, run, hop, throw, hide in bushes |
| Obstacles on the rails | Animals that hear and see the player |
| The train is what you drive | The train is the way home and the clock |

**What we kept:** the event channels, the game state manager, the timer, the menus, the audio system and the NPC AI
(A*, state machines, perception). Pip reports his place and speed through the same `TrainRuntimeState` as the train did,
so the animals did not need to know that the player had changed. The new parts of the
shared contract are in [CONTRACT.md](CONTRACT.md) as `contract-v4`.

## 3. Second feedback: harder and richer

Our instructor saw the new game on 23 December.

| Feedback | What we changed | Where |
|---|---|---|
| Make the game harder | A badger guard, sinking steps, falling into water costs a heart, hidden pits, spider webs | [`caf206c`](https://github.com/ikrakara/WhisperOnTheRails/commit/caf206c), [`40a82f8`](https://github.com/ikrakara/WhisperOnTheRails/commit/40a82f8), [`9122296`](https://github.com/ikrakara/WhisperOnTheRails/commit/9122296), [`9c93b03`](https://github.com/ikrakara/WhisperOnTheRails/commit/9c93b03) |
| More enemy NPCs | Badger with a lantern, giraffe trap, penguins whose footprints lead the badger to Pip; later one more fox and badger in L1 | [`caf206c`](https://github.com/ikrakara/WhisperOnTheRails/commit/caf206c), [`29e7902`](https://github.com/ikrakara/WhisperOnTheRails/commit/29e7902), [`18ae674`](https://github.com/ikrakara/WhisperOnTheRails/commit/18ae674), [`a2db7f4`](https://github.com/ikrakara/WhisperOnTheRails/commit/a2db7f4) |
| Extra houses in L2, some without mail | Three dark houses; which houses expect mail changes in every game | [`caf206c`](https://github.com/ikrakara/WhisperOnTheRails/commit/caf206c), [`da3d7e1`](https://github.com/ikrakara/WhisperOnTheRails/commit/da3d7e1) |
| Better animations when characters turn and move | All characters drawn again with front, side and back views, 12-frame walks and a small hop when they turn | [`9410cf7`](https://github.com/ikrakara/WhisperOnTheRails/commit/9410cf7), [`c78d1f9`](https://github.com/ikrakara/WhisperOnTheRails/commit/c78d1f9), [`1904326`](https://github.com/ikrakara/WhisperOnTheRails/commit/1904326), [`bfc2e92`](https://github.com/ikrakara/WhisperOnTheRails/commit/bfc2e92) |
| "Everyone does the same thing", develop it further | A task where the hop matters (lily pads and ice steps that sink), a train ticket on the ice island, footprints, chests, presents and feeders | [`caf206c`](https://github.com/ikrakara/WhisperOnTheRails/commit/caf206c), [`40a82f8`](https://github.com/ikrakara/WhisperOnTheRails/commit/40a82f8), [`b6ea243`](https://github.com/ikrakara/WhisperOnTheRails/commit/b6ea243) |
| Make the hedgehog a bit smaller | Pip was scaled down to 80 % | [`caf206c`](https://github.com/ikrakara/WhisperOnTheRails/commit/caf206c) |
| The owl and the turtle should stay | Both stayed and got new drawings | [`9410cf7`](https://github.com/ikrakara/WhisperOnTheRails/commit/9410cf7) |

## 4. Where each part was made

| Part | Main pull requests and commits |
|---|---|
| Level 1 | [#18](https://github.com/ikrakara/WhisperOnTheRails/pull/18), [#23](https://github.com/ikrakara/WhisperOnTheRails/pull/23), [#36](https://github.com/ikrakara/WhisperOnTheRails/pull/36), [#40](https://github.com/ikrakara/WhisperOnTheRails/pull/40), [`a2db7f4`](https://github.com/ikrakara/WhisperOnTheRails/commit/a2db7f4) |
| Level 2 | [#23](https://github.com/ikrakara/WhisperOnTheRails/pull/23), [#24](https://github.com/ikrakara/WhisperOnTheRails/pull/24), [#28](https://github.com/ikrakara/WhisperOnTheRails/pull/28), [#38](https://github.com/ikrakara/WhisperOnTheRails/pull/38), [`b6ea243`](https://github.com/ikrakara/WhisperOnTheRails/commit/b6ea243), [`cf383b4`](https://github.com/ikrakara/WhisperOnTheRails/commit/cf383b4) |
| NPC AI | [#6](https://github.com/ikrakara/WhisperOnTheRails/pull/6), [#9](https://github.com/ikrakara/WhisperOnTheRails/pull/9), [#19](https://github.com/ikrakara/WhisperOnTheRails/pull/19), [#20](https://github.com/ikrakara/WhisperOnTheRails/pull/20), [#26](https://github.com/ikrakara/WhisperOnTheRails/pull/26), [#27](https://github.com/ikrakara/WhisperOnTheRails/pull/27), [#39](https://github.com/ikrakara/WhisperOnTheRails/pull/39), [#43](https://github.com/ikrakara/WhisperOnTheRails/pull/43), [`caf206c`](https://github.com/ikrakara/WhisperOnTheRails/commit/caf206c), [`18ae674`](https://github.com/ikrakara/WhisperOnTheRails/commit/18ae674), [`cc499da`](https://github.com/ikrakara/WhisperOnTheRails/commit/cc499da), [`04a215b`](https://github.com/ikrakara/WhisperOnTheRails/commit/04a215b) |
| Player | [#18](https://github.com/ikrakara/WhisperOnTheRails/pull/18), [#29](https://github.com/ikrakara/WhisperOnTheRails/pull/29), [#30](https://github.com/ikrakara/WhisperOnTheRails/pull/30), [#32](https://github.com/ikrakara/WhisperOnTheRails/pull/32), [#41](https://github.com/ikrakara/WhisperOnTheRails/pull/41) |
| UI and HUD | [#2](https://github.com/ikrakara/WhisperOnTheRails/pull/2), [#23](https://github.com/ikrakara/WhisperOnTheRails/pull/23), [#25](https://github.com/ikrakara/WhisperOnTheRails/pull/25), [#31](https://github.com/ikrakara/WhisperOnTheRails/pull/31), [#42](https://github.com/ikrakara/WhisperOnTheRails/pull/42), [`a2db7f4`](https://github.com/ikrakara/WhisperOnTheRails/commit/a2db7f4), [`bc689bb`](https://github.com/ikrakara/WhisperOnTheRails/commit/bc689bb) |
| Art and animation | [#15](https://github.com/ikrakara/WhisperOnTheRails/pull/15), [#21](https://github.com/ikrakara/WhisperOnTheRails/pull/21), [#29](https://github.com/ikrakara/WhisperOnTheRails/pull/29), [#33](https://github.com/ikrakara/WhisperOnTheRails/pull/33), [#36](https://github.com/ikrakara/WhisperOnTheRails/pull/36), [#44](https://github.com/ikrakara/WhisperOnTheRails/pull/44) |
| Audio | [#8](https://github.com/ikrakara/WhisperOnTheRails/pull/8), [`7f60368`](https://github.com/ikrakara/WhisperOnTheRails/commit/7f60368), [`9ed8698`](https://github.com/ikrakara/WhisperOnTheRails/commit/9ed8698) |
| Traps and items | [#38](https://github.com/ikrakara/WhisperOnTheRails/pull/38), [#42](https://github.com/ikrakara/WhisperOnTheRails/pull/42), [`40a82f8`](https://github.com/ikrakara/WhisperOnTheRails/commit/40a82f8), [`9122296`](https://github.com/ikrakara/WhisperOnTheRails/commit/9122296) |

## 5. What we removed, and why

| Removed | Why |
|---|---|
| Driving the train, junctions, horn as a control | New direction after the first feedback |
| Dash and whisper keys | Playing showed that nobody needed them ([`f18750c`](https://github.com/ikrakara/WhisperOnTheRails/commit/f18750c)) |
| Foxes on the minimap | The game was too easy ([`f18750c`](https://github.com/ikrakara/WhisperOnTheRails/commit/f18750c)) |
| Zone names in the middle of the screen, many hint texts | They covered the game ([`6c136ea`](https://github.com/ikrakara/WhisperOnTheRails/commit/6c136ea)) |
| Signal lamp task in L2 | Replaced by the train ticket, which fits the story ([`b6ea243`](https://github.com/ikrakara/WhisperOnTheRails/commit/b6ea243)) |
| Lantern Festival story | The pictures show Christmas, so the story is Christmas Eve now |

## 6. Who did what

| | Ikranur Kara | Sema Nur Yagci |
|---|---|---|
| Version 1 | Train, rails, game flow, UI, audio | A*, state machines, perception, test scene |
| Version 2 | Pip, levels, noise, HUD, story cards | Hearing, letter theft, owl, NPC drawings |
| After the second feedback | Badger guard, traps, items, level design, menus | New animations, penguins, NPC memory and balance, outfits |

We worked on own branches and joined them with pull requests.
