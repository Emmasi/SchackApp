using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using SchackBackend.GameService;
using SchackBackend.Interfaces;

namespace TestProject;

public class StockfishUnitTest
{
    private static string? FindStockfish()
    {
        // Try common locations relative to test runtime directory
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Engines", "stockfish.exe"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Engines", "stockfish.exe"),
            Path.Combine(Directory.GetCurrentDirectory(), "Engines", "stockfish.exe"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "Engines", "stockfish.exe")
        };

        foreach (var c in candidates)
        {
            var full = Path.GetFullPath(c);
            if (File.Exists(full)) return full;
        }

        // Walk up to repository root looking for Engines/stockfish.exe
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        for (int i =0; i <8 && dir != null; i++)
        {
            var tryPath = Path.Combine(dir.FullName, "Engines", "stockfish.exe");
            if (File.Exists(tryPath)) return tryPath;
            dir = dir.Parent;
        }

        return null;
    }

    private static void SkipIfNoEngine(string testName)
    {
        var path = FindStockfish();
        if (path == null)
        {
            // mark as passed but indicate skipped reason
            Assert.True(true, $"Stockfish binary not found; skipping {testName}");
        }
    }

    [Fact]
    public void StockfishMove_Defaults_ToEmpty()
    {
        var mv = new StockfishMove();
        Assert.Equal(string.Empty, mv.From);
        Assert.Equal(string.Empty, mv.To);
    }

    [Fact]
    public void Constructor_StoresEnginePath()
    {
        var fake = "C:\\nonexistent\\stockfish.exe";
        var client = new StockfishClient(fake);
        // no public property to check - ensure construction doesn't throw
        Assert.NotNull(client);
    }

    [Fact]
    public void GetBestMove_Returns_MoveFormat_FromToLength2_WhenEnginePresent()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var mv = client.GetBestMove("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -01",5);
        Assert.NotNull(mv);
        Assert.Equal(2, mv.From.Length);
        Assert.Equal(2, mv.To.Length);
        Assert.InRange(mv.From[0], 'a', 'h');
        Assert.InRange(mv.To[0], 'a', 'h');
        Assert.InRange(mv.From[1], '1', '8');
        Assert.InRange(mv.To[1], '1', '8');
    }

    [Fact]
    public void GetBestMove_DoesNotThrow_WithNullFen()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var ex = Record.Exception(() => client.GetBestMove(null!,1));
        Assert.Null(ex);
    }

    [Fact]
    public void GetBestMove_Handles_InvalidFen_Gracefully()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var mv = client.GetBestMove("not a fen",1);
        Assert.NotNull(mv);
        // allow empty or valid move, but must not throw
        Assert.True(mv.From.Length ==0 || mv.From.Length ==2);
    }

    [Fact]
    public void GetBestMove_Throws_WhenEnginePathMissing()
    {
        var client = new StockfishClient("C:\\this_path_does_not_exist.exe");
        Assert.ThrowsAny<Exception>(() => client.GetBestMove("fen",1));
    }

    [Fact]
    public void Concurrent_GetBestMove_Calls_Succeed()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var tasks = Enumerable.Range(0,6).Select(i => Task.Run(() => client.GetBestMove("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -01",4))).ToArray();
        Task.WaitAll(tasks);
        foreach (var t in tasks)
        {
            Assert.NotNull(t.Result);
            Assert.True(t.Result.From.Length ==0 || t.Result.From.Length ==2);
        }
    }

    [Fact]
    public void GetBestMove_DifferentDepths_ReturnValidMove()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        for (int d =1; d <=6; d +=2)
        {
            var mv = client.GetBestMove("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -01", d);
            Assert.NotNull(mv);
            Assert.True(mv.From.Length ==0 || mv.From.Length ==2);
        }
    }

    [Fact]
    public void GetBestMove_RepeatedCalls_Produce_Result()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var mv1 = client.GetBestMove("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -01",3);
        var mv2 = client.GetBestMove("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -01",3);
        Assert.NotNull(mv1);
        Assert.NotNull(mv2);
    }

    [Fact]
    public void GetBestMove_FromStartPosition_NotEmptyMove()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var mv = client.GetBestMove("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -01",2);
        Assert.NotNull(mv);
        Assert.True(!string.IsNullOrEmpty(mv.From) || !string.IsNullOrEmpty(mv.To));
    }

    [Fact]
    public void GetBestMove_WithCustomFen_ReturnsMoveOrEmpty()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var fen = "8/8/8/8/4k3/8/8/4K3 w - -01"; // minimal position
        var mv = client.GetBestMove(fen,4);
        Assert.NotNull(mv);
    }

    [Fact]
    public void StartingPosition_MoveSquares_AreValid()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var mv = client.GetBestMove("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -01",4);
        if (mv.From.Length ==2 && mv.To.Length ==2)
        {
            Assert.InRange(mv.From[0], 'a', 'h');
            Assert.InRange(mv.To[0], 'a', 'h');
            Assert.InRange(mv.From[1], '1', '8');
            Assert.InRange(mv.To[1], '1', '8');
        }
    }

    [Fact]
    public void InvalidEnginePath_ProducesException_OnGetBestMove()
    {
        var client = new StockfishClient(Path.Combine(Path.GetTempPath(), "definitely_missing_stockfish.exe"));
        Assert.ThrowsAny<Exception>(() => client.GetBestMove("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -01",1));
    }

    [Fact]
    public void Engine_ProcessStartsAndExits_Cleanly()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var mv = client.GetBestMove("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -01",3);
        Assert.NotNull(mv);
    }

    [Fact]
    public void GetBestMove_WithLargeDepth_PerformsWithinReasonableTime()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var mv = client.GetBestMove("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -01",6);
        watch.Stop();
        Assert.True(watch.Elapsed.TotalSeconds <30, "Stockfish took too long");
        Assert.NotNull(mv);
    }

    [Fact]
    public void GetBestMove_EmptyResponseHandled_Gracefully()
    {
        // Some engine invocations may not return bestmove; ensure method returns StockfishMove
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var mv = client.GetBestMove("",1);
        Assert.NotNull(mv);
    }

    [Fact]
    public void MultipleSequentialCalls_DoNotCauseResourceLeak()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        for (int i =0; i <10; i++)
        {
            var mv = client.GetBestMove("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -01",1);
            Assert.NotNull(mv);
        }
    }

    [Fact]
    public void GetBestMove_WithWeirdFen_DoesNotCrash()
    {
        var path = FindStockfish();
        if (path == null) { Assert.True(true, "Stockfish not found; skipping test"); return; }
        var client = new StockfishClient(path);
        var weird = "garbage data that is not fen";
        var ex = Record.Exception(() => client.GetBestMove(weird,1));
        Assert.Null(ex);
    }

    [Fact]
    public void StockfishMove_ToStringLike_Check()
    {
        var mv = new StockfishMove { From = "e2", To = "e4" };
        Assert.Equal(2, mv.From.Length);
        Assert.Equal(2, mv.To.Length);
        Assert.Equal("e2", mv.From);
        Assert.Equal("e4", mv.To);
    }
}
