using System;
using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // Registry that points to the train of the current scene. Holds no values, only the reference.
    // Register always writes the new train; Unregister clears only if the caller is the registered train.
    [CreateAssetMenu(menuName = "WhisperOnTheRails/Registries/Train Anchor", fileName = "TrainAnchor")]
    public class TrainAnchor : ScriptableObject
    {
        [NonSerialized] private TrainRuntimeState train;

        // Null when no train is registered or the registered one was destroyed. Readers check it every frame.
        public TrainRuntimeState Train => train != null ? train : null;

        private void OnEnable()
        {
            // Start clean whenever the asset is loaded.
            train = null;
        }

        public void Register(TrainRuntimeState newTrain)
        {
            if (newTrain == null)
            {
                Debug.LogWarning("[TrainAnchor] Register called with null; ignored.", this);
                return;
            }

            TrainRuntimeState oldTrain = Train;
            if (oldTrain != null && oldTrain != newTrain)
            {
                bool twoTrainsInOneScene = oldTrain.isActiveAndEnabled
                    && oldTrain.gameObject.scene == newTrain.gameObject.scene;

                if (twoTrainsInOneScene)
                {
                    Debug.LogWarning($"[TrainAnchor] Two trains in scene '{newTrain.gameObject.scene.name}': '{oldTrain.name}' and '{newTrain.name}'. Using '{newTrain.name}'.", newTrain);
                }
                else
                {
                    Debug.Log($"[TrainAnchor] Old train '{oldTrain.name}' replaced by '{newTrain.name}' (scene transition).", newTrain);
                }
            }

            train = newTrain;
        }

        public void Unregister(TrainRuntimeState leavingTrain)
        {
            if (leavingTrain != null && train == leavingTrain)
            {
                train = null;
            }
        }
    }
}
