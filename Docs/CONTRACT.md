# Whisper on the Rails - Shared Contract (contract-v4)

Owner: Ikranur Kara. Reviewer: Sema Nur Yagci.
This file is the only thing each person needs to know about the other's side.
It matches the Final Implementation Plan, Revision 10, with the new direction of contract-v4: the player is Pip, a hedgehog postman on foot.
After tag `contract-v1`, any change goes through a PR, bumps the tag (`contract-v2`, ...) and adds a line to the Change log.

---

## 1. Ownership

| Area | Owner |
|---|---|
| Repo root files: `.gitignore`, `.gitattributes`, `README.md`, `Docs/` | Ikranur |
| `ProjectSettings/` (incl. the build scene list), `Packages/`, `Assets/Settings/` (incl. `WhisperOnTheRails.inputactions`) | Ikranur |
| `Assets/_Project/Core`, `Train`, `Rail`, `Delivery`, `UI`, `Audio`, `Interactables`, `VFX`, `Debug`, `Data` (the folder itself), `Data/Train`, `Data/Levels`, `Scenes/` | Ikranur |
| `Assets/_Project/Player`, `Proto` (Pip, prototype sprites and tools), `Art/Characters/Pip` (Pip frames and Animator, agreed with Sema) | Ikranur |
| `Assets/_Project/AI`, `Level`, `Art`, `Data/NPC` (incl. `Level/Sandbox_Sema.unity`, `L1_World`/`L2_World`, NPC prefabs, the train Animator Controller and clips in `Art/Train`) | Sema |

Rules: never save someone else's scene, prefab or folder. Prefabs never reference each other. Prefab instances in scenes have no overrides.
Sema creates her own folders (`AI`, `Level`, `Art`, `Data/NPC`, each with a `.gitkeep`) in her first PR; Ikranur never creates them.
Empty folders carry a `.gitkeep` so their `.meta` files never become orphans.

## 2. Naming, language, namespaces

- Everything visible to the instructor is in English: code, comments, `Debug.Log` text, commit messages, branch names, PR texts, README, this file, asset and file names.
- No Turkish characters or spaces in file, folder, scene, prefab, script or asset names. Git author names are ASCII too (`git config user.name "Ikranur Kara"`, `"Sema Nur Yagci"`).
- Exception: Unity-generated `Assets/TextMesh Pro/` stays as generated (outside `_Project`).
- Root namespace `WhisperOnTheRails`, one sub-namespace per top-level folder of `_Project`: `WhisperOnTheRails.Core`, `.Train`, `.Rail`, `.AI`, ...
- The `Debug` folder uses `WhisperOnTheRails.DebugTools`. Never declare a namespace ending in `.Debug`, because it hides `UnityEngine.Debug` and breaks `Debug.Log`.
- With both `using System;` and `using UnityEngine;`, `Object` is ambiguous: always write `UnityEngine.Object`.
- One class per file. A ScriptableObject's or MonoBehaviour's file name must match its class name exactly.
- Branches: `feature/ik-*` and `feature/sema-*`. Commit format: `type(module): description`, e.g. `feat(ai): Hazel Chase state`.
- Sandbox-only helper scripts end in `Dummy` or `Probe` (section 10 relies on this).

## 3. Layers, sorting, physics, project settings (indices are frozen)

| Index | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---|---|---|---|---|---|---|
| Layer | Train | NPC | Obstacle | Rail | Hazard | Interactable | Sensor |

Sorting layers (bottom to top): `Default` < `Ground` < `Rails` < `Characters` < `Overlay`

Physics2D Layer Collision Matrix: only Train-Hazard, Train-Interactable and Train-Sensor are on. Every other pair is off, built-in layers included. Overlap and raycast queries use layer masks and are not affected by the matrix.

Project settings that code relies on:

