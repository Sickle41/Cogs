using System.Net;
using System.Net.Http.Json;
using WarmachineAPI.Models;

namespace WarmachineAPI.Tests;

public class CampaignScenariosControllerTests : IClassFixture<WarmachineApiFactory>
{
    private readonly HttpClient _client;

    public CampaignScenariosControllerTests(WarmachineApiFactory factory)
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

    [Fact]
    public async Task Create_WithInvalidCampaign_ReturnsBadRequest()
    {
        var scenario = await CreateScenarioAsync("Orphan Mission Scenario");
        var map = await CreateMapAsync("Orphan Mission Map");

        var response = await _client.PostAsJsonAsync(
            $"/api/campaigns/{Guid.NewGuid()}/scenarios",
            new CampaignScenario { ScenarioId = scenario.Id, MapId = map.Id },
            TestJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithInvalidScenario_ReturnsBadRequest()
    {
        var campaign = await CreateCampaignAsync("Invalid Scenario Campaign");
        var map = await CreateMapAsync("Invalid Scenario Map");

        var response = await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/scenarios",
            new CampaignScenario { ScenarioId = Guid.NewGuid(), MapId = map.Id },
            TestJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithInvalidMap_ReturnsBadRequest()
    {
        var campaign = await CreateCampaignAsync("Invalid Map Campaign");
        var scenario = await CreateScenarioAsync("Invalid Map Scenario");

        var response = await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/scenarios",
            new CampaignScenario { ScenarioId = scenario.Id, MapId = Guid.NewGuid() },
            TestJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ThenGet_RoundTripsMission()
    {
        var campaign = await CreateCampaignAsync("Round Trip Campaign");
        var scenario = await CreateScenarioAsync("Round Trip Scenario");
        var map = await CreateMapAsync("Round Trip Map");

        var createResponse = await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/scenarios",
            new CampaignScenario
            {
                ScenarioId = scenario.Id,
                MapId = map.Id,
                SequenceOrder = 1,
                MissionName = "Mission 1: The Opening Gambit"
            },
            TestJson.Options);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<CampaignScenario>(TestJson.Options);
        Assert.Equal(campaign.Id, created!.CampaignId);

        var getResponse = await _client.GetAsync($"/api/campaign-scenarios/{created.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<CampaignScenario>(TestJson.Options);
        Assert.Equal("Mission 1: The Opening Gambit", fetched!.MissionName);
    }

    [Fact]
    public async Task GetForCampaign_OrdersBySequence()
    {
        var campaign = await CreateCampaignAsync("Ordered Campaign");
        var scenario = await CreateScenarioAsync("Ordered Scenario");
        var map = await CreateMapAsync("Ordered Map");

        await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/scenarios",
            new CampaignScenario { ScenarioId = scenario.Id, MapId = map.Id, SequenceOrder = 2, MissionName = "Second" },
            TestJson.Options);
        await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/scenarios",
            new CampaignScenario { ScenarioId = scenario.Id, MapId = map.Id, SequenceOrder = 1, MissionName = "First" },
            TestJson.Options);

        var response = await _client.GetAsync($"/api/campaigns/{campaign.Id}/scenarios");
        var list = await response.Content.ReadFromJsonAsync<List<CampaignScenario>>(TestJson.Options);

        Assert.Equal("First", list![0].MissionName);
        Assert.Equal("Second", list[1].MissionName);
    }

    [Fact]
    public async Task Delete_ThenGetById_ReturnsNotFound()
    {
        var campaign = await CreateCampaignAsync("Delete Mission Campaign");
        var scenario = await CreateScenarioAsync("Delete Mission Scenario");
        var map = await CreateMapAsync("Delete Mission Map");

        var createResponse = await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/scenarios",
            new CampaignScenario { ScenarioId = scenario.Id, MapId = map.Id },
            TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<CampaignScenario>(TestJson.Options);

        var deleteResponse = await _client.DeleteAsync($"/api/campaign-scenarios/{created!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/campaign-scenarios/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }
}
