using SchackBackend.Models;

namespace SchackBackend.Interfaces;

public interface IRandomUserClient
{
    OpponentInfo GetOpponent(int strength);
}
