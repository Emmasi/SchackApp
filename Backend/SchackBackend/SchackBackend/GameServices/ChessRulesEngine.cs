using ChessDotNetCore;
using SchackBackend.Interfaces;

namespace SchackBackend.GameService;

public class ChessRulesEngine : IChessRulesEngine
{
    public ChessMoveResult TryApplyMove(string fen, string from, string to)
    {
        // 1. ladda ställningen från FEN
        var game = new ChessGame(fen);

        // 2. ta reda på vems tur det är (fält 2 i FEN)
        var parts = fen.Split(' ');
        var turn = parts.Length > 1 ? parts[1] : "w";
        var player = turn == "w" ? Player.White : Player.Black;

        // 3. bygg draget
        var move = new Move(from, to, player);

        // 4. kolla om draget är lagligt
        if (!game.IsValidMove(move))
        {
            return new ChessMoveResult
            {
                IsLegal = false,
                NewFen = fen,
                IsCheck = false,
                IsMate = false
            };
        }

        // 5. gör draget
        game.MakeMove(move, true);

        // 6. ta ut ny FEN
        var newFen = game.GetFen();

        // 7. kolla om motståndaren står i schack/matt
        var opponent = player == Player.White ? Player.Black : Player.White;

        return new ChessMoveResult
        {
            IsLegal = true,
            NewFen = newFen,
            IsCheck = game.IsInCheck(opponent),
            IsMate = game.IsCheckmated(opponent)
        };
    }
}
