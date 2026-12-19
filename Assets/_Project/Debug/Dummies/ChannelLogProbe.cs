using System;
using System.Collections.Generic;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.DebugTools
{
    // Logs every raise of the assigned event channels, so events can be checked without UI or audio. Sandbox only.
    public class ChannelLogProbe : MonoBehaviour
    {
        [SerializeField] private VoidEventChannel[] voidChannels;
        [SerializeField] private IntEventChannel[] intChannels;
        [SerializeField] private StationEventChannel[] stationChannels;

        private readonly List<Action> unsubscribeActions = new List<Action>();

        private void OnEnable()
        {
            if (voidChannels != null)
            {
                foreach (VoidEventChannel channel in voidChannels)
                {
                    if (channel == null) { continue; }
                    VoidEventChannel c = channel;
                    Action handler = () => Debug.Log($"[ChannelLogProbe] {c.name} raised", this);
                    c.Raised += handler;
                    unsubscribeActions.Add(() => c.Raised -= handler);
                }
            }

            if (intChannels != null)
            {
                foreach (IntEventChannel channel in intChannels)
                {
                    if (channel == null) { continue; }
                    IntEventChannel c = channel;
                    Action<int> handler = value => Debug.Log($"[ChannelLogProbe] {c.name} raised ({value})", this);
                    c.Raised += handler;
                    unsubscribeActions.Add(() => c.Raised -= handler);
                }
            }

            if (stationChannels != null)
            {
                foreach (StationEventChannel channel in stationChannels)
                {
                    if (channel == null) { continue; }
                    StationEventChannel c = channel;
                    Action<StationId> handler = s => Debug.Log($"[ChannelLogProbe] {c.name} raised ({(s != null ? s.name : "null")})", this);
                    c.Raised += handler;
                    unsubscribeActions.Add(() => c.Raised -= handler);
                }
            }
        }

        private void OnDisable()
        {
            foreach (Action unsubscribe in unsubscribeActions)
            {
                unsubscribe();
            }
            unsubscribeActions.Clear();
        }
    }
}
