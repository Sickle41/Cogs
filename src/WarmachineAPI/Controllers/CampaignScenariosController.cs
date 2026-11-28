using Microsoft.AspNetCore.Mvc;
using WarmachineAPI.Models;
using WarmachineAPI.Services;

namespace WarmachineAPI.Controllers;

/// <summary>
/// One ordered mission within a <see cref="Campaign"/>'s sequence. Routed under both
/// <c>/api/campaigns/{campaignId}/scenarios</c> (nested, for creating/listing within a campaign) and
/// <c>/api/campaign-scenarios/{id}</c> (flat, for direct access to a single mission).
/// </summary>
[ApiController]
public class CampaignScenariosController : ControllerBase
{
    private readonly IRepository<CampaignScenario> _campaignScenarios;
    private readonly IRepository<Campaign> _campaigns;
    private readonly IRepository<Scenario> _scenarios;
    private readonly IRepository<Map> _maps;
    private readonly IRepository<CampaignResult> _campaignResults;

    public CampaignScenariosController(
        IRepository<CampaignScenario> campaignScenarios,
        IRepository<Campaign> campaigns,
        IRepository<Scenario> scenarios,
        IRepository<Map> maps,
        IRepository<CampaignResult> campaignResults)
    {
        _campaignScenarios = campaignScenarios;
        _campaigns = campaigns;
        _scenarios = scenarios;
        _maps = maps;
        _campaignResults = campaignResults;
    }

    /// <summary>Lists a campaign's missions, ordered by sequence.</summary>
    [HttpGet("api/campaigns/{campaignId:guid}/scenarios")]
    public ActionResult<IEnumerable<CampaignScenario>> GetForCampaign(Guid campaignId)
    {
        if (_campaigns.GetById(campaignId) is null)
        {
            return this.ProblemNotFound($"Campaign '{campaignId}' does not exist.");
        }

        return Ok(_campaignScenarios.GetAll()
            .Where(s => s.CampaignId == campaignId)
            .OrderBy(s => s.SequenceOrder));
    }

    /// <summary>Adds a mission to a campaign's sequence.</summary>
    [HttpPost("api/campaigns/{campaignId:guid}/scenarios")]
    public ActionResult<CampaignScenario> Create(Guid campaignId, CampaignScenario campaignScenario)
    {
        if (_campaigns.GetById(campaignId) is null)
        {
            return this.ProblemBadRequest($"Campaign '{campaignId}' does not exist.");
        }

        if (_scenarios.GetById(campaignScenario.ScenarioId) is null)
        {
            return this.ProblemBadRequest($"Scenario '{campaignScenario.ScenarioId}' does not exist.");
        }

        if (_maps.GetById(campaignScenario.MapId) is null)
        {
            return this.ProblemBadRequest($"Map '{campaignScenario.MapId}' does not exist.");
        }

        campaignScenario.CampaignId = campaignId;
        var created = _campaignScenarios.Create(campaignScenario);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Gets a single mission by id.</summary>
    [HttpGet("api/campaign-scenarios/{id:guid}")]
    public ActionResult<CampaignScenario> GetById(Guid id)
    {
        var campaignScenario = _campaignScenarios.GetById(id);
        return campaignScenario is null ? NotFound() : Ok(campaignScenario);
    }

    /// <summary>Replaces a mission's details (scenario, map, sequence order, name).</summary>
    [HttpPut("api/campaign-scenarios/{id:guid}")]
    public IActionResult Update(Guid id, CampaignScenario campaignScenario)
    {
        if (_campaigns.GetById(campaignScenario.CampaignId) is null)
        {
            return this.ProblemBadRequest($"Campaign '{campaignScenario.CampaignId}' does not exist.");
        }

        if (_scenarios.GetById(campaignScenario.ScenarioId) is null)
        {
            return this.ProblemBadRequest($"Scenario '{campaignScenario.ScenarioId}' does not exist.");
        }

        if (_maps.GetById(campaignScenario.MapId) is null)
        {
            return this.ProblemBadRequest($"Map '{campaignScenario.MapId}' does not exist.");
        }

        return _campaignScenarios.Update(id, campaignScenario) ? NoContent() : NotFound();
    }

    /// <summary>
    /// Removes a mission from a campaign's sequence. Fails with 409 Conflict if any campaign result
    /// still references it.
    /// </summary>
    [HttpDelete("api/campaign-scenarios/{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        if (_campaignResults.GetAll().Any(r => r.CampaignScenarioId == id))
        {
            return this.ProblemConflict($"Campaign scenario '{id}' still has results referencing it.");
        }

        return _campaignScenarios.Delete(id) ? NoContent() : NotFound();
    }
}
