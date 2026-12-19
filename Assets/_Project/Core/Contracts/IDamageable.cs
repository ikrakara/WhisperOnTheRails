namespace WhisperOnTheRails.Core
{
    // Anything that can lose durability (the train). Hazards and NPCs call it; they never know the concrete type.
    public interface IDamageable
    {
        void TakeDamage(int amount);
    }
}
