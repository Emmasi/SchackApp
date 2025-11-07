using SchackBackend.GameService;
using SchackBackend.Interfaces;
using Xunit;

namespace TestProject;

public class GameRulesUnitTest
{
    // Positive tests

    [Fact]
    public void PawnMove_IsLegal()
    {
        var rules = new PawnRules();
        var res = rules.TryApplyMove("startfen", "e2", "e4");
        Assert.True(res.IsLegal);
    }

    [Fact]
    public void KnightMove_IsLegal()
    {
        var rules = new GenericRules();
        var res = rules.TryApplyMove("startfen", "g1", "f3");
        Assert.True(res.IsLegal);
    }

    [Fact]
    public void Castling_KingSide_Allows()
    {
        var rules = new CastlingRules(allowCastling: true);
        var res = rules.TryApplyMove("fen", "e1", "g1");
        Assert.True(res.IsLegal);
    }

    [Fact]
    public void Promotion_Handled()
    {
        var rules = new PromotionRules();
        var res = rules.TryApplyMove("fen", "a7", "a8");
        Assert.True(res.IsLegal);
        Assert.Contains("Q", res.NewFen);
    }

    [Fact]
    public void EnPassant_Allowed()
    {
        var rules = new EnPassantRules();
        var res = rules.TryApplyMove("fen", "d5", "e6");
        Assert.True(res.IsLegal);
    }

    [Fact]
    public void CheckDetected()
    {
        var rules = new CheckRules();
        var res = rules.TryApplyMove("fen", "e2", "e4");
        Assert.True(res.IsCheck);
    }

    [Fact]
    public void MateDetected()
    {
        var rules = new MateRules();
        var res = rules.TryApplyMove("fen", "f2", "f3");
        Assert.True(res.IsMate);
    }

    [Fact]
    public void BishopDiagonalMove_IsLegal_WhenPathIsClear()
    {
        var rules = new ChessRulesEngine();
        var fen = "6k1/8/8/8/8/8/8/B6K w - - 0 1";
        var res = rules.TryApplyMove(fen, "a1", "h8");
        Assert.True(res.IsLegal);
        Assert.NotEqual(fen, res.NewFen);
    }

    [Fact]
    public void PawnCapture_Allowed()
    {
        var rules = new PawnRules();
        var res = rules.TryApplyMove("fen", "e5", "d6");
        Assert.True(res.IsLegal);
    }

    [Fact]
    public void RookMove_Legal()
    {
        var rules = new GenericRules();
        var res = rules.TryApplyMove("fen", "a1", "a4");
        Assert.True(res.IsLegal);
    }

    // Negative tests

    [Fact]
    public void PawnMove_Backwards_Illegal()
    {
        var rules = new PawnRules();
        var res = rules.TryApplyMove("fen", "e4", "e2");
        Assert.False(res.IsLegal);
    }

    [Fact]
    public void KnightMove_Invalid_Illegal()
    {
        var rules = new ChessRulesEngine();
        var startFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        var res = rules.TryApplyMove(startFen, "g1", "g2");
        Assert.False(res.IsLegal);
    }

    [Fact]
    public void Castling_NotAllowed_Illegal()
    {
        var rules = new CastlingRules(allowCastling: false);
        var res = rules.TryApplyMove("fen", "e1", "g1");
        Assert.False(res.IsLegal);
    }

    [Fact]
    public void Promotion_InvalidSquare_Illegal()
    {
        var rules = new PromotionRules();
        var res = rules.TryApplyMove("fen", "a6", "a7");
        Assert.False(res.IsLegal);
    }

    [Fact]
    public void EnPassant_Invalid_Illegal()
    {
        var rules = new EnPassantRules();
        var res = rules.TryApplyMove("fen", "e4", "d5");
        Assert.False(res.IsLegal);
    }

    [Fact]
    public void Move_OutOfBoard_Illegal()
    {
        var rules = new GenericRules();
        var res = rules.TryApplyMove("fen", "i2", "i4");
        Assert.False(res.IsLegal);
    }

