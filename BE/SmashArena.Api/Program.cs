using System.Text.Json.Serialization;
using SmashArena.Api.Configurations;
using SmashArena.Api.Logging;
using SmashArena.Common.Constants;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

config.ValidateStartupSettings();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .AddInvalidModelStateHandling();

builder.Services.AddCoreDependencies(config);
builder.Services.AddApiVersionings();
builder.Services.AddSwaggers();
builder.Services.AddSecurity(config);
builder.Services.AddCorsPolicy(config);
builder.Services.AddRealtime();

builder.AddMetricLogging(config);
builder.Services.AddMetricExporters(config);

builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddMaps(typeof(Program).Assembly);

    var license = config[ConfigKeys.AutoMapperLicense];
    if (!string.IsNullOrEmpty(license))
    {
        cfg.LicenseKey = license;
    }
});

builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.With<AccessTokenRedactionEnricher>());

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>(ConfigKeys.EnableSwagger))
{
    app.UseSwaggers();
}

app.UseCors();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.UseRealtime();
app.UseMetricExporters();

app.RunMigration();
app.RunQuartzMigration();
await app.SeedAdminAsync();

app.Run();

