using CampusHub.ConfigCenter.Configuration;
using CampusHub.ConfigCenter.Middleware;
using CampusHub.ConfigCenter.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddXmlFile("portal.xml", optional: true, reloadOnChange: true)
    .AddIniFile("notifications.ini", optional: true, reloadOnChange: true)
    .AddTextFile("customsettings.txt")
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Notifications:Sender"] = "inmemory@campushub.local",
        ["Portal:SupportPhone"] = "+7-999-123-45-67"
    })
    .AddEnvironmentVariables("CAMPUSHUB_")
    .AddCommandLine(args);

builder.Services.Configure<PortalOptions>(builder.Configuration.GetSection("Portal"));
builder.Services.Configure<NotificationOptions>(builder.Configuration.GetSection("Notifications"));

var app = builder.Build();

app.UseMiddleware<PortalHeaderMiddleware>();

app.MapGet("/", () => Results.Content(@"
    <!DOCTYPE html>
    <html>
    <head>
        <meta charset='utf-8'>
        <title>CampusHub.ConfigCenter</title>
        <style>
            body { font-family: Arial, sans-serif; margin: 20px; }
            ul { line-height: 1.8; }
            a { text-decoration: none; color: #0366d6; }
            a:hover { text-decoration: underline; }
        </style>
    </head>
    <body>
        <h1>CampusHub.ConfigCenter</h1>
        <p>Учебный сервис диагностики конфигурации внутреннего портала колледжа</p>
        <h2>Тестовые маршруты:</h2>
        <ul>
            <li><a href='/config/raw'>/config/raw</a> - значения через IConfiguration</li>
            <li><a href='/config/section/portal'>/config/section/portal</a> - секция Portal через GetSection()</li>
            <li><a href='/config/tree'>/config/tree</a> - рекурсивный вывод структуры секции Portal</li>
            <li><a href='/config/connection'>/config/connection</a> - строка подключения DefaultConnection</li>
            <li><a href='/config/providers'>/config/providers</a> - список провайдеров конфигурации</li>
            <li><a href='/config/custom'>/config/custom</a> - данные из собственного провайдера</li>
            <li><a href='/config/bind'>/config/bind</a> - привязка через Bind()</li>
            <li><a href='/config/options'>/config/options</a> - значения через IOptions</li>
            <li><a href='/config/effective'>/config/effective</a> - итоговые значения с учётом приоритета</li>
        </ul>
    </body>
    </html>
", "text/html; charset=utf-8"));

app.MapGet("/config/raw", ([FromServices] IConfiguration config) => Results.Json(new
{
    PortalTitle = config["Portal:Title"],
    PortalSupportEmail = config["Portal:SupportEmail"],
    NotificationsSender = config["Notifications:Sender"]
}));

app.MapGet("/config/section/portal", ([FromServices] IConfiguration config) =>
{
    var section = config.GetSection("Portal");
    var data = new Dictionary<string, string?>();
    foreach (var child in section.GetChildren())
    {
        if (child.Value != null)
        {
            data[child.Key] = child.Value;
        }
    }
    return Results.Json(data);
});

app.MapGet("/config/tree", ([FromServices] IConfiguration config) =>
{
    var result = new List<object>();
    BuildTree(config.GetSection("Portal"), result, "");
    return Results.Json(result);
});

void BuildTree(IConfigurationSection section, List<object> result, string prefix)
{
    foreach (var child in section.GetChildren())
    {
        var key = string.IsNullOrEmpty(prefix) ? child.Key : $"{prefix}:{child.Key}";
        if (child.Value != null)
        {
            result.Add(new { Key = key, Value = child.Value });
        }
        BuildTree(child, result, key);
    }
}

app.MapGet("/config/connection", ([FromServices] IConfiguration config) =>
{
    var conn = config.GetConnectionString("DefaultConnection");
    return Results.Json(new { ConnectionString = conn ?? "not found" });
});

app.MapGet("/config/providers", () =>
{
    var config = (IConfigurationRoot)app.Configuration;
    var providers = new List<object>();
    for (int i = 0; i < config.Providers.Count(); i++)
    {
        providers.Add(new
        {
            Order = i,
            ProviderType = config.Providers.ElementAt(i).GetType().Name
        });
    }
    return Results.Json(providers);
});

app.MapGet("/config/custom", ([FromServices] IConfiguration config) => Results.Json(new
{
    PortalTheme = config["Portal:Theme"],
    PortalLanguage = config["Portal:Language"],
    MaintenanceMode = config["FeatureFlags:MaintenanceMode"]
}));

app.MapGet("/config/bind", ([FromServices] IConfiguration config) =>
{
    var portalOptions = new PortalOptions();
    config.GetSection("Portal").Bind(portalOptions);
    return Results.Json(portalOptions);
});

app.MapGet("/config/options", (IOptions<PortalOptions> portalOpts, IOptions<NotificationOptions> notifOpts) =>
{
    return Results.Json(new
    {
        Portal = portalOpts.Value,
        Notifications = notifOpts.Value
    });
});

app.MapGet("/config/effective", ([FromServices] IConfiguration config, IWebHostEnvironment env) => Results.Json(new
{
    Environment = env.EnvironmentName,
    PortalTitle = config["Portal:Title"],
    PortalTitleNote = "appsettings.json -> appsettings.Development.json -> commandLineArgs (CampusHub-CMD)",
    PortalSupportEmail = config["Portal:SupportEmail"],
    PortalSupportEmailNote = "appsettings.json -> appsettings.Development.json (dev-support@campushub.local)",
    NotificationsSender = config["Notifications:Sender"],
    NotificationsSenderNote = "appsettings.json -> notifications.ini -> InMemoryCollection (inmemory@campushub.local)"
}));

app.Run();