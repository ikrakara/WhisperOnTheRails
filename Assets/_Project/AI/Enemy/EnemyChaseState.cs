using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Runs after the player with a new path every few moments, until she can attack.
    // If he hides in a bush or stays out of sight for too long, she searches the place where she lost him.
    public sealed class EnemyChaseState : IState
    {
        private readonly EnemyNPC npc;
        private const float TooClose = 0.7f; // she waits for her next bite here and does not push him
        private bool hasTarget;

        public EnemyChaseState(EnemyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            npc.LastSeenTime = Time.time;
            npc.RememberPlayerPlace();
            npc.ForgetNoise();
            npc.NextChaseRefresh = 0f;
            hasTarget = false;
            npc.Run(true);
            npc.Mover.StopsShort = false; // nobody standing next to the player saves him
        }

        public void Tick()
        {
            if (npc.HornRequested)
            {
                npc.ChangeToFlee(true);
                return;
            }

            if (npc.AcornBreaksChase)
            {
                npc.ChangeToInvestigate();
                return;
            }

            if (npc.CanSeeTrainNow)
                npc.LastSeenTime = Time.time;

            if (npc.PlayerIsHidden || npc.HasLostSight)
            {
                npc.SearchLastKnownPlace();
                return;
            }
            npc.RememberPlayerPlace();

            // He stands next to a rock where she cannot step: then she jumps from the nearest place.
            bool cannotGoCloser = hasTarget && (npc.Mover == null || !npc.Mover.HasPath || npc.ArrivedAtTarget);
            if (npc.AttackReady && (npc.CanAttack || (cannotGoCloser && npc.CanJumpAtPlayer)))
            {
                npc.ChangeToAttack();
                return;
            }

            npc.WaitsForPlayer = !npc.AttackReady && npc.IsPlayerWithin(TooClose);
            if (npc.WaitsForPlayer)
            {
                npc.ClearMovement();
                hasTarget = false;
                npc.NextChaseRefresh = 0f;
                return;
            }

            if (Time.time >= npc.NextChaseRefresh)
            {
                npc.NextChaseRefresh = Time.time + npc.Data.repathInterval;
                if (npc.FindChaseTarget(out Vector3 target))
                {
                    Vector3Int newCell = npc.Grid.WorldToCell(target);
                    if (!hasTarget || newCell != npc.Grid.WorldToCell(npc.TargetCell))
                        hasTarget = npc.SetMoveTarget(target) || npc.SetMoveTargetNear(npc.CurrentTrain.Position);
                }
                else if (npc.CurrentTrain != null)
                {
                    npc.SetMoveTargetNear(npc.CurrentTrain.Position); // he is on the water: she waits at the bank
                }
            }

            if (npc.Mover != null && npc.Mover.ConsumeStuck())
            {
                if (npc.FindChaseTarget(out Vector3 target))
                    hasTarget = npc.SetMoveTarget(target);
                else
                    hasTarget = false;
            }
        }

        public void Exit()
        {
            npc.Run(false);
            npc.Mover.StopsShort = true;
            npc.WaitsForPlayer = false;
        }
    }
}
