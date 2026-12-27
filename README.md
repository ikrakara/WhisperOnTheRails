# Whisper on the Rails

**CSE 4213 Game Programming · Track: 2D · Unity 6.3 LTS (6000.3.31f1) · Windows**

How the game changed after each feedback: [Docs/DEVELOPMENT.md](Docs/DEVELOPMENT.md)

A top-down stealth-delivery game. It is Christmas Eve, and Pip, a small hedgehog postman, brings the invitations
for the party. In each of the two levels he has to deliver three letters in a dark
forest and get back on the night train before it leaves. **Every step lights up the forest, but it also
makes noise**, and the animals hear it.

- **Win:** deliver three letters in each level (in L2 also find the train ticket) and board the train. Finish both levels.
- **Lose:** the three-minute clock runs out, or Pip loses all three hearts. A fox bite, a fall into the water and a
  hidden pit cost one heart each.

Under **Your Pip** in the main menu you choose who carries the mail, Pip or Pippelle, and what they wear: hat, hat
colour, bag and a scarf for the snow. It changes only the look, both play the same.

## How to run
- **Play the build:** unzip the Windows build and start `WhisperOnTheRails.exe`. Keep all files of the folder together.
- **Open the project:** Unity 6000.3.31f1, scene `Assets/_Project/Scenes/MainMenu.unity`, then Play.

## Controls
| Action | Keyboard | Gamepad |
|---|---|---|
| Move | WASD or arrow keys | Left stick |
| Run (loud) | Left Shift | Right trigger |
| Sneak (quiet) | C | Left trigger |
| Hop over water | Space | South button |
| Throw an acorn (L1) or a snowball (L2) | Q | Right bumper |
| Give or take a letter, open, eat | E | West button |
| Big map | M (M or Esc closes it) | Select |
| Pause | Esc | Start |
| AI debug overlay | F1 | - |

## Animals and their AI
| Animal | What it does | States |
|---|---|---|
| **Hazel, the fox** | Hears noise, chases Pip, bites and steals a letter; get it back from her burrow. If she loses him, she searches the last place she saw him. When she has not met him for a while, she follows his scent; a bush covers it. A loud noise brings her running. | Patrol, Investigate, Chase, Attack, Flee |
| **Badger guard** | Sees Pip in his lantern light and takes him back to the train. After the last letter he whistles for Hazel instead. Remembers where he saw him last and follows penguin footprints. | Patrol, Suspect, Chase, Search, Track |
| **Owl** | Sleeps until it hears noise. If it sees Pip, it calls Hazel. | Sleep, Awake, Alarm |
| **Penguin** (L2) | Follows Pip and leaves footprints that lead the badger to him. A snowball distracts it. | Idle, Follow, Play |
| **Mino, Turtle, Mother Owl** | Wait for their letters, but noise scares them. While a fox is near they hide and take no letter. | Idle, Alert, Hide, Approach |
| **Giraffe** (L1) | Spits an acorn at Pip when he walks or runs near it, and the thump is loud. Sneaking is safe. | - |

Pip is invisible to all animals while he hides in a bush, and for 2.5 seconds after he falls into a pit. A thrown acorn or snowball draws Hazel to the place where it lands. The badger stops and turns his light to it.

## Levels
- **L1 Lantern Woods:** Lantern Village (safe start), Willow Stream (lily pads that sink, a badger) and
  Whisper Grove (dark, with Hazel, a second badger, an owl and two giraffes). A young, slow fox sleeps near the first house and comes out after the first letter. Hidden chests hold a potion or nothing, strawberries give a heart back
  (with full hearts Pip leaves them for later, but a potion is wasted),
  and three leaf piles hide a pit; once it is open it stays open. Two spider webs hold Pip for two seconds, and Hazel hears him struggle; sneaking
  through them is safe.
- **L2 Midnight Snow:** ice is slippery, snow is louder, and there are two foxes, two badgers, two owls and three
  penguins. Only three of the six houses expect a letter, and they change every time. Pip also needs his train
  ticket: a snowman conductor on the ice island has it. One of the seven presents is full, one of the three winter feeders is
  open, and four piles of snow hide a pit.
- **The Night Line:** the level map after Play. L2 opens when L1 is finished, and the best result (hearts, then time) is saved. A better one shows "New record!".

