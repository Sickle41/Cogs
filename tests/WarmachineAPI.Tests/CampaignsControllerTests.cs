using System.Net;
using System.Net.Http.Json;
using WarmachineAPI.Models;

namespace WarmachineAPI.Tests;

public class CampaignsControllerTests : IClassFixture<WarmachineApiFactory>
{
    private readonly HttpClient _client;

    public CampaignsControllerTests(WarmachineApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Create_Then_Get_ReturnsCampaign()
    {
        var campaign = new Campaign { Name = "The Fall of Caspia", Description = "A Cygnaran campaign." };

        var createResponse = await _client.PostAsJsonAsync("/api/campaigns", campaign, TestJson.Options);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<Campaign>(TestJson.Options);
        Assert.NotNull(created);
        Assert.NotEqual(Guid.Empty, created!.Id);

        var getResponse = await _client.GetAsync($"/api/campaigns/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var fetched = await getResponse.Content.ReadFromJsonAsync<Campaign>(TestJson.Options);
        Assert.Equal("The Fall of Caspia", fetched!.Name);
    }

    [Fact]
    public async Task Update_ChangesName()
    {
        var campaign = new Campaign { Name = "Draft Campaign" };
        var createResponse = await _client.PostAsJsonAsync("/api/campaigns", campaign, TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<Campaign>(TestJson.Options);

        created!.Name = "Renamed Campaign";
        var updateResponse = await _client.PutAsJsonAsync($"/api/campaigns/{created.Id}", created, TestJson.Options);
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/campaigns/{created.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<Campaign>(TestJson.Options);
        Assert.Equal("Renamed Campaign", fetched!.Name);
    }

    [Fact]
    public async Task Delete_RemovesCampaign()
    {
        var campaign = new Campaign { Name = "Disposable Campaign" };
        var createResponse = await _client.PostAsJsonAsync("/api/campaigns", campaign, TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<Campaign>(TestJson.Options);

        var deleteResponse = await _client.DeleteAsync($"/api/campaigns/{created!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/campaigns/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task GetById_NonExistent_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/campaigns/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithEmptyName_ReturnsBadRequest()
    {
        var campaign = new Campaign { Name = "" };

        var response = await _client.PostAsJsonAsync("/api/campaigns", campaign, TestJson.Options);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Delete_WithDependentScenario_ReturnsConflict()
    {
        var createResponse = await _client.PostAsJsonAsync(
            "/api/campaigns", new Campaign { Name = "Delete-Protected Campaign" }, TestJson.Options);
        var campaign = await createResponse.Content.ReadFromJsonAsync<Campaign>(TestJson.Options);

        var scenarioResponse = await _client.PostAsJsonAsync(
            "/api/scenarios", new Scenario { Name = "Campaign Delete-Protection Scenario" }, TestJson.Options);
        var scenario = await scenarioResponse.Content.ReadFromJsonAsync<Scenario>(TestJson.Options);

        var mapResponse = await _client.PostAsJsonAsync(
            "/api/maps", new Map { Name = "Campaign Delete-Protection Map" }, TestJson.Options);
        var map = await mapResponse.Content.ReadFromJsonAsync<Map>(TestJson.Options);

        await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign!.Id}/scenarios",
            new CampaignScenario { ScenarioId = scenario!.Id, MapId = map!.Id, SequenceOrder = 0 },
            TestJson.Options);

        var deleteResponse = await _client.DeleteAsync($"/api/campaigns/{campaign.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteResponse.StatusCode);
    }
}
