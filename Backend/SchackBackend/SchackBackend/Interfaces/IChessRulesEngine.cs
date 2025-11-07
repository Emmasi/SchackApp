namespace SchackBackend.Interfaces;

public interface IChessRulesEngine
{
    ChessMoveResult TryApplyMove(string fen, string from, string to);
}

public class ChessMoveResult
{
    public bool IsLegal { get; set; }
    public string NewFen { get; set; }
    public bool IsCheck { get; set; }
    public bool IsMate { get; set; }
    // New properties for endgame outcomes
    public bool IsDraw { get; set; }
    public string DrawReason { get; set; }
    public bool IsResignation { get; set; }
}
