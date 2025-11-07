using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;
using SchackBackend.Models;

namespace TestProject;

public class APIUnitTest : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    public APIUnitTest(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateGame_ReturnsOkAndGameState()
    {
        var client = _factory.CreateClient();
        var res = await client.PostAsync("/api/game?strength=3", null);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var game = await res.Content.ReadFromJsonAsync<GameState>();
        Assert.NotNull(game);
        Assert.Equal(3, game.Opponent.Strength);
    }

    [Fact]
    public async Task CreateGame_DefaultStrength_IsFive()
    {
        var client = _factory.CreateClient();
        var res = await client.PostAsync("/api/game", null);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var game = await res.Content.ReadFromJsonAsync<GameState>();
        Assert.NotNull(game);
        Assert.Equal(5, game.Opponent.Strength);
    }

    [Fact]
    public async Task CreateGame_InvalidQueryParameter_EitherOkOrBadRequest()
    {
        var client = _factory.CreateClient();
        var res = await client.PostAsync("/api/game?strength=notanint", null);
        Assert.True(res.StatusCode == HttpStatusCode.OK || res.StatusCode == HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetGame_ReturnsNotFound_ForUnknownId()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/game/no-such-id");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task GetGame_ReturnsOk_ForCreatedGame()
    {
        var client = _factory.CreateClient();
        var create = await client.PostAsync("/api/game?strength=4", null);
        var game = await create.Content.ReadFromJsonAsync<GameState>();
        var get = await client.GetAsync($"/api/game/{game.GameId}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var fetched = await get.Content.ReadFromJsonAsync<GameState>();
        Assert.Equal(game.GameId, fetched.GameId);
    }

    [Fact]
    public async Task MakeMove_ReturnsBadRequest_ForUnknownGame()
    {
        var client = _factory.CreateClient();
        var req = new MoveRequest { From = "e2", To = "e4" };
        var res = await client.PostAsJsonAsync("/api/game/no-id/move", req);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task MakeMove_ReturnsClientError_WhenMissingBody()
    {
        var client = _factory.CreateClient();
        var create = await client.PostAsync("/api/game?strength=2", null);
        var game = await create.Content.ReadFromJsonAsync<GameState>();
        var res = await client.PostAsync($"/api/game/{game.GameId}/move", null);
        Assert.True(res.StatusCode == HttpStatusCode.BadRequest || res.StatusCode == HttpStatusCode.UnsupportedMediaType);
    }

    [Fact]
    public async Task MakeMove_ReturnsOk_ForValidMove()
    {
        var client = _factory.CreateClient();
        var create = await client.PostAsync("/api/game?strength=3", null);
        var game = await create.Content.ReadFromJsonAsync<GameState>();
        var req = new MoveRequest { From = "e2", To = "e4" };
        var res = await client.PostAsJsonAsync($"/api/game/{game.GameId}/move", req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var moveResp = await res.Content.ReadFromJsonAsync<MoveResponse>();
        Assert.NotNull(moveResp);
        Assert.Equal(req.From + req.To, moveResp.PlayerMove);
    }

    [Fact]
    public async Task CreateMultipleGames_UniqueIds()
    {
        var client = _factory.CreateClient();
        var g1 = await (await client.PostAsync("/api/game?strength=1", null)).Content.ReadFromJsonAsync<GameState>();
        var g2 = await (await client.PostAsync("/api/game?strength=2", null)).Content.ReadFromJsonAsync<GameState>();
        Assert.NotEqual(g1.GameId, g2.GameId);
    }

    [Fact]
    public async Task Api_EndToEnd_CreateAndMove_ReturnsValidMoveResponse()
    {
        var client = _factory.CreateClient();
        var create = await client.PostAsync("/api/game?strength=2", null);
        var game = await create.Content.ReadFromJsonAsync<GameState>();
        var req = new MoveRequest { From = "e2", To = "e4" };
        var moveRes = await (await client.PostAsJsonAsync($"/api/game/{game.GameId}/move", req)).Content.ReadFromJsonAsync<MoveResponse>();
        Assert.NotNull(moveRes);
        Assert.False(string.IsNullOrWhiteSpace(moveRes.FenAfterPlayer));
        Assert.NotNull(moveRes.Status);
    }
}