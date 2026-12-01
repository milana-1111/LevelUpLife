using LevelUpLife.Api;
using LevelUpLife.Api.Endpoints;
using LevelUpLife.Core.Data;
using LevelUpLife.Core.Security;
using LevelUpLife.Core.Services;
using LevelUpLife.Core.Validation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

string connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=levelup-server.db";

builder.Services.AddDbContextFactory<AppDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddSingleton<InputValidator>();
builder.Services.AddSingleton<XpCalculator>();
builder.Services.AddSingleton<ISessionStore, NullSessionStore>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<IAuthService>(sp => sp.GetRequiredService<AuthService>());
builder.Services.AddSingleton<ITokenAuthenticator>(sp => sp.GetRequiredService<AuthService>());
builder.Services.AddSingleton<IHabitService, HabitService>();
builder.Services.AddSingleton<ILeaderboardService, LeaderboardService>();

var app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
    using AppDbContext db = factory.CreateDbContext();
    db.Database.EnsureCreated();
}

app.UseMiddleware<TokenAuthMiddleware>();

app.MapHealthEndpoints();
app.MapAuthEndpoints();
app.MapHabitEndpoints();
app.MapLeaderboardEndpoints();

app.Run();
