using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
using SchackBackend.GameService;
using SchackBackend.Models;

namespace TestProject;

public class RandomUserUnitTest
{
    [Fact]
    public void GetOpponent_Returns_NonNull()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(3);
        Assert.NotNull(opp);
    }

    [Fact]
    public void GetOpponent_Name_IsNotEmpty()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(3);
        Assert.False(string.IsNullOrWhiteSpace(opp.Name));
    }

    [Fact]
    public void GetOpponent_Country_IsCanada()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(3);
        Assert.Equal("Canada", opp.Country);
    }

    [Fact]
    public void GetOpponent_Age_Is200_ByDefault()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(3);
        Assert.Equal(200, opp.Age);
    }

    [Fact]
    public void GetOpponent_Preserves_Strength()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(7);
        Assert.Equal(7, opp.Strength);
    }

    [Fact]
    public void GetOpponent_WithZeroStrength_ReturnsZeroStrength()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(0);
        Assert.Equal(0, opp.Strength);
    }

    [Fact]
    public void GetOpponent_WithNegativeStrength_ReturnsSameNegativeValue()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(-5);
        Assert.Equal(-5, opp.Strength);
    }

    [Fact]
    public void GetOpponent_WithMaxIntStrength_ReturnsMaxInt()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(int.MaxValue);
        Assert.Equal(int.MaxValue, opp.Strength);
    }

    [Fact]
    public void MultipleCalls_ReturnDistinctInstances()
    {
        var client = new RandomUserClient();
        var a = client.GetOpponent(3);
        var b = client.GetOpponent(3);
        Assert.NotSame(a, b);
    }

    [Fact]
    public void ModifyingReturnedObject_DoesNotAffectNewCall()
    {
        var client = new RandomUserClient();
        var a = client.GetOpponent(2);
        a.Name = "Modified";
        var b = client.GetOpponent(2);
        Assert.NotEqual("Modified", b.Name);
    }

    [Fact]
    public void ConcurrentCalls_DoNotThrow_AndReturnExpectedValues()
    {
        var client = new RandomUserClient();
        var tasks = Enumerable.Range(0, 50).Select(i => Task.Run(() => client.GetOpponent(i))).ToArray();
        Task.WaitAll(tasks);
        foreach (var t in tasks)
        {
            Assert.NotNull(t.Result);
            Assert.False(string.IsNullOrWhiteSpace(t.Result.Name));
        }
    }

    [Fact]
    public void OpponentInfo_SerializesAndDeserializes_Correctly()
    {
        var client = new RandomUserClient();
        var original = client.GetOpponent(4);
        var json = JsonSerializer.Serialize(original);
        var deserialized = JsonSerializer.Deserialize<OpponentInfo>(json);
        Assert.NotNull(deserialized);
        Assert.Equal(original.Name, deserialized.Name);
        Assert.Equal(original.Strength, deserialized.Strength);
    }

    [Fact]
    public void Name_IsConsistent_AcrossCalls_ForSameStrength()
    {
        var client = new RandomUserClient();
        var a = client.GetOpponent(3);
        var b = client.GetOpponent(3);
        Assert.Equal(a.Name, b.Name);
    }

    [Fact]
    public void DoesNotThrow_OnExtremeNegativeStrength()
    {
        var client = new RandomUserClient();
        Exception ex = Record.Exception(() => client.GetOpponent(int.MinValue));
        Assert.Null(ex);
    }

    [Fact]
    public void Country_IsNonEmptyString()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(1);
        Assert.False(string.IsNullOrWhiteSpace(opp.Country));
    }

    [Fact]
    public void Name_IsNotDefaultEmptyString()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(1);
        Assert.NotEqual(string.Empty, opp.Name);
    }

    [Fact]
    public void Age_IsNonNegative()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(1);
        Assert.True(opp.Age >= 0);
    }

    [Fact]
    public void DifferentStrengths_ProduceDifferentStrengthValues()
    {
        var client = new RandomUserClient();
        var a = client.GetOpponent(1);
        var b = client.GetOpponent(5);
        Assert.NotEqual(a.Strength, b.Strength);
    }

    [Fact]
    public void ReturnedObjects_HaveExpectedPropertiesPopulated()
    {
        var client = new RandomUserClient();
        var opp = client.GetOpponent(2);
        Assert.NotNull(opp.Name);
        Assert.NotNull(opp.Country);
        Assert.IsType<int>(opp.Age);
        Assert.IsType<int>(opp.Strength);
    }

    [Fact]
    public void ValueEquality_ForSameInput()
    {
        var client = new RandomUserClient();
        var a = client.GetOpponent(7);
        var b = client.GetOpponent(7);
        Assert.Equal(a.Name, b.Name);
        Assert.Equal(a.Country, b.Country);
        Assert.Equal(a.Age, b.Age);
        Assert.Equal(a.Strength, b.Strength);
    }
}
