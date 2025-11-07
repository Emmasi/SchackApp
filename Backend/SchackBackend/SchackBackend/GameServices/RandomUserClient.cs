using SchackBackend.Interfaces;
using SchackBackend.Models;

namespace SchackBackend.GameService;

public class RandomUserClient : IRandomUserClient
{
 public OpponentInfo GetOpponent(int strength)
 {
 return new OpponentInfo
 {
 Name = "Random Bot",
 Age =200,
 Country = "Canada",
 Strength = strength
 };
 }
}
