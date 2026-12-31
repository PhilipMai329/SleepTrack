// Configuration et démarrage de l'API.
using Sleeptrack.Hubs;
using Sleeptrack.Startup;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddSleeptrackData(builder.Configuration, builder.Environment)
    .AddSleeptrackServices(builder.Configuration, builder.Environment)
    .AddSleeptrackAuthentication(builder.Configuration, out var jwtKeyGenerated)
    .AddSleeptrackApi();

var app = builder.Build();

await app.InitializeAsync(jwtKeyGenerated);

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue("Swagger:Enabled", false))
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Sleeptrack API v1");
        options.DocumentTitle = "Sleeptrack API";
    });
}

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ScoreHub>(ScoreHub.Path);
app.MapHub<ChatHub>(ChatHub.Path);

app.Run();

public partial class Program
{
}
