using Microsoft.AspNetCore.Mvc;
using WarmachineAPI.Models;
using WarmachineAPI.Services;

namespace WarmachineAPI.Controllers;

[ApiController]
[Route("api/sessions")]
public class GameSessionsController : ControllerBase
{
    private readonly IRepository<GameSession> _sessions;
    private readonly IRepository<Map> _maps;
    private readonly IRepository<Scenario> _scenarios;
    private readonly IRepository<ModelInstance> _models;
    private readonly IRepository<GameParticipant> _participants;
    private readonly IRepository<CombatLogEntry> _logEntries;

    public GameSessionsController(
        IRepository<GameSession> sessions,
        IRepository<Map> maps,
        IRepository<Scenario> scenarios,
        IRepository<ModelInstance> models,
        IRepository<GameParticipant> participants,
        IRepository<CombatLogEntry> logEntries)
    {
        _sessions = sessions;
        _maps = maps;
        _scenarios = scenarios;
        _models = models;
        _participants = participants;
        _logEntries = logEntries;
    }

    [HttpGet]
    public ActionResult<IEnumerable<GameSession>> GetAll()
    {
        return Ok(_sessions.GetAll());
    }

    [HttpGet("{id:guid}")]
    public ActionResult<GameSession> GetById(Guid id)
    {
        var session = _sessions.GetById(id);
        return session is null ? NotFound() : Ok(session);
    }

    [HttpPost]
    public ActionResult<GameSession> Create(GameSession session)
    {
        if (_maps.GetById(session.MapId) is null)
        {
            return this.ProblemBadRequest($"Map '{session.MapId}' does not exist.");
        }

        if (session.ScenarioId.HasValue && _scenarios.GetById(session.ScenarioId.Value) is null)
        {
            return this.ProblemBadRequest($"Scenario '{session.ScenarioId}' does not exist.");
        }

        var created = _sessions.Create(session);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public IActionResult Update(Guid id, GameSession session)
    {
        if (_maps.GetById(session.MapId) is null)
        {
            return this.ProblemBadRequest($"Map '{session.MapId}' does not exist.");
        }

        if (session.ScenarioId.HasValue && _scenarios.GetById(session.ScenarioId.Value) is null)
        {
            return this.ProblemBadRequest($"Scenario '{session.ScenarioId}' does not exist.");
        }

        return _sessions.Update(id, session) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        if (_sessions.GetById(id) is null)
        {
            return NotFound();
        }

        foreach (var logEntry in _logEntries.GetAll().Where(l => l.GameSessionId == id))
        {
            _logEntries.Delete(logEntry.Id);
        }

        foreach (var model in _models.GetAll().Where(m => m.GameSessionId == id))
        {
            _models.Delete(model.Id);
        }

        foreach (var participant in _participants.GetAll().Where(p => p.GameSessionId == id))
        {
            _participants.Delete(participant.Id);
        }

        _sessions.Delete(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/start")]
    public IActionResult Start(Guid id)
    {
        var session = _sessions.GetById(id);
        if (session is null)
        {
            return this.ProblemNotFound($"Session '{id}' does not exist.");
        }

        if (session.Status != SessionStatus.Setup)
        {
            return this.ProblemBadRequest("Session is not in Setup.");
        }

        session.Status = SessionStatus.InProgress;
        _sessions.Update(id, session);
        return NoContent();
    }

    [HttpPost("{id:guid}/reset-activations")]
    public IActionResult ResetActivations(Guid id)
    {
        if (_sessions.GetById(id) is null)
        {
            return this.ProblemNotFound($"Session '{id}' does not exist.");
        }

        foreach (var model in _models.GetAll().Where(m => m.GameSessionId == id))
        {
            model.HasActivated = false;
            _models.Update(model.Id, model);
        }

        return NoContent();
    }
}
