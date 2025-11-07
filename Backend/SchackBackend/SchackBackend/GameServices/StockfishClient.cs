using System.Diagnostics;
using System.Text;
using SchackBackend.Interfaces;

namespace SchackBackend.GameService;

public class StockfishClient : IStockfishClient
{
    private readonly string _enginePath;

    public StockfishClient(string enginePath)
    {
        _enginePath = enginePath;
    }

    public StockfishMove GetBestMove(string fen, int depth)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _enginePath,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        };

        using (var process = new Process { StartInfo = psi })
        {
            process.Start();

            var sb = new StringBuilder();
            sb.AppendLine("uci");
            sb.AppendLine($"position fen {fen}");
            sb.AppendLine($"go depth {depth}");
            sb.AppendLine("quit");

            process.StandardInput.Write(sb.ToString());
            process.StandardInput.Flush();

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            foreach (var line in output.Split('\n'))
            {
                if (line.StartsWith("bestmove"))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2)
                    {
                        var move = parts[1];
                        return new StockfishMove
                        {
                            From = move.Substring(0, 2),
                            To = move.Substring(2, 2)
                        };
                    }
                }
            }

            return new StockfishMove();
        }
    }
}
