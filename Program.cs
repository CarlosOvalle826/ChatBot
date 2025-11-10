using ChatBot.Bots;
using ChatBot.Controllers;
using ChatBot.Services;
using Microsoft.Bot.Builder;
using Microsoft.Bot.Builder.Integration.AspNet.Core;
using Microsoft.Bot.Connector.Authentication;
using System.IO;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);
// Opcional: activar logs en nivel Debug para ver scores detallados en consola
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Debug);


builder.Services.AddControllers().AddNewtonsoftJson();

// Ruta del archivo de BD (en la carpeta del proyecto)
var dbPath = Path.Combine(builder.Environment.ContentRootPath, "kb.db");
// DEBUG: mostrar en logs la ruta real del archivo de DB y si existe
var loggerForStartup = LoggerFactory.Create(lb => lb.AddConsole()).CreateLogger("StartupCheck");
loggerForStartup.LogInformation("DEBUG: dbPath = {DbPath}", dbPath);
loggerForStartup.LogInformation("DEBUG: File.Exists(dbPath) = {Exists}", System.IO.File.Exists(dbPath));

// Registrar DbInitializer y SqlKnowledgeService usando DI
builder.Services.AddSingleton(new DbInitializer(dbPath));
builder.Services.AddSingleton<SqlKnowledgeService>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<SqlKnowledgeService>>();
    return new SqlKnowledgeService(dbPath, logger);
});
// Después de registrar SqlKnowledgeService, añade:
builder.Services.AddSingleton<AgencyService>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<AgencyService>>();
    return new AgencyService(dbPath, logger);
});
// Registrar BotFrameworkAuthentication y adapter
builder.Services.AddSingleton<BotFrameworkAuthentication>(sp =>
    new ConfigurationBotFrameworkAuthentication(builder.Configuration));
builder.Services.AddSingleton<CloudAdapter, AdapterWithErrorHandler>();

// Registrar el bot (BancoBot)
builder.Services.AddTransient<IBot, BancoBot>();

var app = builder.Build();

// Inicializar DB (crea archivo y semillas si no existe)
using (var scope = app.Services.CreateScope())
{
    var init = scope.ServiceProvider.GetRequiredService<DbInitializer>();
    init.Initialize();
}

app.MapControllers();
app.Run();
