using OSEL.BackgroundServices.Helper;
using OSEL.BackgroundServices.Models;
using OSEL.BackgroundServices.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
Log.Logger = new LoggerConfiguration()
            .WriteTo.File(path: $"{Path.GetPathRoot(Environment.SystemDirectory)}DesignaCSVExportLogs\\audit-log.txt",
                          rollingInterval: RollingInterval.Day)
            .CreateLogger();

builder.Host.UseSerilog();

var config = builder.Configuration;

string manualInpurFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ManualInpurFile");
if (!Directory.Exists(manualInpurFile))
{
    try
    {
        Directory.CreateDirectory(manualInpurFile);
        File.CreateText(Path.Combine(manualInpurFile, "SqlManual.txt"));
        File.CreateText(Path.Combine(manualInpurFile, "PostgreManual.txt"));
    }catch { }    
}

// Check if the settings are already encrypted
var isEncrypted = config["IsEncrypted"];
if (string.IsNullOrEmpty(isEncrypted) || isEncrypted.ToLower() == "false")
{
    EncryptAppSettings(config);
}

builder.Host.UseWindowsService();
builder.Host.ConfigureServices((context, services) =>
{
    services.AddSingleton<SqlFtpClient>(provider =>
    {
        var config = provider.GetRequiredService<IConfiguration>();
        return new SqlFtpClient(config);
    });
    services.AddSingleton<PostgreFtpClient>(provider =>
    {
        var config = provider.GetRequiredService<IConfiguration>();
        return new PostgreFtpClient(config);
    });
    services.AddHostedService<SqlDataExportBackgroundService>();    
    services.AddHostedService<PostgreDataExportBackgroundService>();
    services.AddHostedService<SqlFileUploadBackgroundService>();
    services.AddHostedService<PostgreFileUploadBackgroundService>();
    services.AddSingleton<IBaseBackgroundService, BaseBackgroundService>();
    services.Configure<SqlFtpSetting>(builder.Configuration.GetSection("SqlFtpSetting"));
    services.Configure<PostGreFtpSetting>(builder.Configuration.GetSection("PostGreFtpSetting"));
});

// Add services to the container.
builder.Services.AddHttpClient();
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();
app.Run();


void EncryptAppSettings(IConfiguration config)
{
    // Paths to your appsettings.json
    var configPath = Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json");

    // Read the appsettings.json file
    var json = File.ReadAllText(configPath);
    dynamic jsonObj = Newtonsoft.Json.JsonConvert.DeserializeObject(json)!;

    // Encrypt the sensitive data
    jsonObj["SqlFtpSetting"]["Connection"] = EncryptionHelper.Encrypt((string)jsonObj["SqlFtpSetting"]["Connection"]);
    jsonObj["SqlFtpSetting"]["Password"] = EncryptionHelper.Encrypt((string)jsonObj["SqlFtpSetting"]["Password"]);
    jsonObj["SqlFtpSetting"]["ServerUrl"] = EncryptionHelper.Encrypt((string)jsonObj["SqlFtpSetting"]["ServerUrl"]);
    jsonObj["SqlFtpSetting"]["Username"] = EncryptionHelper.Encrypt((string)jsonObj["SqlFtpSetting"]["Username"]);
    jsonObj["PostGreFtpSetting"]["Connection"] = EncryptionHelper.Encrypt((string)jsonObj["PostGreFtpSetting"]["Connection"]);
    jsonObj["PostGreFtpSetting"]["Password"] = EncryptionHelper.Encrypt((string)jsonObj["PostGreFtpSetting"]["Password"]);
    jsonObj["PostGreFtpSetting"]["ServerUrl"] = EncryptionHelper.Encrypt((string)jsonObj["PostGreFtpSetting"]["ServerUrl"]);
    jsonObj["PostGreFtpSetting"]["Username"] = EncryptionHelper.Encrypt((string)jsonObj["PostGreFtpSetting"]["Username"]);

    // Mark the settings as encrypted
    jsonObj["IsEncrypted"] = true;

    // Write the updated JSON to file
    string output = Newtonsoft.Json.JsonConvert.SerializeObject(jsonObj, Newtonsoft.Json.Formatting.Indented);
    File.WriteAllText(configPath, output);
}

