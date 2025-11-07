using System;
using System.Collections.Generic;
using Xunit;
using SchackBackend.GameService;
using SchackBackend.Interfaces;
using SchackBackend.Models;

namespace TestProject
{
    public class GameServiceUnitTest
    {
        // Simple test doubles
        private class FixedRandomUser : IRandomUserClient
        {
            private readonly int _strength;
            public FixedRandomUser(int strength = 3) => _strength = strength;
            public OpponentInfo GetOpponent(int strength) => new OpponentInfo { Name = "Bot", Age = 0, Country = "X", Strength = _strength };
        }

        private class FixedStockfish : IStockfishClient
        {
            public StockfishMove LastRequested { get; private set; }
            private readonly StockfishMove _moveToReturn;
            public FixedStockfish(string from = "a7", string to = "a6") => _moveToReturn = new StockfishMove { From = from, To = to };
            public StockfishMove GetBestMove(string fen, int depth)
            {
                LastRequested = new StockfishMove { From = fen ?? "", To = depth.ToString() };
                return _moveToReturn;
            }
        }

        // Rules engine that can be configured to return specified sequence of results
        private class SequenceRules : IChessRulesEngine
        {
            private readonly Queue<ChessMoveResult> _responses = new Queue<ChessMoveResult>();
            public void Enqueue(ChessMoveResult r) => _responses.Enqueue(r);
            public ChessMoveResult TryApplyMove(string fen, string from, string to)
            {
                return _responses.Count > 0 ? _responses.Dequeue() : new ChessMoveResult { IsLegal = true, NewFen = fen };
            }
        }

        [Fact]
        public void CreateGame_ReturnsGameState_WithOpponentStrength()
        {
            var svc = new GameService(new FixedRandomUser(5), new SequenceRules(), new FixedStockfish());
            var g = svc.CreateGame(5);
            Assert.NotNull(g);
            Assert.Equal(5, g.Opponent.Strength);
            Assert.False(string.IsNullOrWhiteSpace(g.GameId));
        }

        [Fact]
        public void GetGame_ReturnsSameInstance_IfExists()
        {
            var svc = new GameService(new FixedRandomUser(), new SequenceRules(), new FixedStockfish());
            var g = svc.CreateGame(2);
            var f = svc.GetGame(g.GameId);
            Assert.Same(g, f);
        }

        [Fact]
        public void CreateGame_UniqueIds()
        {
            var svc = new GameService(new FixedRandomUser(), new SequenceRules(), new FixedStockfish());
            var g1 = svc.CreateGame(1);
            var g2 = svc.CreateGame(1);
            Assert.NotEqual(g1.GameId, g2.GameId);
        }

