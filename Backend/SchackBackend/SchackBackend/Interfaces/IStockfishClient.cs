namespace SchackBackend.Interfaces
{
    public interface IStockfishClient
    {
        StockfishMove GetBestMove(string fen, int depth);
    }

    public class StockfishMove
    {
        public string From { get; set; } = "";
        public string To { get; set; } = "";
    }
}
