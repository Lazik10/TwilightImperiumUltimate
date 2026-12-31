using Serilog;
using TwilightImperiumUltimate.API.Services;
using TwilightImperiumUltimate.Core.Entities.Users;

var builder = WebApplication.CreateBuilder(args);

builder.Services.RegisterServices(builder.Configuration);
builder.Services.RegisterOptions(builder.Configuration);
builder.Host.UseSerilog((context, configuration) =>
{
    configuration.ReadFrom.Configuration(context.Configuration);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment() || app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UseRouting();

var allowedOrigins = new[] { app.Configuration["Frontend:Url"], app.Configuration["Frontend:LocalUrl"], app.Configuration["Frontend:LocalUrlIisExpress"], app.Configuration["Frontend:ProductionUrl"], app.Configuration["Frontend:WwwUrl"] }
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Select(origin => origin!.TrimEnd('/'))
    .Distinct()
    .ToArray();

app.UseCors(builder => builder
    .WithOrigins(allowedOrigins)
    .AllowAnyMethod()
    .AllowAnyHeader());

app.UseSession();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseHttpsRedirection();
app.MapControllers();
app.MapIdentityApi<TwilightImperiumUser>().Add(endpoint =>
{
    var route = (endpoint as RouteEndpointBuilder)?.RoutePattern.RawText?.Trim('/');
    if (route is "register" or "resendConfirmationEmail" or "forgotPassword")
    {
        // RegistrationController handles account creation and confirmation delivery outcomes.
        endpoint.Metadata.Add(new SuppressMatchingMetadata());
        endpoint.Metadata.Add(new ExcludeFromDescriptionAttribute());
    }
    else if (route is "login" or "resetPassword")
    {
        endpoint.Metadata.Add(new Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute("account"));
    }
});

Console.WriteLine($"Environment: {app.Environment.EnvironmentName}");

await app.CreateOrUpdateDbContextAsync();
await app.AppRunAsync();
