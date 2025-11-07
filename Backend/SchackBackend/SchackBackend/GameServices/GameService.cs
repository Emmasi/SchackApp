using SchackBackend.Interfaces;
using SchackBackend.Models;
using System.Collections.Concurrent;
namespace SchackBackend.GameService;

public class GameService : IGameService
{
    private readonly ConcurrentDictionary<string, GameState> _games
        = new ConcurrentDictionary<string, GameState>();

    private readonly IRandomUserClient _randomUserClient;
    private readonly IChessRulesEngine _rules;
    private readonly IStockfishClient _stockfish;

    public GameService(
        IRandomUserClient randomUserClient,
        IChessRulesEngine rules,
        IStockfishClient stockfish)
    {
        _randomUserClient = randomUserClient;
        _rules = rules;
        _stockfish = stockfish;
    }

    public GameState CreateGame(int strength)
    {
        var id = Guid.NewGuid().ToString();
        var startFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        var opponent = _randomUserClient.GetOpponent(strength);

        var game = new GameState
        {
            GameId = id,
            Fen = startFen,
            Opponent = opponent
        };

        _games[id] = game;
        return game;
    }

    public GameState GetGame(string gameId)
    {
        return _games.TryGetValue(gameId, out var game) ? game : null;
    }

    public MoveResponse MakeMove(string gameId, string from, string to)
    {
        if (!_games.TryGetValue(gameId, out var game))
            throw new Exception("Game not found");

        // 1. spelarens drag
        var resultAfterPlayer = _rules.TryApplyMove(game.Fen, from, to);
        if (!resultAfterPlayer.IsLegal)
            throw new Exception("Illegal move");

        var fenAfterPlayer = resultAfterPlayer.NewFen;

        // 2. datorns drag
        var aiMove = _stockfish.GetBestMove(fenAfterPlayer, depth: game.Opponent.Strength);
        var resultAfterAi = _rules.TryApplyMove(fenAfterPlayer, aiMove.From, aiMove.To);

        string fenAfterAi;
        string aiMoveString = "";

        if (resultAfterAi.IsLegal)
        {
            fenAfterAi = resultAfterAi.NewFen;
            aiMoveString = aiMove.From + aiMove.To;
        }
        else
        {
            // om AI-draget inte gick — stanna på spelarens FEN
            fenAfterAi = fenAfterPlayer;
        }

        // uppdatera spelet
        game.Fen = fenAfterAi;

        return new MoveResponse
        {
            FenAfterPlayer = fenAfterPlayer,
            FenAfterAi = fenAfterAi,
            PlayerMove = from + to,
            AiMove = aiMoveString,
            Status = new MoveStatus
            {
                Turn = ExtractTurnFromFen(fenAfterAi),
                IsCheck = resultAfterAi.IsLegal ? resultAfterAi.IsCheck : false,
                IsMate = resultAfterAi.IsLegal ? resultAfterAi.IsMate : false
            }
        };
    }



    private string ExtractTurnFromFen(string fen)
    {
        // FEN format: "<pieces> <turn> ..."
        // vi splittar på space och tar index 1
        return fen.Split(' ')[1];
    }
}
