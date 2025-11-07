using SchackBackend.GameService;
using SchackBackend.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// 1. CORS-policy: tillåt din React-app att anropa API:t
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithOrigins("http://localhost:5173", "https://localhost:5173");
    });
});

builder.Services.AddSingleton<IGameService, GameService>();
if(!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddSingleton<IStockfishClient>(sp =>
    {
        var enginePath = Path.Combine(AppContext.BaseDirectory, "Engines", "stockfish.exe");
        return new StockfishClient(enginePath);
    });
}
builder.Services.AddSingleton<IRandomUserClient, RandomUserClient>();
builder.Services.AddSingleton<IChessRulesEngine, ChessRulesEngine>();
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("AllowFrontend");

if (!app.Environment.IsEnvironment("Testing") && !app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();

app.MapControllers();


app.Run();
