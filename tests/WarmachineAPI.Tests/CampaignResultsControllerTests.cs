using System.Net;
using System.Net.Http.Json;
using WarmachineAPI.Models;

namespace WarmachineAPI.Tests;

public class CampaignResultsControllerTests : IClassFixture<WarmachineApiFactory>
{
    private readonly HttpClient _client;

    public CampaignResultsControllerTests(WarmachineApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<Campaign> CreateCampaignAsync(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/campaigns", new Campaign { Name = name }, TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<Campaign>(TestJson.Options))!;
    }

    private async Task<Scenario> CreateScenarioAsync(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/scenarios", new Scenario { Name = name }, TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<Scenario>(TestJson.Options))!;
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

    private async Task<Army> CreateArmyAsync(string name, Guid factionId)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/armies", new Army { Name = name, FactionId = factionId, PointLimit = 50 }, TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<Army>(TestJson.Options))!;
    }

    private async Task<CampaignScenario> CreateCampaignScenarioAsync(Guid campaignId, Guid scenarioId, Guid mapId, int sequence)
    {
        var response = await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaignId}/scenarios",
            new CampaignScenario { ScenarioId = scenarioId, MapId = mapId, SequenceOrder = sequence },
            TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<CampaignScenario>(TestJson.Options))!;
    }

    private async Task<CampaignProgress> CreateProgressAsync(Guid campaignId, Guid armyId)
    {
        var response = await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaignId}/progress", new CampaignProgress { ArmyId = armyId }, TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<CampaignProgress>(TestJson.Options))!;
    }

    [Fact]
    public async Task Create_WithScenarioFromDifferentCampaign_ReturnsBadRequest()
    {
        var campaignA = await CreateCampaignAsync("Results Campaign A");
        var campaignB = await CreateCampaignAsync("Results Campaign B");
        var scenario = await CreateScenarioAsync("Results Cross-Campaign Scenario");
        var map = await CreateMapAsync("Results Cross-Campaign Map");
        var faction = await CreateFactionAsync("Results Cross-Campaign Faction");
        var army = await CreateArmyAsync("Results Cross-Campaign Army", faction.Id);

        var missionInB = await CreateCampaignScenarioAsync(campaignB.Id, scenario.Id, map.Id, 0);
        var progressInA = await CreateProgressAsync(campaignA.Id, army.Id);

        var response = await _client.PostAsJsonAsync(
            $"/api/campaign-progress/{progressInA.Id}/results",
            new CampaignResult { CampaignScenarioId = missionInB.Id, Won = true },
            TestJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ThenGetForProgress_RoundTripsResult()
    {
        var campaign = await CreateCampaignAsync("Results Round Trip Campaign");
        var scenario = await CreateScenarioAsync("Results Round Trip Scenario");
        var map = await CreateMapAsync("Results Round Trip Map");
        var faction = await CreateFactionAsync("Results Round Trip Faction");
        var army = await CreateArmyAsync("Results Round Trip Army", faction.Id);

        var mission = await CreateCampaignScenarioAsync(campaign.Id, scenario.Id, map.Id, 0);
        var progress = await CreateProgressAsync(campaign.Id, army.Id);

        var createResponse = await _client.PostAsJsonAsync(
            $"/api/campaign-progress/{progress.Id}/results",
            new CampaignResult { CampaignScenarioId = mission.Id, Won = true },
            TestJson.Options);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<CampaignResult>(TestJson.Options);
        Assert.True(created!.Won);

        var listResponse = await _client.GetAsync($"/api/campaign-progress/{progress.Id}/results");
        var list = await listResponse.Content.ReadFromJsonAsync<List<CampaignResult>>(TestJson.Options);
        Assert.Contains(list!, r => r.Id == created.Id);
    }

    [Fact]
    public async Task Create_WithInvalidGameSession_ReturnsBadRequest()
    {
        var campaign = await CreateCampaignAsync("Results Invalid Session Campaign");
        var scenario = await CreateScenarioAsync("Results Invalid Session Scenario");
        var map = await CreateMapAsync("Results Invalid Session Map");
        var faction = await CreateFactionAsync("Results Invalid Session Faction");
        var army = await CreateArmyAsync("Results Invalid Session Army", faction.Id);

        var mission = await CreateCampaignScenarioAsync(campaign.Id, scenario.Id, map.Id, 0);
        var progress = await CreateProgressAsync(campaign.Id, army.Id);

        var response = await _client.PostAsJsonAsync(
            $"/api/campaign-progress/{progress.Id}/results",
            new CampaignResult { CampaignScenarioId = mission.Id, GameSessionId = Guid.NewGuid(), Won = false },
            TestJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Delete_CampaignScenarioWithResult_ReturnsConflict()
    {
        var campaign = await CreateCampaignAsync("Results Scenario Delete-Protection Campaign");
        var scenario = await CreateScenarioAsync("Results Scenario Delete-Protection Scenario");
        var map = await CreateMapAsync("Results Scenario Delete-Protection Map");
        var faction = await CreateFactionAsync("Results Scenario Delete-Protection Faction");
        var army = await CreateArmyAsync("Results Scenario Delete-Protection Army", faction.Id);

        var mission = await CreateCampaignScenarioAsync(campaign.Id, scenario.Id, map.Id, 0);
        var progress = await CreateProgressAsync(campaign.Id, army.Id);

        await _client.PostAsJsonAsync(
            $"/api/campaign-progress/{progress.Id}/results",
            new CampaignResult { CampaignScenarioId = mission.Id, Won = true },
            TestJson.Options);

        var deleteResponse = await _client.DeleteAsync($"/api/campaign-scenarios/{mission.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteResponse.StatusCode);
    }
}
