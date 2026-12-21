using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.AI
{
    // Sandbox_Sema only: press T in Play mode to run scripted checks on Mino and Hazel.
    // It drives the train itself (TrainDummy is paused) and logs PASS/FAIL for each check.
    public sealed class SandboxTestRunner : MonoBehaviour
    {
        [SerializeField] private ShyNPC mino;
        [SerializeField] private EnemyNPC hazel;
        [SerializeField] private TrainDummy trainDummy;
        [SerializeField] private TrainRuntimeState train;
        [SerializeField] private VoidEventChannel onHorn;
        [SerializeField] private float trainSpeed = 4f;
        [SerializeField, Tooltip("Far outside the map: no NPC can see or hear the train here")]
        private Vector3 parkPosition = new Vector3(0f, -200f, 0f);

        private Rigidbody2D trainBody;
        private int passed;
        private int failed;
        private bool running;

        // Fills the references once when the component is added in the editor.
        private void Reset()
        {
            mino = FindFirstObjectByType<ShyNPC>();
            hazel = FindFirstObjectByType<EnemyNPC>();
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
            if (mino == null || hazel == null || trainDummy == null || train == null)
            {
                Debug.LogError("[TEST] Missing references on SandboxTestRunner.", this);
                yield break;
            }

            running = true;
            passed = failed = 0;
            trainBody = train.GetComponent<Rigidbody2D>();
            trainDummy.enabled = false;
            Debug.Log("[TEST] ===== Sandbox AI checks started =====");

            // 1. Mino hides from a fast train it can see.
            PlaceTrain(ClearSpotNear(mino, 3f), trainSpeed);
            yield return WaitForState(mino, "ShyHideState", 3f, "Mino hides from a fast visible train");

            // 2. Mino comes to the ApproachPoint when the train stops at its station.
            PlaceTrain(parkPosition, 0f);
            yield return new WaitForSeconds(5f);
            train.SetCurrentStation(mino.Station);
            yield return WaitForState(mino, "ShyApproachState", 6f, "Mino approaches when the train stops at its station");
            train.SetCurrentStation(null);

            // Hazel may have reacted to the train during the Mino checks; start her checks from Patrol.
            PlaceTrain(parkPosition, 0f);
            yield return WaitForPatrol(15f);

            // 3. Hazel chases the train when it sees it.
            PlaceTrain(ClearSpotNear(hazel, 3f), 0f);
            yield return WaitForState(hazel, "EnemyChaseState", 3f, "Hazel chases a visible train");

            // 4. Hazel winds up an attack next to the train, then flees to its burrow.
            yield return WaitForState(hazel, "EnemyAttackState", 6f, "Hazel starts the attack windup next to the train");
            yield return WaitForState(hazel, "EnemyFleeState", 2f, "Hazel flees after the attack");

            // 5. The horn sends Hazel to a FleePoint. First wait until the burrow flee is over,
            // so the check proves the horn caused the new flee.
            PlaceTrain(parkPosition, 0f);
            yield return WaitForPatrol(15f);
            train.SetHornActive(true);
            if (onHorn != null)
                onHorn.Raise();
            yield return WaitForState(hazel, "EnemyFleeState", 1f, "Hazel flees on the horn");

            train.SetSpeed(0f);
            trainDummy.enabled = true;
            running = false;
            Debug.Log("[TEST] ===== Done: " + passed + " passed, " + failed + " failed =====");
        }

        // Teleports the train and sets its speed (speed > 0 makes it audible and "fast").
        private void PlaceTrain(Vector3 position, float speed)
        {
            trainBody.position = position;
            train.transform.position = position;
            Physics2D.SyncTransforms();
            train.SetSpeed(speed);
        }

        // Finds a walkable cell 3 cells away with no obstacle in between, so the NPC can really see the train.
        // (Hazel may stand next to a mushroom at her burrow; a fixed "left" offset could hide the train.)
        private static Vector3 ClearSpotNear(NPCBase npc, float distance)
        {
            Vector3[] directions = { Vector3.left, Vector3.right, Vector3.up, Vector3.down };
            int obstacleMask = LayerMask.GetMask("Obstacle");
            foreach (Vector3 direction in directions)
            {
                Vector3 spot = npc.transform.position + direction * distance;
                Vector3Int cell = npc.Grid.WorldToCell(spot);
                if (npc.Grid.IsWalkable(cell) && !Physics2D.Linecast(npc.transform.position, spot, obstacleMask))
                    return npc.Grid.CellToWorld(cell);
            }
            return npc.transform.position + Vector3.left * distance;
        }

        // Waits until Hazel is back on patrol, so each Hazel check starts from the same state.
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

            if (npc.StateName == state)
            {
                passed++;
                Debug.Log("[TEST] PASS: " + check);
            }
            else
            {
                failed++;
                Debug.LogWarning("[TEST] FAIL: " + check + " (state is " + npc.StateName + ", expected " + state + ")");
            }
        }
    }
}
