using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.AI
{
    // Sandbox_Sema only: press T in Play mode to run scripted checks on Mino, Hazel and the owl.
    // It drives the test player itself (TrainDummy is paused), raises noise events by hand
    // and logs PASS/FAIL for each check (contract-v4 noise rules).
    public sealed class SandboxTestRunner : MonoBehaviour
    {
        [SerializeField] private ShyNPC mino;
        [SerializeField] private EnemyNPC hazel;
        [SerializeField] private OwlNPC owl;
        [SerializeField] private TrainDummy trainDummy;
        [SerializeField] private TrainRuntimeState train;
        [SerializeField] private VoidEventChannel onHorn;
        [SerializeField] private NoiseEventChannel onNoise;
        [SerializeField] private float trainSpeed = 4f;
        [SerializeField, Tooltip("Far outside the map: no NPC can see or hear the player here")]
        private Vector3 parkPosition = new Vector3(0f, -200f, 0f);

        private Rigidbody2D trainBody;
        private int passed;
        private int failed;
        private bool running;

        private void Reset()
        {
            mino = FindFirstObjectByType<ShyNPC>();
            hazel = FindFirstObjectByType<EnemyNPC>();
            owl = FindFirstObjectByType<OwlNPC>();
            trainDummy = FindFirstObjectByType<TrainDummy>();
            if (trainDummy != null)
                train = trainDummy.GetComponent<TrainRuntimeState>();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (!running && kb != null && kb.tKey.wasPressedThisFrame)
                StartCoroutine(RunAll());
        }

        private IEnumerator RunAll()
        {
            if (mino == null || hazel == null || trainDummy == null || train == null || onNoise == null)
            {
                Debug.LogError("[TEST] Missing references on SandboxTestRunner. Run Tools > WhisperOnTheRails > NPC > Setup Noise Sandbox.", this);
                yield break;
            }

            running = true;
            passed = failed = 0;
            trainBody = train.GetComponent<Rigidbody2D>();
            trainDummy.enabled = false;
            Debug.Log("[TEST] ===== Sandbox AI checks started =====");
            PlaceTrain(parkPosition, 0f);
            yield return new WaitForSeconds(0.5f);

            // --- Mino ---
            Noise(mino.transform.position + Vector3.up * 20f, 6f, NoiseKind.Run);
            yield return StaysNot(mino, "ShyHideState", 0.5f, "Mino ignores a run noise that is too far away");

            Noise(mino.transform.position + Vector3.right, 6f, NoiseKind.Run);
            yield return WaitForState(mino, "ShyHideState", 1f, "Mino hides from a nearby run noise");

            // Stop at Mino's station and whisper: once it is quiet again Mino comes to the ApproachPoint.
            train.SetCurrentStation(mino.Station);
            yield return WhisperUntil(mino, "ShyApproachState", 14f, "Mino approaches when the player whispers at its station");
            train.SetCurrentStation(null);

            // --- Hazel ---
            yield return WaitForPatrol(15f);
            Noise(hazel.transform.position + Vector3.right * 1.5f, 2.5f, NoiseKind.Whisper);
            yield return StaysNot(hazel, "EnemyInvestigateState", 1f, "Hazel ignores a whisper");

            Noise(hazel.transform.position + Vector3.right * 2f, 3f, NoiseKind.Footstep);
            yield return WaitForState(hazel, "EnemyInvestigateState", 1f, "Hazel goes to check a footstep noise");

            yield return WaitForPatrol(15f);
            yield return CheckAcornBeatsFootstep();

            yield return WaitForPatrol(15f);
            yield return CheckAcornBeatsSight();

            yield return WaitForPatrol(15f);
            yield return CheckAcornBreaksChase();

            yield return WaitForPatrol(15f);
            yield return CheckBlockedWaypoint();

            yield return WaitForPatrol(15f);
            PlaceTrain(ClearSpotNear(hazel.Grid, hazel.transform.position, 3f), 0f);
            yield return WaitForState(hazel, "EnemyChaseState", 3f, "Hazel chases a visible player");
            yield return WaitForState(hazel, "EnemyAttackState", 6f, "Hazel starts the attack windup next to the player");
            yield return CheckAttackFrames();
            yield return WaitForState(hazel, "EnemyFleeState", 2f, "Hazel flees after the attack");
            Report(hazel.CarryingLetter && hazel.HomeBurrow != null && hazel.HomeBurrow.StoredLetters == 1,
                "Hazel steals a letter with a landed bite", "letters " + (hazel.HomeBurrow != null ? hazel.HomeBurrow.StoredLetters : -1), "1");

            PlaceTrain(parkPosition, 0f);
            yield return WaitForPatrol(15f);
            yield return CheckCalmAfterTheft();

            PlaceTrain(parkPosition, 0f);
            yield return WaitForPatrol(15f);
            train.SetHornActive(true);
            if (onHorn != null)
                onHorn.Raise();
            yield return WaitForState(hazel, "EnemyFleeState", 1f, "Hazel flees on the horn");

            // The player touches the burrow and gets the stolen letter back.
            if (hazel.HomeBurrow != null)
            {
                PlaceTrain(hazel.HomeBurrow.transform.position, 0f);
                yield return new WaitForSeconds(0.3f);
                Report(hazel.HomeBurrow.StoredLetters == 0, "Player takes the letter back at the burrow",
                    "letters " + hazel.HomeBurrow.StoredLetters, "0");
            }

            // --- Owl ---
            if (owl != null)
            {
                PlaceTrain(parkPosition, 0f);
                yield return WaitForState(owl, "OwlSleepState", 8f, "Owl is asleep before its checks");
                Noise(owl.transform.position + Vector3.right * 2f, 2.5f, NoiseKind.Whisper);
                yield return StaysNot(owl, "OwlAwakeState", 0.5f, "Owl sleeps through a whisper");
                Noise(owl.transform.position + Vector3.right * 2f, 4f, NoiseKind.Footstep);
                yield return WaitForState(owl, "OwlAwakeState", 1f, "Owl wakes up on a footstep");

                PlaceTrain(ClearSpotNear(hazel.Grid, owl.transform.position, 2f), 0f);
                yield return WaitForState(owl, "OwlAlarmState", 1f, "Owl raises the alarm when it sees the player");

                PlaceTrain(parkPosition, 0f);
                float calm = owl.Data.owlAlarmTime + owl.Data.owlAwakeTime + 2f;
                yield return WaitForState(owl, "OwlSleepState", calm, "Owl falls asleep again when the player is gone");
            }
            else
            {
                Debug.LogWarning("[TEST] No owl in the scene; owl checks skipped.");
            }

            train.SetSpeed(0f);
            trainDummy.enabled = true;
            running = false;
            Debug.Log("[TEST] ===== Done: " + passed + " passed, " + failed + " failed =====");
        }

        // A footstep right after an acorn must not pull Hazel away from the acorn.
        private IEnumerator CheckAcornBeatsFootstep()
        {
            Vector3 acorn = ClearSpotNear(hazel.Grid, hazel.transform.position, 4f);
            Vector3 away = hazel.transform.position - (acorn - hazel.transform.position).normalized * 2f;
            Noise(acorn, 8f, NoiseKind.AcornLand);
            yield return new WaitForSeconds(0.3f);
            Noise(away, 6f, NoiseKind.Footstep);

            float best = float.MaxValue;
            float end = Time.time + 5f;
            while (Time.time < end && best > 0.6f)
            {
                best = Mathf.Min(best, Vector2.Distance(hazel.transform.position, acorn));
                yield return null;
            }
            Report(best <= 0.6f, "Hazel goes to the acorn even if she hears a footstep after it",
                "closest distance " + best.ToString("F1"), "0.6 or less");
        }

        // The player throws an acorn and stands in plain sight, 4 units away: Hazel must still check the acorn first.
        private IEnumerator CheckAcornBeatsSight()
        {
            Vector3 start = hazel.transform.position;
            Vector3 acorn = ClearSpotNear(hazel.Grid, start, 3f);
            Vector3 player = start - (acorn - start).normalized * 4f;
            Noise(acorn, 8f, NoiseKind.AcornLand);
            PlaceTrain(player, 0f);
            yield return ReachesAcorn(acorn, "Hazel goes to the acorn although the player is in sight");
            PlaceTrain(parkPosition, 0f);
        }

        // An acorn thrown during a chase pulls Hazel away from the player.
        private IEnumerator CheckAcornBreaksChase()
        {
            Vector3 start = hazel.transform.position;
            Vector3 player = ClearSpotNear(hazel.Grid, start, 5f);
            PlaceTrain(player, 0f);
            float end = Time.time + 2f;
            while (Time.time < end && hazel.StateName != "EnemyChaseState")
                yield return null;
            Vector3 acorn = start - (player - start).normalized * 2f;
            Noise(acorn, 8f, NoiseKind.AcornLand);
            yield return WaitForState(hazel, "EnemyInvestigateState", 0.5f, "An acorn breaks off Hazel's chase");
            PlaceTrain(parkPosition, 0f);
        }

        private IEnumerator ReachesAcorn(Vector3 acorn, string check)
        {
            float best = float.MaxValue;
            float end = Time.time + 6f;
            while (Time.time < end && best > 1f && hazel.StateName != "EnemyAttackState")
            {
                best = Mathf.Min(best, Vector2.Distance(hazel.transform.position, acorn));
                yield return null;
            }
            Report(best <= 1f, check, "closest distance " + best.ToString("F1") + ", " + hazel.StateName, "1 or less");
        }

        // Puts the current waypoint outside the map: Hazel must skip it and keep patrolling.
        private IEnumerator CheckBlockedWaypoint()
        {
            Transform waypoint = hazel.CurrentWaypoint;
            Vector3 original = waypoint.position;
            waypoint.position = parkPosition;
            hazel.ChangeToPatrol();

            Vector3 start = hazel.transform.position;
            float moved = 0f;
            float end = Time.time + 6f;
            while (Time.time < end && moved < 1f)
            {
                moved = Vector2.Distance(hazel.transform.position, start);
                yield return null;
            }
            waypoint.position = original;
            Report(moved >= 1f, "Hazel skips a waypoint she cannot reach", "moved " + moved.ToString("F1"), "1 or more");
        }

        // After a theft Hazel leaves the player alone for a moment, then she hunts again.
        private IEnumerator CheckCalmAfterTheft()
        {
            bool calm = hazel.IsCalm;
            bool chased = false;
            while (hazel.IsCalm)
            {
                PlaceTrain(ClearSpotNear(hazel.Grid, hazel.transform.position, 3f), 0f);
                chased |= hazel.StateName == "EnemyChaseState";
                yield return null;
            }
            Report(calm && !chased, "Hazel leaves the player alone right after a theft", "calm " + calm + ", chased " + chased, "calm, no chase");
            yield return WaitForState(hazel, "EnemyChaseState", 2f, "Hazel hunts again after the calm time");
        }

        // The attack shows the crouch once, then the lunge once (no flicker).
        private IEnumerator CheckAttackFrames()
        {
            SpriteFrameAnimator frames = hazel.GetComponentInChildren<SpriteFrameAnimator>();
            if (frames == null)
                yield break;

            string shown = "";
            string last = "";
            float end = Time.time + 2f;
            yield return null;
            while (Time.time < end && hazel.StateName == "EnemyAttackState")
            {
                if (frames.CurrentFrameName != last)
                {
                    last = frames.CurrentFrameName;
                    shown += (shown.Length > 0 ? " > " : "") + last;
                }
                yield return null;
            }
            const string expected = "hazel_attack_1 > hazel_attack_2";
            Report(shown == expected, "Hazel crouches, then lunges (no flicker)", shown, expected);
        }

        private void Noise(Vector3 position, float radius, NoiseKind kind)
        {
            onNoise.Raise(new NoiseEvent(position, radius, kind, gameObject));
        }

        // Whispers next to the NPC every 0.5 s until it reaches the state or the time runs out.
        private IEnumerator WhisperUntil(INpcDebugSource npc, string state, float timeout, string check)
        {
            float end = Time.time + timeout;
            while (Time.time < end && npc.StateName != state)
            {
                Noise(npc.DetectCenter + Vector3.right, 2.5f, NoiseKind.Whisper);
                yield return new WaitForSeconds(0.5f);
            }
            Report(npc.StateName == state, check, npc.StateName, state);
        }

        // Teleports the test player and sets its speed (speed is only for the old train rules).
        private void PlaceTrain(Vector3 position, float speed)
        {
            trainBody.position = position;
            train.transform.position = position;
            Physics2D.SyncTransforms();
            train.SetSpeed(speed);
        }

        // A walkable cell some cells away with no obstacle in between, so the NPC can really see the player.
        private static Vector3 ClearSpotNear(GridBuilder grid, Vector3 from, float distance)
        {
            Vector3[] directions = { Vector3.left, Vector3.right, Vector3.up, Vector3.down };
            int obstacleMask = LayerMask.GetMask("Obstacle");
            foreach (Vector3 direction in directions)
            {
                Vector3 spot = from + direction * distance;
                Vector3Int cell = grid.WorldToCell(spot);
                if (grid.IsWalkable(cell) && !Physics2D.Linecast(from, spot, obstacleMask))
                    return grid.CellToWorld(cell);
            }
            return from + Vector3.left * distance;
        }

        private IEnumerator WaitForPatrol(float timeout)
        {
            float end = Time.time + timeout;
            while (Time.time < end && hazel.StateName != "EnemyPatrolState")
                yield return null;
        }

        private IEnumerator WaitForState(INpcDebugSource npc, string state, float timeout, string check)
        {
            float end = Time.time + timeout;
            while (Time.time < end && npc.StateName != state)
                yield return null;
            Report(npc.StateName == state, check, npc.StateName, state);
        }

        // Passes if the NPC never enters the state during the whole time.
        private IEnumerator StaysNot(INpcDebugSource npc, string state, float time, string check)
        {
            float end = Time.time + time;
            bool entered = false;
            while (Time.time < end)
            {
                entered |= npc.StateName == state;
                yield return null;
            }
            Report(!entered, check, npc.StateName, "not " + state);
        }

        private void Report(bool ok, string check, string actual, string expected)
        {
            if (ok)
            {
                passed++;
                Debug.Log("[TEST] PASS: " + check);
            }
            else
            {
                failed++;
                Debug.LogWarning("[TEST] FAIL: " + check + " (state is " + actual + ", expected " + expected + ")");
            }
        }
    }
}
