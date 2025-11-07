using SchackBackend.GameService;
using SchackBackend.Interfaces;

namespace TestProject
{
    public class InterfaceUnitTest
    {
        [Fact]
        public void RandomUserClient_ReturnsOpponent_WithGivenStrength()
        {
            var client = new RandomUserClient();
            var opp = client.GetOpponent(4);
            Assert.NotNull(opp);
            Assert.Equal(4, opp.Strength);
            Assert.False(string.IsNullOrWhiteSpace(opp.Name));
        }

        [Fact]
        public void RandomUserClient_AllowsNegativeStrength()
        {
            var client = new RandomUserClient();
            var opp = client.GetOpponent(-1);
            // Implementation currently just echoes strength into OpponentInfo.Strength
            Assert.Equal(-1, opp.Strength);
        }

        [Fact]
        public void ChessRulesEngine_AppliesMoveAndUpdatesFen()
        {
            var rules = new ChessRulesEngine();
            var initialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

            var res = rules.TryApplyMove(initialFen, "e2", "e4");

            Assert.NotNull(res);
            Assert.True(res.IsLegal);

            Assert.NotEqual(initialFen, res.NewFen);

            Assert.Equal("b", res.NewFen.Split(' ')[1]);
        }

        [Fact]
        public void ChessRulesEngine_ReturnsIllegal_WhenStubbedIllegal()
        {
            // Create a small anonymous implementation that always returns illegal
            IChessRulesEngine illegal = new TestIllegalRules();
            var res = illegal.TryApplyMove("fen", "a2", "a3");
            Assert.False(res.IsLegal);
        }

        private class TestIllegalRules : IChessRulesEngine
        {
            public ChessMoveResult TryApplyMove(string fen, string from, string to)
            {
                return new ChessMoveResult { IsLegal = false, NewFen = fen };
            }
        }

        [Fact]
        public void StockfishClient_InterfaceContract_StubImplementation()
        {
            IStockfishClient client = new TestStockfishClient();
            var mv = client.GetBestMove("somefen", 3);
            Assert.NotNull(mv);
            Assert.Equal(2, mv.From.Length);
            Assert.Equal(2, mv.To.Length);
        }

        private class TestStockfishClient : IStockfishClient
        {
            public StockfishMove GetBestMove(string fen, int depth) => new StockfishMove { From = "a2", To = "a3" };
        }

        [Fact]
        public void GameService_Implements_IGameService()
        {
            var rand = new RandomUserClient();
            var rules = new ChessRulesEngine();
            var stock = new TestStockfishClient();
            var svc = new GameService(rand, rules, stock);
            Assert.IsAssignableFrom<IGameService>(svc);
        }

        [Fact]
        public void GameService_CreateGame_PopulatesFields()
        {
            var rand = new RandomUserClient();
            var rules = new ChessRulesEngine();
            var stock = new TestStockfishClient();
            var svc = new GameService(rand, rules, stock);

            var game = svc.CreateGame(2);
            Assert.NotNull(game);
            Assert.False(string.IsNullOrWhiteSpace(game.GameId));
            Assert.NotNull(game.Opponent);
            Assert.Equal(2, game.Opponent.Strength);
            Assert.False(string.IsNullOrWhiteSpace(game.Fen));
        }

        [Fact]
        public void GameService_MakeMove_Throws_WhenPlayerMoveIllegal()
        {
            var rand = new RandomUserClient();
            var rules = new TestIllegalRules();
            var stock = new TestStockfishClient();
            var svc = new GameService(rand, rules, stock);
            var game = svc.CreateGame(1);
            Assert.Throws<Exception>(() => svc.MakeMove(game.GameId, "e2", "e4"));
        }

        [Fact]
        public void GameService_GetGame_ReturnsNull_ForUnknownId()
        {
            var rand = new RandomUserClient();
            var rules = new ChessRulesEngine();
            var stock = new TestStockfishClient();
            var svc = new GameService(rand, rules, stock);
            var g = svc.GetGame("non-existent");
            Assert.Null(g);
        }

        [Fact]
        public void GameService_MakeMove_HandlesAiIllegalMove_Gracefully()
        {
            // rules returns legal for player but illegal for AI move; simulate by creating rules that
            // return legal for first call and illegal for second. We'll use a counter.
            var rand = new RandomUserClient();
            var rules = new AlternatingRules();
            var stock = new TestStockfishClient();
            var svc = new GameService(rand, rules, stock);
            var game = svc.CreateGame(1);

            // Should not throw; AI illegal move results in fen staying at player's fen
            var response = svc.MakeMove(game.GameId, "e2", "e4");
            Assert.NotNull(response);
            Assert.Equal(response.FenAfterPlayer, response.FenAfterAi);
        }

        private class AlternatingRules : IChessRulesEngine
        {
            private int _count = 0;
            public ChessMoveResult TryApplyMove(string fen, string from, string to)
            {
                _count++;
                if (_count == 1)
                {
                    // player's move: legal
                    return new ChessMoveResult { IsLegal = true, NewFen = fen.Replace('w', 'b') };
                }
                // AI move: illegal
                return new ChessMoveResult { IsLegal = false, NewFen = fen };
            }
        }
    }
}
