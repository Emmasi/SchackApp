using System;
using System.Text.Json;
using Xunit;
using SchackBackend.Models;

namespace TestProject
{
    public class ModelsUnitTest
    {
        [Fact]
        public void OpponentInfo_PropertyAssignment()
        {
            var o = new OpponentInfo
            {
                Name = "Bot",
                Age = 42,
                Country = "SE",
                Strength = 3
            };

            Assert.Equal("Bot", o.Name);
            Assert.Equal(42, o.Age);
            Assert.Equal("SE", o.Country);
            Assert.Equal(3, o.Strength);
        }

        [Fact]
        public void OpponentInfo_SerializeDeserialize_Roundtrip()
        {
            var original = new OpponentInfo { Name = "Bot", Age = 1, Country = "X", Strength = 5 };
            var json = JsonSerializer.Serialize(original);
            var deserialized = JsonSerializer.Deserialize<OpponentInfo>(json);
            Assert.NotNull(deserialized);
            Assert.Equal(original.Name, deserialized.Name);
            Assert.Equal(original.Age, deserialized.Age);
            Assert.Equal(original.Country, deserialized.Country);
            Assert.Equal(original.Strength, deserialized.Strength);
        }

        [Fact]
        public void GameState_PropertyAssignment()
        {
            var gs = new GameState
            {
                GameId = "game-1",
                Fen = "somefen",
                Opponent = new OpponentInfo { Name = "Bot", Age = 0, Country = "N", Strength = 2 }
            };

            Assert.Equal("game-1", gs.GameId);
            Assert.Equal("somefen", gs.Fen);
            Assert.NotNull(gs.Opponent);
            Assert.Equal(2, gs.Opponent.Strength);
        }

        [Fact]
        public void GameState_SerializeDeserialize_Roundtrip()
        {
            var gs = new GameState
            {
                GameId = "g2",
                Fen = "fen",
                Opponent = new OpponentInfo { Name = "B", Age = 9, Country = "C", Strength = 1 }
            };

            var json = JsonSerializer.Serialize(gs);
            var d = JsonSerializer.Deserialize<GameState>(json);
            Assert.NotNull(d);
            Assert.Equal(gs.GameId, d.GameId);
            Assert.Equal(gs.Fen, d.Fen);
            Assert.Equal(gs.Opponent.Strength, d.Opponent.Strength);
        }

        [Fact]
        public void MoveRequest_SerializeDeserialize_Roundtrip()
        {
            var req = new MoveRequest { From = "e2", To = "e4" };
            var json = JsonSerializer.Serialize(req);
            var d = JsonSerializer.Deserialize<MoveRequest>(json);
            Assert.NotNull(d);
            Assert.Equal("e2", d.From);
            Assert.Equal("e4", d.To);
        }

        [Fact]
        public void MoveResponse_SerializeDeserialize_Roundtrip_WithStatus()
        {
            var mr = new MoveResponse
            {
                FenAfterPlayer = "f1",
                FenAfterAi = "f2",
                PlayerMove = "e2e4",
                AiMove = "a7a6",
                Status = new MoveStatus { Turn = "b", IsCheck = true, IsMate = false }
            };

            var json = JsonSerializer.Serialize(mr);
            var d = JsonSerializer.Deserialize<MoveResponse>(json);
            Assert.NotNull(d);
            Assert.Equal(mr.FenAfterPlayer, d.FenAfterPlayer);
            Assert.Equal(mr.Status.Turn, d.Status.Turn);
            Assert.True(d.Status.IsCheck);
        }

        [Fact]
        public void ChessMoveResult_SetAndGet()
        {
            var r = new SchackBackend.Interfaces.ChessMoveResult
            {
                IsLegal = true,
                NewFen = "x",
                IsCheck = false,
                IsMate = false
            };

            Assert.True(r.IsLegal);
            Assert.Equal("x", r.NewFen);
        }

        [Fact]
        public void StockfishMove_SetAndGet()
        {
            var s = new SchackBackend.Interfaces.StockfishMove { From = "a2", To = "a3" };
            Assert.Equal("a2", s.From);
            Assert.Equal("a3", s.To);
        }

        [Fact]
        public void Deserialize_MalformedJson_Throws()
        {
            var badJson = "{ this is not valid json }";
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MoveRequest>(badJson));
        }

        [Fact]
        public void Deserialize_InvalidPropertyType_Throws()
        {
            // Strength is an int; providing a string should cause JsonException
            var json = "{ \"Name\": \"X\", \"Age\":1, \"Country\": \"C\", \"Strength\": \"notint\" }";
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OpponentInfo>(json));
        }
    }
}
