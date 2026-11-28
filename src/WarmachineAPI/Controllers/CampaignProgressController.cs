using Microsoft.AspNetCore.Mvc;
using WarmachineAPI.Models;
using WarmachineAPI.Services;

namespace WarmachineAPI.Controllers;

public class CampaignAdvanceUpdate
{
    public bool Won { get; set; }
}

/// <summary>
/// Tracks one army's advancement through a <see cref="Campaign"/>. Routed under both
/// <c>/api/campaigns/{campaignId}/progress</c> (nested, for creating/listing within a campaign) and
/// <c>/api/campaign-progress/{id}</c> (flat, for direct access to a single progress record).
/// </summary>
[ApiController]
public class CampaignProgressController : ControllerBase
{
    private readonly IRepository<CampaignProgress> _progress;
    private readonly IRepository<Campaign> _campaigns;
    private readonly IRepository<Army> _armies;

    public CampaignProgressController(
        IRepository<CampaignProgress> progress,
        IRepository<Campaign> campaigns,
        IRepository<Army> armies)
    {
        _progress = progress;
        _campaigns = campaigns;
        _armies = armies;
    }

    /// <summary>Lists the armies tracking progress through a campaign.</summary>
    [HttpGet("api/campaigns/{campaignId:guid}/progress")]
    public ActionResult<IEnumerable<CampaignProgress>> GetForCampaign(Guid campaignId)
    {
        if (_campaigns.GetById(campaignId) is null)
        {
            return this.ProblemNotFound($"Campaign '{campaignId}' does not exist.");
        }

        return Ok(_progress.GetAll().Where(p => p.CampaignId == campaignId));
    }

    /// <summary>Starts tracking an army's progress through a campaign, from its first mission.</summary>
    [HttpPost("api/campaigns/{campaignId:guid}/progress")]
    public ActionResult<CampaignProgress> Create(Guid campaignId, CampaignProgress campaignProgress)
    {
        if (_campaigns.GetById(campaignId) is null)
        {
            return this.ProblemBadRequest($"Campaign '{campaignId}' does not exist.");
        }

        if (_armies.GetById(campaignProgress.ArmyId) is null)
        {
            return this.ProblemBadRequest($"Army '{campaignProgress.ArmyId}' does not exist.");
        }

        campaignProgress.CampaignId = campaignId;
        campaignProgress.CurrentSequenceOrder = 0;
        campaignProgress.Wins = 0;
        campaignProgress.Losses = 0;
        var created = _progress.Create(campaignProgress);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Gets a single progress record by id.</summary>
    [HttpGet("api/campaign-progress/{id:guid}")]
    public ActionResult<CampaignProgress> GetById(Guid id)
    {
        var campaignProgress = _progress.GetById(id);
        return campaignProgress is null ? NotFound() : Ok(campaignProgress);
    }

    /// <summary>Stops tracking an army's progress through a campaign.</summary>
    [HttpDelete("api/campaign-progress/{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        return _progress.Delete(id) ? NoContent() : NotFound();
    }

    /// <summary>
    /// Records a mission's outcome against the win/loss tally and advances to the next mission.
    /// Advancement happens regardless of outcome - win/loss is history, not a branch point.
    /// </summary>
    [HttpPost("api/campaign-progress/{id:guid}/advance")]
    public IActionResult Advance(Guid id, CampaignAdvanceUpdate update)
    {
        var campaignProgress = _progress.GetById(id);
        if (campaignProgress is null)
        {
            return NotFound();
        }

        if (update.Won)
        {
            campaignProgress.Wins += 1;
        }
        else
        {
            campaignProgress.Losses += 1;
        }

        campaignProgress.CurrentSequenceOrder += 1;
        _progress.Update(id, campaignProgress);
        return NoContent();
    }
}