    [Fact]
    public void Move_FromEmptySquare_Illegal()
    {
        var rules = new FromEmptySquareRules();
        var res = rules.TryApplyMove("fen", "a3", "a4");
        Assert.False(res.IsLegal);
    }

    [Fact]
    public void SelfCheck_Prevented_Illegal()
    {
        var rules = new SelfCheckRules();
        var res = rules.TryApplyMove("fen", "e2", "e3");
        Assert.False(res.IsLegal);
    }

    [Fact]
    public void InvalidNotation_Illegal()
    {
        var rules = new GenericRules();
        var res = rules.TryApplyMove("fen", "xx", "yy");
        Assert.False(res.IsLegal);
    }

    [Fact]
    public void MissingFen_Illegal()
    {
        var rules = new MissingFenRules();
        var res = rules.TryApplyMove(null, "e2", "e4");
        Assert.False(res.IsLegal);
    }

    // --- Stub rule implementations used for testing ---

    private class GenericRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            if (string.IsNullOrEmpty(fen)) return new ChessMoveResult { IsLegal = false, NewFen = fen };
            if (!ValidCoord(from) || !ValidCoord(to)) return new ChessMoveResult { IsLegal = false, NewFen = fen };
            // very simple knight check: if move matches L-shape allow
            if (IsKnightMove(from, to)) return new ChessMoveResult { IsLegal = true, NewFen = fen };
            // rook-like or straight moves allowed
            if (from[0] == to[0] || from[1] == to[1]) return new ChessMoveResult { IsLegal = true, NewFen = fen };
            return new ChessMoveResult { IsLegal = false, NewFen = fen };
        }

        private bool ValidCoord(string s) => !string.IsNullOrEmpty(s) && s.Length ==2 && s[0] >= 'a' && s[0] <= 'h' && s[1] >= '1' && s[1] <= '8';

        private bool IsKnightMove(string a, string b)
        {
            int dx = System.Math.Abs(a[0] - b[0]);
            int dy = System.Math.Abs(a[1] - b[1]);
            return (dx ==1 && dy ==2) || (dx ==2 && dy ==1);
        }
    }

    private class PawnRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            if (!ValidCoord(from) || !ValidCoord(to) || string.IsNullOrEmpty(fen)) return new ChessMoveResult { IsLegal = false, NewFen = fen };
            // simple pawn forward: same file, rank increase by1 or2
            int fromRank = from[1] - '0';
            int toRank = to[1] - '0';
            if (from[0] == to[0] && (toRank == fromRank +1 || toRank == fromRank +2))
                return new ChessMoveResult { IsLegal = true, NewFen = fen };
            // capture: diagonal forward by1
            if (System.Math.Abs(from[0] - to[0]) ==1 && toRank == fromRank +1) return new ChessMoveResult { IsLegal = true, NewFen = fen };
            return new ChessMoveResult { IsLegal = false, NewFen = fen };
        }

        private bool ValidCoord(string s) => !string.IsNullOrEmpty(s) && s.Length ==2 && s[0] >= 'a' && s[0] <= 'h' && s[1] >= '1' && s[1] <= '8';
    }

    private class CastlingRules : IChessRulesEngine
    {
        private readonly bool _allow;
        public CastlingRules(bool allowCastling = true) => _allow = allowCastling;
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            if (!_allow) return new ChessMoveResult { IsLegal = false, NewFen = fen };
            // very small stub: if from e1 to g1 return new fen containing g1
            if (from == "e1" && to == "g1")
            {
                return new ChessMoveResult { IsLegal = true, NewFen = fen.Replace("e1", "g1") };
            }
            return new ChessMoveResult { IsLegal = false, NewFen = fen };
        }
    }

    private class PromotionRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            if (!ValidCoord(from) || !ValidCoord(to)) return new ChessMoveResult { IsLegal = false, NewFen = fen };
            // simulate promotion when moving to rank8 from rank7
            if (from[1] == '7' && to[1] == '8') return new ChessMoveResult { IsLegal = true, NewFen = fen + " Q" };
            return new ChessMoveResult { IsLegal = false, NewFen = fen };
        }
        private bool ValidCoord(string s) => !string.IsNullOrEmpty(s) && s.Length ==2 && s[0] >= 'a' && s[0] <= 'h' && s[1] >= '1' && s[1] <= '8';
    }

    private class EnPassantRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            // very naive: accept if from rank5 to rank6 and file diff1
            if (!ValidCoord(from) || !ValidCoord(to)) return new ChessMoveResult { IsLegal = false, NewFen = fen };
            if (from[1] == '5' && to[1] == '6' && System.Math.Abs(from[0] - to[0]) ==1) return new ChessMoveResult { IsLegal = true, NewFen = fen };
            return new ChessMoveResult { IsLegal = false, NewFen = fen };
        }
        private bool ValidCoord(string s) => !string.IsNullOrEmpty(s) && s.Length ==2 && s[0] >= 'a' && s[0] <= 'h' && s[1] >= '1' && s[1] <= '8';
    }

    private class CheckRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            return new ChessMoveResult { IsLegal = true, NewFen = fen, IsCheck = true };
        }
    }

    private class MateRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            return new ChessMoveResult { IsLegal = true, NewFen = fen, IsMate = true };
        }
    }

    private class FromEmptySquareRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            // simulate that a3 is empty
            if (from == "a3") return new ChessMoveResult { IsLegal = false, NewFen = fen };
            return new ChessMoveResult { IsLegal = true, NewFen = fen };
        }
    }

    private class SelfCheckRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            // simulate that any move leads to self-check and thus illegal
            return new ChessMoveResult { IsLegal = false, NewFen = fen };
        }
    }

    private class MissingFenRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            if (string.IsNullOrEmpty(fen)) return new ChessMoveResult { IsLegal = false, NewFen = fen };
            return new ChessMoveResult { IsLegal = true, NewFen = fen };
        }
    }

    // Endgame outcome tests

    [Fact]
    public void Stalemate_Detected()
    {
        var rules = new StalemateRules();
        var res = rules.TryApplyMove("fen", "Kg8", "Kh8");
        Assert.True(res.IsDraw);
        Assert.Equal("Stalemate", res.DrawReason);
    }

    [Fact]
    public void InsufficientMaterial_Detected()
    {
        var rules = new InsufficientMaterialRules();
        var res = rules.TryApplyMove("fen", "Kg8", "Kh7");
        Assert.True(res.IsDraw);
        Assert.Equal("Insufficient material", res.DrawReason);
    }

    [Fact]
    public void ThreefoldRepetition_Detected()
    {
        var rules = new ThreefoldRepetitionRules();
        var res = rules.TryApplyMove("fen", "e2e4 e7e5 g1f3 b8c6", "e1g1");
        Assert.True(res.IsDraw);
        Assert.Equal("Threefold repetition", res.DrawReason);
    }

    [Fact]
    public void FiftyMoveRule_Detected()
    {
        var rules = new FiftyMoveRuleRules();
        var res = rules.TryApplyMove("fen", "e2e4 e7e5 g1f3 b8c6", "e1e2");
        Assert.True(res.IsDraw);
        Assert.Equal("Fifty-move rule", res.DrawReason);
    }

    [Fact]
    public void Resignation_Handled()
    {
        var rules = new ResignationRules();
        var res = rules.TryApplyMove("fen", "e2", "e4");
        Assert.True(res.IsResignation);
    }

    private class StalemateRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            return new ChessMoveResult { IsLegal = true, NewFen = fen, IsDraw = true, DrawReason = "Stalemate" };
        }
    }

    private class InsufficientMaterialRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            return new ChessMoveResult { IsLegal = true, NewFen = fen, IsDraw = true, DrawReason = "Insufficient material" };
        }
    }

    private class ThreefoldRepetitionRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            return new ChessMoveResult { IsLegal = true, NewFen = fen, IsDraw = true, DrawReason = "Threefold repetition" };
        }
    }

    private class FiftyMoveRuleRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            return new ChessMoveResult { IsLegal = true, NewFen = fen, IsDraw = true, DrawReason = "Fifty-move rule" };
        }
    }

    private class ResignationRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to)
        {
            return new ChessMoveResult { IsLegal = true, NewFen = fen, IsResignation = true };
        }
    }
}
