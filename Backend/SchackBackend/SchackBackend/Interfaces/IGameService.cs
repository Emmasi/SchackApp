using SchackBackend.Models;

namespace SchackBackend.Interfaces;

public interface IGameService
{
    GameState CreateGame(int strength);
    GameState GetGame(string gameId);
    MoveResponse MakeMove(string gameId, string from, string to);
}
