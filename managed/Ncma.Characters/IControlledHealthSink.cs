namespace Ncma.Characters;

/// <summary>Bound once to the controlled character. Simulation consumes proposals,
/// then publishes the committed value to gameplay and the HUD.</summary>
public interface IControlledHealthSink
{
    float TakePendingDamage();
    void PublishHealth(float health);
}
