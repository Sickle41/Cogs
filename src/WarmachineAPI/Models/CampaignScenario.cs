using System.ComponentModel.DataAnnotations;

namespace WarmachineAPI.Models;

/// <summary>
/// One ordered mission in a <see cref="Campaign"/>'s sequence - a scenario/map pairing plus an
/// optional flavor-text override, since the same underlying <see cref="Scenario"/> rules can be
/// reused as a differently-named mission across campaigns.
/// </summary>
public class CampaignScenario : IEntity
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public Guid ScenarioId { get; set; }
    public Guid MapId { get; set; }

    [Range(0, int.MaxValue)]
    public int SequenceOrder { get; set; }

    public string MissionName { get; set; } = string.Empty;
}
