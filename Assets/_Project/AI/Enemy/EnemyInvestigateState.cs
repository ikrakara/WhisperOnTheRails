using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Walks to the place of the last heard noise, or to the place where she lost the player, looks around for a moment, then patrols again.
    // Seeing the player starts a chase; a newer noise moves the target; the horn makes Hazel flee.
    // An acorn is a lure: until she is done with it she notices the player only when very close.
    public sealed class EnemyInvestigateState : IState
    {
        private const float BushEdge = 1.3f;

        private readonly EnemyNPC npc;
        private float lookUntil;
        private bool looking;

        public EnemyInvestigateState(EnemyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            Retarget();
        }

        private void Retarget()
        {
            looking = false;
            Vector2 point = npc.NoisePosition;
            npc.ConsumeNoiseRequest();
            npc.Run(npc.LastNoiseWasLoud || npc.IsSearching);
            // Wider search than a chase: an acorn may land in water or deep in a bush.
            int rings = Mathf.Max(6, npc.Data.chaseSearchRings);
            if (npc.FindWalkableNear(point, rings, out Vector3 target) && npc.SetMoveTarget(target))
                npc.SetMoving(true);
            else
                StartLooking();
        }

        private void StartLooking()
        {
            looking = true;
            lookUntil = Time.time + (npc.IsLured ? npc.Data.acornLookTime
                : npc.IsSearching ? npc.Data.searchLookTime : npc.Data.investigateLookTime);
            npc.ClearMovement();
            npc.SetMoving(false);
        }

        public void Tick()
        {
            if (npc.HornRequested)
            {
                npc.ChangeToFlee(true);
                return;
            }

            if (npc.CanSeeTrainNow && npc.FindChaseTarget(out _))
            {
                npc.LastSeenTime = Time.time;
                npc.ChangeToChase();
                return;
            }

            if (npc.HasNoiseToInvestigate)
            {
                Retarget();
                return;
            }

            if (!looking && (npc.ArrivedAtTarget || AtTheBush || (npc.Mover != null && npc.Mover.ConsumeStuck())))
                StartLooking();

            if (looking && Time.time >= lookUntil)
                npc.ChangeToPatrol();
        }

        // She stops at the edge of the bush. Walking into him would push him, and the rustle would keep her there.
        private bool AtTheBush => npc.PlayerIsHidden && !npc.IsLured &&
            Vector2.Distance(npc.transform.position, npc.NoisePosition) <= BushEdge;

        public void Exit()
        {
            npc.EndLure();
            npc.EndSearch();
            npc.Run(false);
        }
    }
}
