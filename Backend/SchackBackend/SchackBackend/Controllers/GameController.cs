using Microsoft.AspNetCore.Mvc;
using SchackBackend.Interfaces;
using SchackBackend.Models;

[ApiController]
[Route("api/[controller]")]
public class GameController : ControllerBase
{
    private readonly IGameService _service;

    public GameController(IGameService service)
    {
        _service = service;
    }

    // POST /api/game
    [HttpPost]
    public ActionResult<GameState> CreateGame([FromQuery] int strength = 5)
    {
        var game = _service.CreateGame(strength);
        return Ok(game);
    }

    // GET /api/game/{gameId}
    [HttpGet("{gameId}")]
    public ActionResult<GameState> GetGame(string gameId)
    {
        var game = _service.GetGame(gameId);
        if (game == null) return NotFound();
        return Ok(game);
    }

    // POST /api/game/{gameId}/move
    [HttpPost("{gameId}/move")]
    public ActionResult<MoveResponse> MakeMove(string gameId, [FromBody] MoveRequest req)
    {
        try
        {
            var result = _service.MakeMove(gameId, req.From, req.To);
            Console.WriteLine($" Svar till klient: player={result.FenAfterPlayer} | ai={result.FenAfterAi}");
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
