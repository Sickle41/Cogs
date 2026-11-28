namespace WarmachineAPI.Models;

/// <summary>
/// An append-only history row recording the outcome of one completed mission - the campaign
/// equivalent of a <see cref="CombatLogEntry"/>, a log table rather than a JSON blob on its parent.
/// </summary>
public class CampaignResult : IEntity
{
    public Guid Id { get; set; }
    public Guid CampaignProgressId { get; set; }
    public Guid CampaignScenarioId { get; set; }
    public Guid? GameSessionId { get; set; }
    public bool Won { get; set; }
    public DateTime PlayedAt { get; set; } = DateTime.UtcNow;
}
