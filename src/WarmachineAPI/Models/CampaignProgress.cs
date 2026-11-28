namespace WarmachineAPI.Models;

/// <summary>
/// Tracks one army's advancement through a <see cref="Campaign"/>'s mission sequence - which mission
/// it's currently on, and its win/loss tally. The opponent each mission is played against isn't
/// tracked here; it's just picked per-session the same way any other <see cref="GameSession"/> adds
/// participants.
/// </summary>
public class CampaignProgress : IEntity, IAuditable
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public Guid ArmyId { get; set; }
    public int CurrentSequenceOrder { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
