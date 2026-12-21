using System;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // The invitations Pip carries. Hazel can steal one (OnLetterStolen); touching her burrow
    // gives it back (OnLetterReturned). A steal is ignored when Pip has no letters left.
    public sealed class LetterBag : MonoBehaviour
    {
        [SerializeField] private IntEventChannel onDeliveryCompleted;
        [SerializeField] private VoidEventChannel onLetterStolen;
        [SerializeField] private VoidEventChannel onLetterReturned;
        [SerializeField] private int startLetters = 3;

        private int delivered;

        public int Stolen { get; private set; }
        public int Carried => Mathf.Max(0, startLetters - delivered - Stolen);
        public event Action Changed;

        private void OnEnable()
        {
            if (onDeliveryCompleted != null)
                onDeliveryCompleted.Raised += OnDelivered;
            if (onLetterStolen != null)
                onLetterStolen.Raised += OnStolen;
            if (onLetterReturned != null)
                onLetterReturned.Raised += OnReturned;
        }

        private void OnDisable()
        {
            if (onDeliveryCompleted != null)
                onDeliveryCompleted.Raised -= OnDelivered;
            if (onLetterStolen != null)
                onLetterStolen.Raised -= OnStolen;
            if (onLetterReturned != null)
                onLetterReturned.Raised -= OnReturned;
        }

        private void OnDelivered(int count)
        {
            delivered = count;
            Changed?.Invoke();
        }

        private void OnStolen()
        {
            if (Carried <= 0)
                return;
            Stolen++;
            Changed?.Invoke();
        }

        private void OnReturned()
        {
            if (Stolen <= 0)
                return;
            Stolen--;
            Changed?.Invoke();
        }
    }
}
