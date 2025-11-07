namespace SchackBackend.Models;

public class GameState
{
    public string GameId { get; set; }
    public string Fen { get; set; }
    public OpponentInfo Opponent { get; set; }
}
