using System.Net;
using System.Net.Http.Json;
using WarmachineAPI.Controllers;
using WarmachineAPI.Models;

namespace WarmachineAPI.Tests;

public class GameParticipantsControllerTests : IClassFixture<WarmachineApiFactory>
{
    private readonly HttpClient _client;

    public GameParticipantsControllerTests(WarmachineApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<Map> CreateMapAsync(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/maps", new Map { Name = name }, TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<Map>(TestJson.Options))!;
    }

    private async Task<Faction> CreateFactionAsync(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/factions", new Faction { Name = name }, TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<Faction>(TestJson.Options))!;
    }

    private async Task<Army> CreateArmyAsync(Guid factionId, string name)
    {
        var response = await _client.PostAsJsonAsync("/api/armies", new Army { Name = name, FactionId = factionId, PointLimit = 50 }, TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<Army>(TestJson.Options))!;
    }

    private async Task<GameSession> CreateSessionAsync(Guid mapId)
    {
        var response = await _client.PostAsJsonAsync("/api/sessions", new GameSession { MapId = mapId }, TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<GameSession>(TestJson.Options))!;
    }

    [Fact]
    public async Task Create_WithInvalidArmy_ReturnsBadRequest()
    {
        var map = await CreateMapAsync("Participant Bad Army Board");
        var session = await CreateSessionAsync(map.Id);

        var participant = new GameParticipant { ArmyId = Guid.NewGuid(), TurnOrder = 1 };
        var response = await _client.PostAsJsonAsync($"/api/sessions/{session.Id}/participants", participant, TestJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithValidArmy_ReturnsCreated()
    {
        var map = await CreateMapAsync("Participant Board");
        var session = await CreateSessionAsync(map.Id);
        var faction = await CreateFactionAsync("Cygnar-Participant");
        var army = await CreateArmyAsync(faction.Id, "Stryker's Command");

        var participant = new GameParticipant { ArmyId = army.Id, TurnOrder = 1 };
        var response = await _client.PostAsJsonAsync($"/api/sessions/{session.Id}/participants", participant, TestJson.Options);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<GameParticipant>(TestJson.Options);
        Assert.Equal(session.Id, created!.GameSessionId);
        Assert.Equal(army.Id, created.ArmyId);
    }

    [Fact]
    public async Task Create_ThenGet_RoundTripsPlayerNumber()
    {
        var map = await CreateMapAsync("Participant Player Number Board");
        var session = await CreateSessionAsync(map.Id);
        var faction = await CreateFactionAsync("Cygnar-PlayerNumber");
        var army = await CreateArmyAsync(faction.Id, "Stryker's Command 2");

        var participant = new GameParticipant { ArmyId = army.Id, TurnOrder = 1, PlayerNumber = 2 };
        var createResponse = await _client.PostAsJsonAsync($"/api/sessions/{session.Id}/participants", participant, TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<GameParticipant>(TestJson.Options);
        Assert.Equal(2, created!.PlayerNumber);

        var getResponse = await _client.GetAsync($"/api/participants/{created.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<GameParticipant>(TestJson.Options);
        Assert.Equal(2, fetched!.PlayerNumber);
    }

    [Fact]
    public async Task Delete_ThenGetById_ReturnsNotFound()
    {
        var map = await CreateMapAsync("Participant Delete Board");
        var session = await CreateSessionAsync(map.Id);
        var faction = await CreateFactionAsync("Khador-Participant");
        var army = await CreateArmyAsync(faction.Id, "Winter's Wrath");

        var createResponse = await _client.PostAsJsonAsync($"/api/sessions/{session.Id}/participants", new GameParticipant { ArmyId = army.Id, TurnOrder = 1 }, TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<GameParticipant>(TestJson.Options);

        var deleteResponse = await _client.DeleteAsync($"/api/participants/{created!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/participants/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task AddScore_IncrementsVictoryPoints()
    {
        var map = await CreateMapAsync("Participant Score Board");
        var session = await CreateSessionAsync(map.Id);
        var faction = await CreateFactionAsync("Cygnar-Score");
        var army = await CreateArmyAsync(faction.Id, "Stryker's Scoring Command");

        var createResponse = await _client.PostAsJsonAsync($"/api/sessions/{session.Id}/participants", new GameParticipant { ArmyId = army.Id, TurnOrder = 1 }, TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<GameParticipant>(TestJson.Options);
        Assert.Equal(0, created!.VictoryPoints);

        await _client.PostAsJsonAsync($"/api/participants/{created.Id}/score", new ScoreUpdate { Points = 2 }, TestJson.Options);
        await _client.PostAsJsonAsync($"/api/participants/{created.Id}/score", new ScoreUpdate { Points = 3 }, TestJson.Options);

        var fetched = await (await _client.GetAsync($"/api/participants/{created.Id}")).Content.ReadFromJsonAsync<GameParticipant>(TestJson.Options);
        Assert.Equal(5, fetched!.VictoryPoints);
    }

    [Fact]
    public async Task AddScore_NonExistentParticipant_ReturnsNotFound()
    {
        var response = await _client.PostAsJsonAsync($"/api/participants/{Guid.NewGuid()}/score", new ScoreUpdate { Points = 1 }, TestJson.Options);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithIsAiControlled_PersistsFlag()
    {
        var map = await CreateMapAsync("Participant AI Board");
        var session = await CreateSessionAsync(map.Id);
        var faction = await CreateFactionAsync("Cygnar-AI");
        var army = await CreateArmyAsync(faction.Id, "Stryker's AI Command");

        var participant = new GameParticipant { ArmyId = army.Id, TurnOrder = 1, IsAiControlled = true };
        var response = await _client.PostAsJsonAsync($"/api/sessions/{session.Id}/participants", participant, TestJson.Options);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<GameParticipant>(TestJson.Options);
        Assert.True(created!.IsAiControlled);
    }

    [Fact]
    public async Task SetAiControlled_UpdatesFlag()
    {
        var map = await CreateMapAsync("Participant AI Toggle Board");
        var session = await CreateSessionAsync(map.Id);
        var faction = await CreateFactionAsync("Khador-AI");
        var army = await CreateArmyAsync(faction.Id, "Winter's AI Wrath");

        var createResponse = await _client.PostAsJsonAsync($"/api/sessions/{session.Id}/participants", new GameParticipant { ArmyId = army.Id, TurnOrder = 1 }, TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<GameParticipant>(TestJson.Options);
        Assert.False(created!.IsAiControlled);

        var patchResponse = await _client.PatchAsJsonAsync($"/api/participants/{created.Id}/ai-control", new AiControlUpdate { IsAiControlled = true }, TestJson.Options);
        Assert.Equal(HttpStatusCode.NoContent, patchResponse.StatusCode);

        var fetched = await (await _client.GetAsync($"/api/participants/{created.Id}")).Content.ReadFromJsonAsync<GameParticipant>(TestJson.Options);
        Assert.True(fetched!.IsAiControlled);
    }

    [Fact]
    public async Task SetAiControlled_NonExistentParticipant_ReturnsNotFound()
    {
        var response = await _client.PatchAsJsonAsync($"/api/participants/{Guid.NewGuid()}/ai-control", new AiControlUpdate { IsAiControlled = true }, TestJson.Options);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
