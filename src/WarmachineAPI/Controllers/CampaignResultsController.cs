using Microsoft.AspNetCore.Mvc;
using WarmachineAPI.Models;
using WarmachineAPI.Services;

namespace WarmachineAPI.Controllers;

/// <summary>
/// Append-only mission history for a <see cref="CampaignProgress"/>. Routed under both
/// <c>/api/campaign-progress/{progressId}/results</c> (nested, for creating/listing within a progress
/// record) and <c>/api/campaign-results/{id}</c> (flat, for direct access to a single result).
/// </summary>
[ApiController]
public class CampaignResultsController : ControllerBase
{
    private readonly IRepository<CampaignResult> _results;
    private readonly IRepository<CampaignProgress> _progress;
    private readonly IRepository<CampaignScenario> _campaignScenarios;
    private readonly IRepository<GameSession> _sessions;

    public CampaignResultsController(
        IRepository<CampaignResult> results,
        IRepository<CampaignProgress> progress,
        IRepository<CampaignScenario> campaignScenarios,
        IRepository<GameSession> sessions)
    {
        _results = results;
        _progress = progress;
        _campaignScenarios = campaignScenarios;
        _sessions = sessions;
    }

    /// <summary>Lists a progress record's mission history, ordered by when each was played.</summary>
    [HttpGet("api/campaign-progress/{progressId:guid}/results")]
    public ActionResult<IEnumerable<CampaignResult>> GetForProgress(Guid progressId)
    {
        if (_progress.GetById(progressId) is null)
        {
            return this.ProblemNotFound($"Campaign progress '{progressId}' does not exist.");
        }

        return Ok(_results.GetAll()
            .Where(r => r.CampaignProgressId == progressId)
            .OrderBy(r => r.PlayedAt));
    }

    /// <summary>Records a completed mission's outcome.</summary>
    [HttpPost("api/campaign-progress/{progressId:guid}/results")]
    public ActionResult<CampaignResult> Create(Guid progressId, CampaignResult result)
    {
        var campaignProgress = _progress.GetById(progressId);
        if (campaignProgress is null)
        {
            return this.ProblemBadRequest($"Campaign progress '{progressId}' does not exist.");
        }

        var campaignScenario = _campaignScenarios.GetById(result.CampaignScenarioId);
        if (campaignScenario is null)
        {
            return this.ProblemBadRequest($"Campaign scenario '{result.CampaignScenarioId}' does not exist.");
        }

        if (campaignScenario.CampaignId != campaignProgress.CampaignId)
        {
            return this.ProblemBadRequest(
                $"Campaign scenario '{result.CampaignScenarioId}' does not belong to this progress's campaign.");
        }

        if (result.GameSessionId.HasValue && _sessions.GetById(result.GameSessionId.Value) is null)
        {
            return this.ProblemBadRequest($"Game session '{result.GameSessionId}' does not exist.");
        }

        result.CampaignProgressId = progressId;
        result.PlayedAt = DateTime.UtcNow;
        var created = _results.Create(result);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Gets a single mission result by id.</summary>
    [HttpGet("api/campaign-results/{id:guid}")]
    public ActionResult<CampaignResult> GetById(Guid id)
    {
        var result = _results.GetById(id);
        return result is null ? NotFound() : Ok(result);
    }
}
