using Microsoft.AspNetCore.Mvc;
using WarmachineAPI.Models;
using WarmachineAPI.Services;

namespace WarmachineAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CampaignsController : ControllerBase
{
    private readonly IRepository<Campaign> _campaigns;
    private readonly IRepository<CampaignScenario> _campaignScenarios;
    private readonly IRepository<CampaignProgress> _campaignProgress;

    public CampaignsController(
        IRepository<Campaign> campaigns,
        IRepository<CampaignScenario> campaignScenarios,
        IRepository<CampaignProgress> campaignProgress)
    {
        _campaigns = campaigns;
        _campaignScenarios = campaignScenarios;
        _campaignProgress = campaignProgress;
    }

    [HttpGet]
    public ActionResult<PagedResult<Campaign>> GetAll([FromQuery] int? page, [FromQuery] int? pageSize)
    {
        return Ok(PagedResult<Campaign>.Create(_campaigns.GetAll(), page, pageSize));
    }

    [HttpGet("{id:guid}")]
    public ActionResult<Campaign> GetById(Guid id)
    {
        var campaign = _campaigns.GetById(id);
        return campaign is null ? NotFound() : Ok(campaign);
    }

    [HttpPost]
    public ActionResult<Campaign> Create(Campaign campaign)
    {
        var created = _campaigns.Create(campaign);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public IActionResult Update(Guid id, Campaign campaign)
    {
        return _campaigns.Update(id, campaign) ? NoContent() : NotFound();
    }

    /// <summary>
    /// Deletes a campaign. Fails with 409 Conflict if any campaign scenarios or campaign progress
    /// records still reference it.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        if (_campaignScenarios.GetAll().Any(s => s.CampaignId == id))
        {
            return this.ProblemConflict($"Campaign '{id}' still has scenarios referencing it.");
        }

        if (_campaignProgress.GetAll().Any(p => p.CampaignId == id))
        {
            return this.ProblemConflict($"Campaign '{id}' still has progress records referencing it.");
        }

        return _campaigns.Delete(id) ? NoContent() : NotFound();
    }
}