- Fixed Timestep 0.02; Physics 2D Simulation Mode = Fixed Update
- Active Input Handling = Input System Package (New); Input System Update Mode = Process Events In Dynamic Update
- `WhisperOnTheRails.inputactions` is the Project-wide Actions asset; maps `Train`, `Debug`, `UI`; control schemes `KeyboardMouse` and `Gamepad`
- Scripting Backend = Mono, Api Compatibility Level = .NET Standard 2.1
- Asset Serialization = Force Text, Version Control = Visible Meta Files
- Enter Play Mode = Reload Domain and Scene (registries start clean on every Play)

Input actions (owned by Ikranur; Sema's dummies read `Keyboard.current` and never touch this file):

| Map | Action | Keyboard | Gamepad |
|---|---|---|---|
| Train | Throttle (Axis) | W / S | Left stick Y, RT / LT |
| Train | Steer (Axis) | A / D | Left stick X, D-pad X |
| Train | Jump | Space | A (South) |
| Train | EmergencyBrake | Left Shift | RB |
| Train | Horn | H | B (East) |
| Train | Interact | E | X (West) |
| Train | Pause | Esc, P | Start |
| Debug | ToggleOverlay | F1 | - |
| UI | Navigate, Submit, Cancel, Point, Click, ... | WASD, arrows, Enter, Esc, mouse | Left stick, D-pad, A, B |

## 4. Interfaces (`Assets/_Project/Core/Contracts/`, namespace `WhisperOnTheRails.Core`)

```csharp
public interface IDamageable       { void TakeDamage(int amount); }
public interface IInteractable     { void Interact(TrainRuntimeState train); }
public interface IRailBlocker      { bool IsBlocking { get; } float StopDistance { get; } }   // Ikranur-only
public interface IStationRecipient { bool IsAtStation { get; } }
public interface INpcDebugSource
{
    string StateName { get; }
    Vector3 DetectCenter { get; }            // world space
    float DetectRadius { get; }
    Vector3 RayEnd { get; }                  // world space
    bool RayClear { get; }
    IReadOnlyList<Vector3> Path { get; }     // world-space cell centres; empty = no path
    Vector3 TargetCell { get; }              // world-space centre of the target cell
    bool RepathThisFrame { get; }
}
```

`GameState` (`Core/Runtime/GameState.cs`): `MainMenu = 0, Playing = 1, Paused = 2, LevelComplete = 3, Victory = 4, GameOver = 5`

## 5. TrainRuntimeState (`Core/Runtime/`) - the only way to read or fake the train

Inspector fields: `anchor` (TrainAnchor asset) and `data` (TrainData asset). Both must be assigned, also on the TrainDummy object.

Read:

| Member | Type | Meaning |
|---|---|---|
| `Position` | `Vector2` | Rigidbody2D position; transform position if the object has no Rigidbody2D (TrainDummy) |
| `CurrentSpeed` | `float` | units/s, >= 0 |
| `NoiseRadius` | `float` | `CurrentSpeed * TrainData.noiseMultiplier`; while the horn window is active, at least `TrainData.hornNoiseRadius` |
| `IsAirborne` | `bool` | jump in progress |
| `IsInvulnerable` | `bool` | post-damage window |
| `IsStopped` | `bool` | `CurrentSpeed < TrainData.stopSpeedThreshold` |
| `CurrentStation` | `StationId` | station zone the train is inside; `null` if none |
| `Damageable` | `IDamageable` | `GetComponent<IDamageable>()` in Awake; null if missing or destroyed |

Write (public, used by Train scripts and by `TrainDummy`):
`SetSpeed(float)` (clamped to >= 0), `SetAirborne(bool)`, `SetInvulnerable(bool)`, `SetCurrentStation(StationId)`, `SetHornActive(bool)`

`SetHornActive(true)` starts a horn window of `TrainData.hornActiveTime` seconds (scaled time, freezes on pause); `SetHornActive(false)` ends it at once. Callers do not time the window themselves.

Registration: `TrainRuntimeState.OnEnable` calls `TrainAnchor.Register(this)` and `OnDisable` calls `TrainAnchor.Unregister(this)`.
**No other class calls Register or Unregister.** `TrainDummy` only adds a `TrainRuntimeState` component to its own GameObject and calls the `Set...` methods.

TrainData values used here (`Data/Train/TrainData.asset`, class `WhisperOnTheRails.Train.TrainData`): `noiseMultiplier = 0.8`, `hornNoiseRadius = 6`, `hornActiveTime = 0.5`, `stopSpeedThreshold = 0.5`. The multiplier exists only in TrainData.

## 6. Registries (`Core/Runtime/`, assets in `Core/SharedAssets/Registries/` and `Data/Levels/Stations/`)

All runtime references inside these ScriptableObjects are `[NonSerialized]` and cleared in the asset's `OnEnable`.

**TrainAnchor** - `TrainRuntimeState Train { get; }` (null if none or destroyed)
- `Register(t)`: always writes `t`. If a different train that is alive and in the same scene is still registered, log a warning (two trains). Otherwise, if an old train is still registered, info log only.
- `Unregister(t)`: clears only if `Train == t`.
- Readers null-check `Train` every frame (it can be null during scene transitions).

**StationId** (`Station_1` ... `Station_4`) - `IStationRecipient Recipient { get; }` (null if none or destroyed)
- `RegisterRecipient(r)` / `UnregisterRecipient(r)`: same rule as TrainAnchor.
- The recipient registers in OnEnable and unregisters in OnDisable.
- `StationZone` logs an error in Start if its StationId has no recipient (all OnEnable calls of a loaded scene run before any Start).
- `bool IsDelivered { get; }` (runtime, `[NonSerialized]`): `StationZone` calls `ResetDelivery()` in its OnEnable and `MarkDelivered()` when the delivery completes. The recipient reads `IsDelivered` every frame (see section 12).

**NpcDebugRegistry** - `IReadOnlyList<INpcDebugSource> Sources { get; }`
- `Add(source)` in the NPC's OnEnable, `Remove(source)` in OnDisable. Duplicates and null are ignored. The overlay only reads this list.

Null-check rule for interface references: use `(x as UnityEngine.Object) != null`. Plain `x == null` on an interface does not detect a destroyed MonoBehaviour.

## 7. Event channels (`Core/Events/`, assets in `Core/SharedAssets/Channels/`)

Classes: `EventChannel<T>` (abstract base), `VoidEventChannel`, `IntEventChannel`, `StationEventChannel`, `GameStateEventChannel`.
API: `Raise(T value)` and `event Action<T> Raised`; Void: `Raise()` and `event Action Raised`.
Listeners subscribe in OnEnable and unsubscribe in OnDisable. Channels hold no state.
Payloads are frozen: changing a channel's class breaks its asset.

| Asset | Class | Payload | Meaning |
|---|---|---|---|
| `OnHorn` | VoidEventChannel | void | horn pressed |
| `OnJump` | VoidEventChannel | void | jump started |
| `OnEmergencyBrake` | VoidEventChannel | void | emergency brake started |
| `OnPickup` | VoidEventChannel | void | acorn collected |
| `OnDamaged` | IntEventChannel | int | damage amount applied |
| `OnDurabilityChanged` | IntEventChannel | int | current durability |
| `OnTimerTick` | IntEventChannel | int | seconds left (raised only when the second changes) |
| `OnDeliveryCompleted` | IntEventChannel | int | deliveries completed in this level |
| `OnTrainStoppedAtStation` | StationEventChannel | StationId | train stopped inside a station zone |
| `OnStateChanged` | GameStateEventChannel | GameState | new game state |
| `OnNpcAttackStarted` | VoidEventChannel | void | an NPC attack windup started (Hazel; raised in EnemyAttackState.Enter) |
| `OnNoise` | NoiseEventChannel | NoiseEvent | a noise in the world (see below) |
| `OnPlayerBoardedTrain` | VoidEventChannel | void | Pip boarded the mail train after the last delivery; ends a forest level when `LevelData.returnToTrain` is on |

`NoiseEvent { Vector2 Position; float Radius; NoiseKind Kind; GameObject Source; }`, helper `IsHeardAt(position)`.
`NoiseKind`: Footstep, Run, Dash, Whisper, AcornLand, Bush, OwlAlarm.
Raised by Ikranur's Player scripts (steps, dash, landing, whisper, acorns, bushes, wading); the owl raises OwlAlarm.
Enemies react to every kind except Whisper; Mino hides on loud kinds and is drawn to Whisper (Sema decides the details).
`OnNoise.asset` lives in `Core/SharedAssets/Channels/` like the other channels.

## 8. Animator parameters (frozen)

`Speed` (Float), `Jump` (Trigger), `Hit` (Trigger), `Attack` (Trigger), `IsHidden` (Bool).
The Animator sits on the sprite child; clips key only sprite and colour (no position, scale or enabled).

## 9. Shared assets (create once; never delete or recreate; rename or move only inside Unity)

| Asset | Path | GUID |
|---|---|---|
| TrainAnchor | `Assets/_Project/Core/SharedAssets/Registries/TrainAnchor.asset` | `0d2bd15e0b2ebcf4ab00b7c0a4fefdfa` |
| NpcDebugRegistry | `Assets/_Project/Core/SharedAssets/Registries/NpcDebugRegistry.asset` | `a8532115946f6594cbd12f099f09be72` |
| OnHorn | `Assets/_Project/Core/SharedAssets/Channels/OnHorn.asset` | `d6ef36c376d0bfb4191afb762bbc6f8b` |
| OnJump | `Assets/_Project/Core/SharedAssets/Channels/OnJump.asset` | `33c76f3fe313f974e946e26153a1ee8b` |
| OnEmergencyBrake | `Assets/_Project/Core/SharedAssets/Channels/OnEmergencyBrake.asset` | `faa8d0b7c08ccfb4da5a5a4af3803630` |
| OnPickup | `Assets/_Project/Core/SharedAssets/Channels/OnPickup.asset` | `22a1d8ad684ccbd48a88f9aa2bd84899` |
| OnDamaged | `Assets/_Project/Core/SharedAssets/Channels/OnDamaged.asset` | `efcf96cf387abed47931c395cfc2cff0` |
| OnDurabilityChanged | `Assets/_Project/Core/SharedAssets/Channels/OnDurabilityChanged.asset` | `5d7afe61b2ecdb047aeffe9963e1b73e` |
| OnTimerTick | `Assets/_Project/Core/SharedAssets/Channels/OnTimerTick.asset` | `bfece95fe6dc7ed4794bd433228a440f` |
| OnDeliveryCompleted | `Assets/_Project/Core/SharedAssets/Channels/OnDeliveryCompleted.asset` | `7b92aa7ae98040547a7a863daf0e7fd8` |
| OnTrainStoppedAtStation | `Assets/_Project/Core/SharedAssets/Channels/OnTrainStoppedAtStation.asset` | `249ad53c1b031164bb3fd64ba2126584` |
| OnStateChanged | `Assets/_Project/Core/SharedAssets/Channels/OnStateChanged.asset` | `2329b50b80eebb0488dfd3178b21aa42` |
| OnNpcAttackStarted | `Assets/_Project/Core/SharedAssets/Channels/OnNpcAttackStarted.asset` | `c668a6a61f276b243924aaebe97f14e6` |
| Station_1 | `Assets/_Project/Data/Levels/Stations/Station_1.asset` | `98ad085969778694ba8deaccc0484880` |
| Station_2 | `Assets/_Project/Data/Levels/Stations/Station_2.asset` | `cb8eb5c853d16ff4ba367771196bee96` |
| Station_3 | `Assets/_Project/Data/Levels/Stations/Station_3.asset` | `2b8e2ca5d117cfc4d92fc171a70d559f` |
| Station_4 | `Assets/_Project/Data/Levels/Stations/Station_4.asset` | `e568b37a3c025ed48ba5210c8b2e0903` |
| TrainData | `Assets/_Project/Data/Train/TrainData.asset` | `4d8ace38dbff8c64ebe38a2a9915779d` |

Fill the GUID column after `git add` (prints ready table rows, 18 lines):

```bash
git ls-files "*.asset.meta" | grep -E "SharedAssets|Stations|Data/Train" | while read -r f; do
  g=$(grep "^guid:" "$f" | cut -d' ' -f2 | tr -d '\r')
  a="${f%.meta}"; n=$(basename "$a" .asset)
  echo "| $n | \`$a\` | \`$g\` |"
done
```

## 10. Sandbox rules

- Dummies and probes (`TriggerProbe`, `NpcDebugDummy`, `RecipientDummy`, `DamageProbe`, `TrainDummy`) live only in `Sandbox_Ikranur` / `Sandbox_Sema`, never in L1, L2, MainMenu or any prefab used by them.
- Temporary exception (contract-v2): `L1.unity` and `L2.unity` contain `RecipientDummy` objects under `TEMP_RecipientDummies_RemoveWhenWorldIsIn` until the `L1_World` / `L2_World` instances with the real recipients are added. Ikranur removes them in that PR. Until then the dummy check may list these two scenes besides the sandboxes.
- Sema's temporary rails live in `Assets/_Project/Level/SandboxOnly/`. They are deleted in the same PR that adds the `L1_Rails` instance to `Sandbox_Sema`. After that PR, `git ls-files Assets/_Project/Level/SandboxOnly` prints nothing, and there is exactly one Rail-layer tilemap in the sandbox.
- Sandboxes are never added to the build scene list (Ikranur owns the list: MainMenu, L1, L2).

## 11. Pre-merge checks (Git Bash, run on the PR branch)

All commands must print nothing unless stated. Paste their output (or "all empty") into the PR description together with `git diff --stat main...HEAD`.
The Turkish-character pattern is written with byte escapes, so this file itself contains no Turkish characters and never matches.

```bash
# Turkish letters c-cedilla, g-breve, dotless i, o-umlaut, s-cedilla, u-umlaut (lower and upper case), as UTF-8 bytes
TR=$'\xc3\xa7|\xc4\x9f|\xc4\xb1|\xc3\xb6|\xc5\x9f|\xc3\xbc|\xc3\x87|\xc4\x9e|\xc4\xb0|\xc3\x96|\xc5\x9e|\xc3\x9c'

# Sema's PR: files outside her area (folder .meta files count as inside)
git diff --name-only main...HEAD | grep -vE "^Assets/_Project/(AI|Level|Art|Data/NPC)(/|\.meta$)"

# Ikranur's PR: files inside Sema's area
git diff --name-only main...HEAD | grep -E "^Assets/_Project/(AI|Level|Art|Data/NPC)(/|\.meta$)" | grep -vE "^Assets/_Project/Art/Characters/Pip(/|\.meta$)"

# Turkish characters in tracked code, assets, README and docs (no PCRE needed)
git grep -nIE "$TR" HEAD -- Assets/_Project README.md Docs

# Turkish characters in this branch's commit messages (subject and body)
git log main..HEAD --format=%B | grep -nE "$TR"

# Only TrainRuntimeState calls TrainAnchor.Register / Unregister
git grep -nE "\.(Register|Unregister)\(" HEAD -- "*.cs" | grep -v "Core/Runtime/TrainRuntimeState.cs"

# No namespace ending in .Debug
git grep -nE "namespace [A-Za-z0-9_.]*\.Debug( |\{|$)" HEAD -- "*.cs"

# Dummies and probes used outside sandboxes
git ls-files "*Dummy.cs" "*Probe.cs" | while read -r f; do
  g=$(grep "^guid:" "$f.meta" | cut -d' ' -f2 | tr -d '\r')
  git grep -l "$g" HEAD -- "*.unity" "*.prefab"
done | grep -vE "Sandbox_(Ikranur|Sema)\.unity$"
```

Before submission, run the same checks on `main` (use `git log --format=%B` for the whole history).

Manual checks before every PR (no reliable CLI for these):
- In Unity, each prefab instance in each changed scene shows "No Overrides" in the Overrides dropdown.
- Press Play, close Unity, `git status` is clean.
- Console has 0 errors after opening the branch.

## 5b. The player in the forest levels (contract-v4)

Pip carries `TrainRuntimeState`, so the AI keeps reading the player only through it (PipAiBridge fills it):
- `NoiseRadius`: Pip's current noise radius (written through the speed value; Pip's TrainData has noiseMultiplier 1).
- `IsStopped`: Pip stands still (used for deliveries: Pip waits in the station zone, Mino approaches, E delivers).
- `IsAirborne`: Pip is hopping (no bite while airborne).
- `IsHidden`: Pip is in a bush. While hidden Pip is also moved off the `Train` layer, so sight rays miss him.

