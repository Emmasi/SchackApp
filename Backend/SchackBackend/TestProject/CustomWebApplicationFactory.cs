using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SchackBackend;
using SchackBackend.Interfaces;
using SchackBackend.Models;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            RemoveService<IRandomUserClient>(services);
            RemoveService<IChessRulesEngine>(services);
            RemoveService<IStockfishClient>(services);

            services.AddSingleton<IRandomUserClient, TestRandomUserClient>();
            services.AddSingleton<IChessRulesEngine, TestChessRulesEngine>();
            services.AddSingleton<IStockfishClient, TestStockfishClient>();
        });
    }

    private static void RemoveService<T>(IServiceCollection services)
    {
        var desc = services.FirstOrDefault(d => d.ServiceType == typeof(T));
        if (desc != null) services.Remove(desc);
    }

    private class TestRandomUserClient : IRandomUserClient
    {
        public OpponentInfo GetOpponent(int strength) => new()
        {
            Name = "Test Bot",
            Age = 0,
            Country = "Test",
            Strength = strength
        };
    }

    private class TestChessRulesEngine : IChessRulesEngine
    {
        public ChessMoveResult TryApplyMove(string fen, string from, string to) => new()
        {
            IsLegal = true,
            NewFen = fen,
            IsCheck = false,
            IsMate = false
        };
    }

    private class TestStockfishClient : IStockfishClient
    {
        public StockfishMove GetBestMove(string fen, int depth) => new()
        {
            From = "a7",
            To = "a6"
        };
    }
}