        [Fact]
        public void MakeMove_PlayerLegal_AIlegal_UpdatesFenAndMoves()
        {
            var rules = new SequenceRules();
            // player move legal -> returns fen with turn b
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "fen b" });
            // ai move legal -> returns fen with turn w
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "fen w" });

            var sf = new FixedStockfish("e7", "e5");
            var svc = new GameService(new FixedRandomUser(), rules, sf);
            var g = svc.CreateGame(1);

            var resp = svc.MakeMove(g.GameId, "e2", "e4");
            Assert.Equal("e2e4", resp.PlayerMove);
            Assert.Equal("e7e5", resp.AiMove);
            Assert.Equal("fen w", g.Fen);
            Assert.Equal("w", resp.Status.Turn);
        }

        [Fact]
        public void MakeMove_PlayerIllegal_Throws()
        {
            var rules = new SequenceRules();
            rules.Enqueue(new ChessMoveResult { IsLegal = false, NewFen = "orig" });
            var svc = new GameService(new FixedRandomUser(), rules, new FixedStockfish());
            var g = svc.CreateGame(1);
            var ex = Assert.Throws<Exception>(() => svc.MakeMove(g.GameId, "e2", "e9"));
            Assert.Contains("Illegal", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void MakeMove_UnknownGame_Throws()
        {
            var svc = new GameService(new FixedRandomUser(), new SequenceRules(), new FixedStockfish());
            Assert.Throws<Exception>(() => svc.MakeMove("no-id", "a2", "a3"));
        }

        [Fact]
        public void MakeMove_AiIllegal_FenRemainsPlayerFen_And_AiMoveEmpty()
        {
            var rules = new SequenceRules();
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "afterPlayer b" });
            // AI move illegal
            rules.Enqueue(new ChessMoveResult { IsLegal = false, NewFen = "afterPlayer b" });

            var sf = new FixedStockfish("b7", "b5");
            var svc = new GameService(new FixedRandomUser(), rules, sf);
            var g = svc.CreateGame(1);

            var resp = svc.MakeMove(g.GameId, "d2", "d4");
            Assert.Equal("afterPlayer b", resp.FenAfterPlayer);
            Assert.Equal(resp.FenAfterPlayer, resp.FenAfterAi);
            Assert.Equal(string.Empty, resp.AiMove);
        }

        [Fact]
        public void MakeMove_StatusFlags_ReflectRules()
        {
            var rules = new SequenceRules();
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "pfen b" });
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "afen w", IsCheck = true, IsMate = false });

            var svc = new GameService(new FixedRandomUser(), rules, new FixedStockfish("a7", "a6"));
            var g = svc.CreateGame(1);
            var resp = svc.MakeMove(g.GameId, "a2", "a3");
            Assert.True(resp.Status.IsCheck);
            Assert.False(resp.Status.IsMate);
        }

        [Fact]
        public void MultipleGames_IndependentStates()
        {
            var svc = new GameService(new FixedRandomUser(), new SequenceRules(), new FixedStockfish());
            var g1 = svc.CreateGame(1);
            var g2 = svc.CreateGame(2);
            Assert.NotEqual(g1.GameId, g2.GameId);
            g1.Fen = "changed1";
            g2.Fen = "changed2";
            Assert.Equal("changed1", svc.GetGame(g1.GameId).Fen);
            Assert.Equal("changed2", svc.GetGame(g2.GameId).Fen);
        }

        [Fact]
        public void CreateGame_StartFen_IsStandardStartingPosition()
        {
            var svc = new GameService(new FixedRandomUser(), new SequenceRules(), new FixedStockfish());
            var g = svc.CreateGame(1);
            Assert.StartsWith("rnbqkbnr", g.Fen);
            Assert.Contains("KQkq", g.Fen);
        }

        [Fact]
        public void MakeMove_PlayerMoveRecordedCorrectly()
        {
            var rules = new SequenceRules();
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "pfen b" });
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "afen w" });
            var svc = new GameService(new FixedRandomUser(), rules, new FixedStockfish("h7", "h5"));
            var g = svc.CreateGame(1);
            var r = svc.MakeMove(g.GameId, "h2", "h4");
            Assert.Equal("h2h4", r.PlayerMove);
            Assert.Equal("h7h5", r.AiMove);
        }

        [Fact]
        public void Stockfish_Receive_FenFromPlayerMove()
        {
            var rules = new SequenceRules();
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "playerfen b" });
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "aifen w" });
            var sf = new FixedStockfish();
            var svc = new GameService(new FixedRandomUser(), rules, sf);
            var g = svc.CreateGame(1);
            svc.MakeMove(g.GameId, "a2", "a3");
            Assert.NotNull(sf.LastRequested);
            Assert.Contains("playerfen", sf.LastRequested.From);
        }

        [Fact]
        public void MakeMove_WhenStockfishReturnsEmptyMove_AiMoveEmptyHandled()
        {
            var rules = new SequenceRules();
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "pf b" });
            // AI response unused because stockfish returns empty
            rules.Enqueue(new ChessMoveResult { IsLegal = false, NewFen = "pf b" });
            var sf = new FixedStockfish(string.Empty, string.Empty);
            var svc = new GameService(new FixedRandomUser(), rules, sf);
            var g = svc.CreateGame(1);
            var r = svc.MakeMove(g.GameId, "b2", "b3");
            Assert.Equal(string.Empty, r.AiMove);
        }

        [Fact]
        public void MakeMove_AiReturnsCheckAndMateFlags()
        {
            var rules = new SequenceRules();
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "pf b" });
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "af w", IsCheck = true, IsMate = true });
            var svc = new GameService(new FixedRandomUser(), rules, new FixedStockfish("c7", "c5"));
            var g = svc.CreateGame(1);
            var res = svc.MakeMove(g.GameId, "c2", "c4");
            Assert.True(res.Status.IsCheck);
            Assert.True(res.Status.IsMate);
        }

        [Fact]
        public void GetGame_ReturnsNull_ForMissingGameId()
        {
            var svc = new GameService(new FixedRandomUser(), new SequenceRules(), new FixedStockfish());
            var r = svc.GetGame("not-found");
            Assert.Null(r);
        }

        [Fact]
        public void MakeMove_ThrowsWithMessage_IllegalMove()
        {
            var rules = new SequenceRules();
            rules.Enqueue(new ChessMoveResult { IsLegal = false, NewFen = "orig" });
            var svc = new GameService(new FixedRandomUser(), rules, new FixedStockfish());
            var g = svc.CreateGame(1);
            var ex = Assert.Throws<Exception>(() => svc.MakeMove(g.GameId, "a1", "a9"));
            Assert.Contains("Illegal", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void MakeMove_AiIllegal_DoesNotThrow()
        {
            var rules = new SequenceRules();
            rules.Enqueue(new ChessMoveResult { IsLegal = true, NewFen = "pfen b" });
            rules.Enqueue(new ChessMoveResult { IsLegal = false, NewFen = "pfen b" });
            var svc = new GameService(new FixedRandomUser(), rules, new FixedStockfish("d7", "d5"));
            var g = svc.CreateGame(1);
            var r = svc.MakeMove(g.GameId, "d2", "d4");
            Assert.Equal(r.FenAfterPlayer, r.FenAfterAi);
        }

        [Fact]
        public void CreateManyGames_PerformanceSmoke()
        {
            var svc = new GameService(new FixedRandomUser(), new SequenceRules(), new FixedStockfish());
            var ids = new List<string>();
            for (int i = 0; i < 100; i++) ids.Add(svc.CreateGame(i).GameId);
            Assert.Equal(100, ids.Count);
            Assert.Equal(100, new HashSet<string>(ids).Count);
        }
    }
}