## Settings
In the main menu and in the pause menu: music and sound effects with a mute button each, full screen, key hints and
screen shake. "Reset progress" (main menu only) locks L2 again and clears the best results.

## Rubric
| Criterion | What we built | Where (`Assets/_Project`) |
|---|---|---|
| NPC and enemy AI (25) | One state machine class for all NPCs, one class per state. Sight with range and a line-of-sight raycast (`Physics2D.Linecast`), the badger also with a view cone; hearing through noise events. A* pathfinding on a grid. Values in `NPCData` assets. | `AI`, `Data/NPC` |
| Player control (15) | Input System, acceleration, coyote time, hop buffer, screen shake, squash and stretch. Start cards and a key bar explain the controls in the game. | `Player/Scripts/PipMotor.cs`, `PipWater.cs` |
| Core loop (10) | Main menu, level map with saved progress, pause, restart, win and lose, next level, all through one `GameStateManager`. | `Core`, `UI` |
| Level design (10) | Two levels with a Tilemap ground. Paths, lanterns, signs, a minimap and a big map (M) guide the player; at a mailbox the camera moves closer. | `Scenes/L1.unity`, `L2.unity` |
| Physics and interaction (8) | Rigidbody2D, colliders, triggers and layers. Bushes, water, sinking ice, throwables, mailboxes, burrows, chests, presents, winter feeders, pits, spider webs, train ticket. | `Player`, `Delivery`, `Interactables` |
| UI and HUD (8) | Hearts, letters, clock, noise meter and minimap, updated through events. Menus work with keyboard and gamepad. | `UI`, `Player/Scripts` |
| Visuals and animation (7) | Two hedgehogs to choose from in a swipe menu, with hats, bags and scarves. Animator for Pip, frame animation in four directions for the NPCs, particles, 2D lights that go from dusk to night, post-processing. | `Art`, `Player/Scripts` |
| Audio (5) | Music for the menu and both levels, sound effects, volume sliders and mute buttons in the settings. | `Audio` |
| Code architecture (7) | Small components, ScriptableObject data and event channels, interfaces, feature branches and pull requests. | whole project |
| Build and performance (5) | Windows standalone build. | submitted separately |

## Team
| Part | Ikranur Kara | Sema Nur Yagci |
|---|---|---|
| Game design | Story, rules, both levels | Rules and balance of the animals |
| Player | Movement, hop, throwing, noise, hiding, camera | Clothes, hats and the second character Pippelle |
| NPC and enemy AI | First badger guard, giraffe trap | State machines, A* pathfinding, sight and hearing, fox, owl, penguins, friends, letter theft, scent, memory of the badger |
| Levels and objects | Lantern Woods, Midnight Snow, water, ice, pits, spider webs, chests, train ticket | Test scene for the animals, tools to place them |
| UI and game flow | Menus, HUD, maps, story cards, saving, win and lose, F1 debug overlay | Your Pip card |
| Art and audio | Level art, light, particles, music and sounds | Characters: look and animation of Pip and the animals |
| Test and build | Playtests, frame rate, Windows build | Scripted tests for the animals |

## Credits
| Asset | Author and source | License |
|---|---|---|
| Music "Childhood Friends" (menu, L1) | Juhani Junkala / SubspaceAudio, [JRPG Pack 4 Calm](https://opengameart.org/content/jrpg-pack-4-calm) | CC0 |
| Music "A Christmas Tale" (L2) | lena_orsa, [freesound 414673](https://freesound.org/s/414673) | [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/) |
| "Footsteps In Slush" (L1 steps, cut) | theplax, [freesound 614939](https://freesound.org/s/614939) | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| "Footsteps in Snow" (L2 steps) | SoundBiterSFX / VoiceBosch, [freesound 730914](https://freesound.org/s/730914) | CC0 |
| "Snow cracking steps" (penguin steps, cut) | Ar_heo, [freesound 785480](https://freesound.org/s/785480) | CC0 |
| "Four Voices Whispering 6" (whisper) | geoneo0, [freesound 193812](https://freesound.org/s/193812) | CC0 |
| Jump sounds | 0f9ran, EZduzziteh (OpenGameArt) | CC0 |
| Tiny Town tiles | Kenney | CC0 |
| Font Bree Serif | TypeTogether | SIL Open Font License |
| Font Liberation Sans (comes with TextMesh Pro) | Red Hat | SIL Open Font License |
| Other sprites and sound effects | made for this game | - |
