namespace SchackBackend.Models;

public class MoveResponse
{
    public string FenAfterPlayer { get; set; }
    public string FenAfterAi { get; set; }
    public string PlayerMove { get; set; }
    public string AiMove { get; set; }

    public MoveStatus Status { get; set; }
}

public class MoveStatus
{
    public string Turn { get; set; } // "w" eller "b"
    public bool IsCheck { get; set; }
    public bool IsMate { get; set; }
}
