namespace SchackBackend.Models;

public class OpponentInfo
{
    public string Name { get; set; }
    public int Age { get; set; }
    public string Country { get; set; }
    public int Strength { get; set; } // tex depth för Stockfish
}