## 12. Cross-boundary behaviour (what each side may assume about the other)

1. **Station state is read, not heard.** NPCs read `anchor.Train.IsStopped && anchor.Train.CurrentStation == myStation` every frame. `OnTrainStoppedAtStation` is player feedback only (bell); NPC logic never depends on it.
2. **Delivery.** `StationZone` opens delivery only when `CurrentStation` is its StationId, `IsStopped` is true and `Recipient.IsAtStation` is true, and the player presses Interact. It then calls `MarkDelivered()` and raises `OnDeliveryCompleted`. The recipient sees `IsDelivered == true`, walks back to its wait point and ignores the train for the rest of the level.
3. **Horn.** `OnHorn` is raised once per press, together with `SetHornActive(true)`. NPC horn reactions (Mino hides, Hazel flees) come from `OnHorn`, not from `NoiseRadius`. `NoiseRadius` is at least `hornNoiseRadius` for `TrainData.hornActiveTime` (0.5 s) after a press, for the overlay and for hearing checks.
4. **Damage.** Hazel checks `IsAirborne` and `IsInvulnerable` at the end of the windup before calling `Damageable.TakeDamage`. `TrainDurability` also ignores damage while airborne or invulnerable (double safety). Hazel's damage value lives in NPCData; hazard values live on the hazard components.
5. **Time.** All gameplay (train, NPCs, timer) uses scaled time and freezes on pause automatically. Only UI uses unscaled time. NPC code never uses `Time.unscaledDeltaTime`.
6. **Scenes.** No `DontDestroyOnLoad`. Each scene load rebuilds everything; registries are cleaned by OnDisable. NPCs build their grid in Start and may see `anchor.Train == null` for a frame.
7. **Overlay.** The overlay reads `NpcDebugRegistry.Sources` every frame and only through `INpcDebugSource`. `RepathThisFrame` is true only on the frame a path is recalculated; the overlay keeps the REPATH label visible for 0.5 s by itself. `Path` stays current while the NPC moves.
8. **Grid cells.** Both sides convert with the World prefab's Ground tilemap (`WorldToCell` / `GetCellCenterWorld`); Grids sit at (0,0,0) with cell size 1, so a world position maps to the same cell on both sides.

## Change log

| Tag | Date | Change | Approved by |
|---|---|---|---|
| contract-v1 | 2026-12-19 | Initial contract | |
| contract-v2 | 2026-12-20 | Section 10: temporary RecipientDummy exception in L1/L2 until L1_World/L2_World are in | Sema Nur Yagci |
| contract-v3 | 2026-12-20 | Section 7 and 9: OnNpcAttackStarted channel for Hazel's squeak at the start of the attack windup | Sema Nur Yagci |
| contract-v4 | 2026-12-22 | New direction (Pip on foot): Player/Proto/Art/Characters/Pip ownership, OnNoise channel and NoiseEvent, section 5b (Pip through TrainRuntimeState, IsHidden), OnPlayerBoardedTrain and LevelData.returnToTrain | |
