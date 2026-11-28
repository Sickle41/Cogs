using System.Net;
using System.Net.Http.Json;
using WarmachineAPI.Models;

namespace WarmachineAPI.Tests;

public class CampaignProgressControllerTests : IClassFixture<WarmachineApiFactory>
{
    private readonly HttpClient _client;

    public CampaignProgressControllerTests(WarmachineApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<Campaign> CreateCampaignAsync(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/campaigns", new Campaign { Name = name }, TestJson.Options);
        return (await response.Content.ReadFromJsonAsync<Campaign>(TestJson.Options))!;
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

    [Fact]
    public async Task Create_WithInvalidCampaign_ReturnsBadRequest()
    {
        var faction = await CreateFactionAsync("Progress Invalid Campaign Faction");
        var army = await CreateArmyAsync("Progress Invalid Campaign Army", faction.Id);

        var response = await _client.PostAsJsonAsync(
            $"/api/campaigns/{Guid.NewGuid()}/progress",
            new CampaignProgress { ArmyId = army.Id },
            TestJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithInvalidArmy_ReturnsBadRequest()
    {
        var campaign = await CreateCampaignAsync("Progress Invalid Army Campaign");

        var response = await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/progress",
            new CampaignProgress { ArmyId = Guid.NewGuid() },
            TestJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ThenGet_StartsAtZero()
    {
        var campaign = await CreateCampaignAsync("Progress Start Campaign");
        var faction = await CreateFactionAsync("Progress Start Faction");
        var army = await CreateArmyAsync("Progress Start Army", faction.Id);

        var createResponse = await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/progress", new CampaignProgress { ArmyId = army.Id }, TestJson.Options);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<CampaignProgress>(TestJson.Options);
        Assert.Equal(0, created!.CurrentSequenceOrder);
        Assert.Equal(0, created.Wins);
        Assert.Equal(0, created.Losses);

        var getResponse = await _client.GetAsync($"/api/campaign-progress/{created.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<CampaignProgress>(TestJson.Options);
        Assert.Equal(army.Id, fetched!.ArmyId);
    }

    [Fact]
    public async Task Advance_WithWin_IncrementsWinsAndSequence()
    {
        var campaign = await CreateCampaignAsync("Progress Advance Win Campaign");
        var faction = await CreateFactionAsync("Progress Advance Win Faction");
        var army = await CreateArmyAsync("Progress Advance Win Army", faction.Id);

        var createResponse = await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/progress", new CampaignProgress { ArmyId = army.Id }, TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<CampaignProgress>(TestJson.Options);

        var advanceResponse = await _client.PostAsJsonAsync(
            $"/api/campaign-progress/{created!.Id}/advance", new { Won = true }, TestJson.Options);
        Assert.Equal(HttpStatusCode.NoContent, advanceResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/campaign-progress/{created.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<CampaignProgress>(TestJson.Options);
        Assert.Equal(1, fetched!.Wins);
        Assert.Equal(0, fetched.Losses);
        Assert.Equal(1, fetched.CurrentSequenceOrder);
    }

    [Fact]
    public async Task Advance_WithLoss_IncrementsLossesAndSequence()
    {
        var campaign = await CreateCampaignAsync("Progress Advance Loss Campaign");
        var faction = await CreateFactionAsync("Progress Advance Loss Faction");
        var army = await CreateArmyAsync("Progress Advance Loss Army", faction.Id);

        var createResponse = await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/progress", new CampaignProgress { ArmyId = army.Id }, TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<CampaignProgress>(TestJson.Options);

        await _client.PostAsJsonAsync(
            $"/api/campaign-progress/{created!.Id}/advance", new { Won = false }, TestJson.Options);

        var getResponse = await _client.GetAsync($"/api/campaign-progress/{created.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<CampaignProgress>(TestJson.Options);
        Assert.Equal(0, fetched!.Wins);
        Assert.Equal(1, fetched.Losses);
        Assert.Equal(1, fetched.CurrentSequenceOrder);
    }

    [Fact]
    public async Task Delete_ThenGetById_ReturnsNotFound()
    {
        var campaign = await CreateCampaignAsync("Progress Delete Campaign");
        var faction = await CreateFactionAsync("Progress Delete Faction");
        var army = await CreateArmyAsync("Progress Delete Army", faction.Id);

        var createResponse = await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/progress", new CampaignProgress { ArmyId = army.Id }, TestJson.Options);
        var created = await createResponse.Content.ReadFromJsonAsync<CampaignProgress>(TestJson.Options);

        var deleteResponse = await _client.DeleteAsync($"/api/campaign-progress/{created!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/campaign-progress/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_CampaignWithProgress_ReturnsConflict()
    {
        var campaign = await CreateCampaignAsync("Progress Delete-Protected Campaign");
        var faction = await CreateFactionAsync("Progress Delete-Protected Faction");
        var army = await CreateArmyAsync("Progress Delete-Protected Army", faction.Id);

        await _client.PostAsJsonAsync(
            $"/api/campaigns/{campaign.Id}/progress", new CampaignProgress { ArmyId = army.Id }, TestJson.Options);

        var deleteResponse = await _client.DeleteAsync($"/api/campaigns/{campaign.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteResponse.StatusCode);
    }
}
