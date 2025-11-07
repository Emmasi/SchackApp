using SchackBackend.GameService;
using SchackBackend.Interfaces;
using SchackBackend.Models;

namespace TestProject;

public class GamebordUnitTest
{
    private class TestRandomUserClient : IRandomUserClient
    {
        public OpponentInfo GetOpponent(int strength) => new OpponentInfo
        {
            Name = "Test Bot",
            Age = 0,
            Country = "Test",
            Strength = strength
        };
    }

    private class TestChessRulesEngine : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            // Accept every move and toggle turn in the FEN
            var parts = fen.Split(' ');
            var turn = parts[1] == "w" ? "b" : "w";
            parts[1] = turn;
            var newFen = string.Join(' ', parts);

            return new ChessMoveResult
            {
                IsLegal = true,
                NewFen = newFen,
                IsCheck = false,
                IsMate = false
            };
        }
    }

    private class TestChessRulesEngineIllegal : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            return new ChessMoveResult
            {
                IsLegal = false,
                NewFen = fen,
                IsCheck = false,
                IsMate = false
            };
        }
    }

    private class TestStockfishClient : IStockfishClient
    {
        public StockfishMove GetBestMove(string fen, int depth) => new StockfishMove { From = "a7", To = "a6" };
    }

    private string ExtractTurnFromFen(string fen) => fen.Split(' ')[1];

    [Fact]
    public void CreateGame_ReturnsNonEmptyFen()
    {
        var service = new GameService(new TestRandomUserClient(), new TestChessRulesEngine(), new TestStockfishClient());
        var game = service.CreateGame(1);
        Assert.NotNull(game);
        Assert.False(string.IsNullOrWhiteSpace(game.Fen));
    }

    [Fact]
    public void InitialTurn_IsWhite()
    {
        var service = new GameService(new TestRandomUserClient(), new TestChessRulesEngine(), new TestStockfishClient());
        var game = service.CreateGame(1);
        var turn = ExtractTurnFromFen(game.Fen);
        Assert.Equal("w", turn);
    }

    [Fact]
    public void FenContainsWhitePieces()
    {
        var service = new GameService(new TestRandomUserClient(), new TestChessRulesEngine(), new TestStockfishClient());
        var game = service.CreateGame(1);
        // check for uppercase letters indicating white pieces
        Assert.Contains(game.Fen, c => char.IsUpper(c));
    }

    [Fact]
    public void FenContainsBlackPieces()
    {
        var service = new GameService(new TestRandomUserClient(), new TestChessRulesEngine(), new TestStockfishClient());
        var game = service.CreateGame(1);
        Assert.Contains(game.Fen, c => char.IsLower(c));
    }

    [Fact]
    public void PawnCount_IsEightEach()
    {
        var service = new GameService(new TestRandomUserClient(), new TestChessRulesEngine(), new TestStockfishClient());
        var game = service.CreateGame(1);
        var fenBoard = game.Fen.Split(' ')[0];
        var whitePawns = fenBoard.Count(c => c == 'P');
        var blackPawns = fenBoard.Count(c => c == 'p');
        Assert.Equal(8, whitePawns);
        Assert.Equal(8, blackPawns);
    }

    [Fact]
    public void BoardHasPiecesOnBothSides()
    {
        var service = new GameService(new TestRandomUserClient(), new TestChessRulesEngine(), new TestStockfishClient());
        var game = service.CreateGame(1);
        var fenBoard = game.Fen.Split(' ')[0];
        var whitePieces = fenBoard.Count(c => char.IsUpper(c));
        var blackPieces = fenBoard.Count(c => char.IsLower(c));
        Assert.True(whitePieces > 0);
        Assert.True(blackPieces > 0);
    }

    [Fact]
    public void GetGame_ById_ReturnsSameGame()
    {
        var service = new GameService(new TestRandomUserClient(), new TestChessRulesEngine(), new TestStockfishClient());
        var created = service.CreateGame(2);
        var fetched = service.GetGame(created.GameId);
        Assert.NotNull(fetched);
        Assert.Equal(created.GameId, fetched.GameId);
    }

    [Fact]
    public void MakeMove_TogglesTurn_AfterPlayerAndAi()
    {
        var service = new GameService(new TestRandomUserClient(), new TestChessRulesEngine(), new TestStockfishClient());
        var created = service.CreateGame(2);
        var result = service.MakeMove(created.GameId, "e2", "e4");
        // Our TestChessRulesEngine toggles turn for player and AI, so final turn should be 'w' (back to white)
        Assert.Equal("w", result.Status.Turn);
    }

    [Fact]
    public void MakeMove_UnknownGame_Throws()
    {
        var service = new GameService(new TestRandomUserClient(), new TestChessRulesEngine(), new TestStockfishClient());
        Assert.Throws<Exception>(() => service.MakeMove("no-id", "e2", "e4"));
    }

    [Fact]
    public void MakeMove_PlayerIllegal_Throws()
    {
        var service = new GameService(new TestRandomUserClient(), new TestChessRulesEngineIllegal(), new TestStockfishClient());
        var created = service.CreateGame(2);
        Assert.Throws<Exception>(() => service.MakeMove(created.GameId, "e2", "e4"));
    }
}
