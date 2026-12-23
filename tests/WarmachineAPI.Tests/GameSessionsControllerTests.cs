using System.Net;
using System.Net.Http.Json;
using WarmachineAPI.Models;

namespace WarmachineAPI.Tests;

public class GameSessionsControllerTests : IClassFixture<WarmachineApiFactory>
{
    private readonly HttpClient _client;

    public GameSessionsControllerTests(WarmachineApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<Map> CreateMapAsync(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/maps", new Map { Name = name }, TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<Map>(TestJson.Options))!;
    }

    private async Task<Scenario> CreateScenarioAsync(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/scenarios", new Scenario { Name = name }, TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<Scenario>(TestJson.Options))!;
    }

    private async Task<Army> CreateArmyAsync(string name)
    {
        var factionResponse = await _client.PostAsJsonAsync("/api/factions", new Faction { Name = name }, TestJson.Options);
        var faction = (await factionResponse.Content.ReadFromJsonAsync<Faction>(TestJson.Options))!;

        var armyResponse = await _client.PostAsJsonAsync("/api/armies", new Army { Name = name, FactionId = faction.Id }, TestJson.Options);
        return (await armyResponse.Content.ReadFromJsonAsync<Army>(TestJson.Options))!;
    }

    [Fact]
    public async Task Create_WithInvalidMap_ReturnsBadRequest()
    {
        var session = new GameSession { MapId = Guid.NewGuid(), Status = SessionStatus.Setup };

        var response = await _client.PostAsJsonAsync("/api/sessions", session, TestJson.Options);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithValidMap_ReturnsCreated()
    {
        var map = await CreateMapAsync("Session Board");
        var session = new GameSession { MapId = map.Id, Status = SessionStatus.Setup, CurrentRound = 1 };

        var response = await _client.PostAsJsonAsync("/api/sessions", session, TestJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<GameSession>(TestJson.Options);
        Assert.Equal(SessionStatus.Setup, created!.Status);
    }

    [Fact]
    public async Task Update_ChangesStatusAndActiveParticipant()
    {
        var map = await CreateMapAsync("Session Update Board");
        var createResponse = await _client.PostAsJsonAsync("/api/sessions", new GameSession { MapId = map.Id }, TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<GameSession>(TestJson.Options);

        var participantId = Guid.NewGuid();
        created!.Status = SessionStatus.InProgress;
        created.ActiveParticipantId = participantId;

        var updateResponse = await _client.PutAsJsonAsync($"/api/sessions/{created.Id}", created, TestJson.Options);
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/sessions/{created.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<GameSession>(TestJson.Options);
        Assert.Equal(SessionStatus.InProgress, fetched!.Status);
        Assert.Equal(participantId, fetched.ActiveParticipantId);
    }

    [Fact]
    public async Task Create_WithInvalidScenario_ReturnsBadRequest()
    {
        var map = await CreateMapAsync("Session Bad Scenario Board");
        var session = new GameSession { MapId = map.Id, ScenarioId = Guid.NewGuid() };

        var response = await _client.PostAsJsonAsync("/api/sessions", session, TestJson.Options);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithValidScenario_ReturnsCreated()
    {
        var map = await CreateMapAsync("Session Valid Scenario Board");
        var scenario = await CreateScenarioAsync("Session Scenario");
        var session = new GameSession { MapId = map.Id, ScenarioId = scenario.Id };

        var response = await _client.PostAsJsonAsync("/api/sessions", session, TestJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<GameSession>(TestJson.Options);
        Assert.Equal(scenario.Id, created!.ScenarioId);
    }

    [Fact]
    public async Task Create_WithoutScenario_ReturnsCreated()
    {
        var map = await CreateMapAsync("Session No Scenario Board");
        var session = new GameSession { MapId = map.Id };

        var response = await _client.PostAsJsonAsync("/api/sessions", session, TestJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<GameSession>(TestJson.Options);
        Assert.Null(created!.ScenarioId);
    }

    [Fact]
    public async Task Update_PreservesCreatedAt_ButAdvancesUpdatedAt()
    {
        var map = await CreateMapAsync("Session Audit Board");
        var createResponse = await _client.PostAsJsonAsync("/api/sessions", new GameSession { MapId = map.Id }, TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<GameSession>(TestJson.Options);

        await Task.Delay(50);

        created!.Status = SessionStatus.InProgress;
        var updateResponse = await _client.PutAsJsonAsync($"/api/sessions/{created.Id}", created, TestJson.Options);
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/sessions/{created.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<GameSession>(TestJson.Options);

        Assert.Equal(created.CreatedAt, fetched!.CreatedAt);
        Assert.True(fetched.UpdatedAt > fetched.CreatedAt);
    }

    [Fact]
    public async Task Delete_RemovesSession_AndCascadesParticipantsModelsAndLogEntries()
    {
        var map = await CreateMapAsync("Session Delete Board");
        var createResponse = await _client.PostAsJsonAsync("/api/sessions", new GameSession { MapId = map.Id }, TestJson.Options);
        var created = (await createResponse.Content.ReadFromJsonAsync<GameSession>(TestJson.Options))!;

        var army = await CreateArmyAsync("Session Delete Army");
        var participantResponse = await _client.PostAsJsonAsync(
            $"/api/sessions/{created.Id}/participants", new GameParticipant { GameSessionId = created.Id, ArmyId = army.Id }, TestJson.Options);
        var participant = (await participantResponse.Content.ReadFromJsonAsync<GameParticipant>(TestJson.Options))!;

        var logResponse = await _client.PostAsJsonAsync(
            $"/api/sessions/{created.Id}/log",
            new CombatLogEntry { GameSessionId = created.Id, Round = 1, EventType = CombatLogEventType.Movement, Description = "test" },
            TestJson.Options);
        var logEntry = (await logResponse.Content.ReadFromJsonAsync<CombatLogEntry>(TestJson.Options))!;

        var deleteResponse = await _client.DeleteAsync($"/api/sessions/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/sessions/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/participants/{participant.Id}")).StatusCode);

        var remainingLogResponse = await _client.GetAsync($"/api/sessions/{created.Id}/log");
        Assert.Equal(HttpStatusCode.NotFound, remainingLogResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownSession_ReturnsNotFound()
    {
        var response = await _client.DeleteAsync($"/api/sessions/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Start_TransitionsSetupToInProgress()
    {
        var map = await CreateMapAsync("Session Start Board");
        var createResponse = await _client.PostAsJsonAsync("/api/sessions", new GameSession { MapId = map.Id }, TestJson.Options);
        var created = (await createResponse.Content.ReadFromJsonAsync<GameSession>(TestJson.Options))!;
        Assert.Equal(SessionStatus.Setup, created.Status);

        var startResponse = await _client.PostAsync($"/api/sessions/{created.Id}/start", null);
        Assert.Equal(HttpStatusCode.NoContent, startResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/sessions/{created.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<GameSession>(TestJson.Options);
        Assert.Equal(SessionStatus.InProgress, fetched!.Status);
    }

    [Fact]
    public async Task Start_WhenAlreadyInProgress_ReturnsBadRequest()
    {
        var map = await CreateMapAsync("Session Start Twice Board");
        var createResponse = await _client.PostAsJsonAsync("/api/sessions", new GameSession { MapId = map.Id }, TestJson.Options);
        var created = (await createResponse.Content.ReadFromJsonAsync<GameSession>(TestJson.Options))!;

        await _client.PostAsync($"/api/sessions/{created.Id}/start", null);
        var secondStartResponse = await _client.PostAsync($"/api/sessions/{created.Id}/start", null);

        Assert.Equal(HttpStatusCode.BadRequest, secondStartResponse.StatusCode);
    }

    [Fact]
    public async Task Start_UnknownSession_ReturnsNotFound()
    {
        var response = await _client.PostAsync($"/api/sessions/{Guid.NewGuid()}/start", null);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
