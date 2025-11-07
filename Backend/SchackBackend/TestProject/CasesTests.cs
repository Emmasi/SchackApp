using Xunit;
using SchackBackend.GameService;
using SchackBackend.Interfaces;
using SchackBackend.Models;

namespace TestProject;

public class CasesTests
{
    private class StubRandomUser : IRandomUserClient
    {
        public OpponentInfo GetOpponent(int strength) =>
            new OpponentInfo { Name = "StubBot", Age = 0, Country = "Test", Strength = strength };
    }

    private class StubRules : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to) =>
            new ChessMoveResult { IsLegal = true, NewFen = fen, IsCheck = false, IsMate = false };
    }

    private class StubStockfish : IStockfishClient
    {
        public StockfishMove GetBestMove(string fen, int depth) => new StockfishMove { From = "a7", To = "a6" };
    }

    // 50 positive strength cases — each will create a game and assert properties
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(14)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(18)]
    [InlineData(19)]
    [InlineData(20)]
    [InlineData(21)]
    [InlineData(22)]
    [InlineData(23)]
    [InlineData(24)]
    [InlineData(25)]
    [InlineData(26)]
    [InlineData(27)]
    [InlineData(28)]
    [InlineData(29)]
    [InlineData(30)]
    [InlineData(31)]
    [InlineData(32)]
    [InlineData(33)]
    [InlineData(34)]
    [InlineData(35)]
    [InlineData(36)]
    [InlineData(37)]
    [InlineData(38)]
    [InlineData(39)]
    [InlineData(40)]
    [InlineData(41)]
    [InlineData(42)]
    [InlineData(43)]
    [InlineData(44)]
    [InlineData(45)]
    [InlineData(46)]
    [InlineData(47)]
    [InlineData(48)]
    [InlineData(49)]
    [InlineData(50)]
    public void CreateGame_WithPositiveStrength_ProducesValidGame(int strength)
    {
        var svc = new GameService(new StubRandomUser(), new StubRules(), new StubStockfish());
        var game = svc.CreateGame(strength);

        Assert.NotNull(game);
        Assert.False(string.IsNullOrWhiteSpace(game.GameId));
        Assert.Equal(strength, game.Opponent.Strength);
        Assert.False(string.IsNullOrWhiteSpace(game.Fen));
    }

    // 50 negative strength cases — verify service still builds GameState and preserves strength value
    [Theory]
    [InlineData(-1)]
    [InlineData(-2)]
    [InlineData(-3)]
    [InlineData(-4)]
    [InlineData(-5)]
    [InlineData(-6)]
    [InlineData(-7)]
    [InlineData(-8)]
    [InlineData(-9)]
    [InlineData(-10)]
    [InlineData(-11)]
    [InlineData(-12)]
    [InlineData(-13)]
    [InlineData(-14)]
    [InlineData(-15)]
    [InlineData(-16)]
    [InlineData(-17)]
    [InlineData(-18)]
    [InlineData(-19)]
    [InlineData(-20)]
    [InlineData(-21)]
    [InlineData(-22)]
    [InlineData(-23)]
    [InlineData(-24)]
    [InlineData(-25)]
    [InlineData(-26)]
    [InlineData(-27)]
    [InlineData(-28)]
    [InlineData(-29)]
    [InlineData(-30)]
    [InlineData(-31)]
    [InlineData(-32)]
    [InlineData(-33)]
    [InlineData(-34)]
    [InlineData(-35)]
    [InlineData(-36)]
    [InlineData(-37)]
    [InlineData(-38)]
    [InlineData(-39)]
    [InlineData(-40)]
    [InlineData(-41)]
    [InlineData(-42)]
    [InlineData(-43)]
    [InlineData(-44)]
    [InlineData(-45)]
    [InlineData(-46)]
    [InlineData(-47)]
    [InlineData(-48)]
    [InlineData(-49)]
    [InlineData(-50)]
    public void CreateGame_WithNegativeStrength_PreservesStrength(int strength)
    {
        var svc = new GameService(new StubRandomUser(), new StubRules(), new StubStockfish());
        var game = svc.CreateGame(strength);

        Assert.NotNull(game);
        Assert.Equal(strength, game.Opponent.Strength);
    }
}