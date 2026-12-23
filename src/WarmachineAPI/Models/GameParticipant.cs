namespace WarmachineAPI.Models;

public class GameParticipant : IEntity
{
    public Guid Id { get; set; }
    public Guid GameSessionId { get; set; }
    public Guid ArmyId { get; set; }
    public int TurnOrder { get; set; }
    public int PlayerNumber { get; set; }
    public int VictoryPoints { get; set; }
    public bool IsAiControlled { get; set; }
}
