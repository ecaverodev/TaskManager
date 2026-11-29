using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using TaskManager.Api.Authentication;
using TaskManager.Api.ErrorHandling;
using TaskManager.Api.Filters;
using TaskManager.Application;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Common;
using TaskManager.Infrastructure;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Security;

const string FrontendCorsPolicyName = "frontend";
const string BearerSecuritySchemeId = "Bearer";
const string ResetDemoDataArgument  = "--reset-demo-data";
string[] defaultFrontendOrigins     = ["http://localhost:4200"];
string[] supportedCultures          = ["en", "es"];

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton(
    builder.Configuration.GetSection(TaskListPagingOptions.SectionName).Get<TaskListPagingOptions>() ?? new TaskListPagingOptions());

builder.Services
    .AddControllers()
    .AddJsonOptions(json => json.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddLocalization(localization => localization.ResourcesPath = "Resources");

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddHealthChecks();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>(JwtBearerConfiguration.ApplyJwtOptions);
builder.Services.AddAuthorization();

var allowedFrontendOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? defaultFrontendOrigins;
builder.Services.AddCors(cors => cors.AddPolicy(FrontendCorsPolicyName, policy => policy
    .WithOrigins(allowedFrontendOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders(SuccessMessageAttribute.HeaderName)));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(swagger =>
{
    swagger.SwaggerDoc("v1", new OpenApiInfo { Title = "Task Manager API", Version = "v1" });

    var bearerScheme = new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "Paste the accessToken returned by /api/auth/login",
        Reference    = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = BearerSecuritySchemeId }
    };
    swagger.AddSecurityDefinition(BearerSecuritySchemeId, bearerScheme);
    swagger.AddSecurityRequirement(new OpenApiSecurityRequirement { [bearerScheme] = [] });
});

var app = builder.Build();

await using (var initializationScope = app.Services.CreateAsyncScope())
{
    var scopedServices = initializationScope.ServiceProvider;
    var dbContext      = scopedServices.GetRequiredService<TaskManagerDbContext>();
    var passwordHasher = scopedServices.GetRequiredService<IPasswordHasher>();
    var timeProvider   = scopedServices.GetRequiredService<TimeProvider>();

    if (args.Contains(ResetDemoDataArgument))
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException($"{ResetDemoDataArgument} deletes every user and task, so it only runs in the Development environment.");

        await DatabaseInitializer.ResetDemoDataAsync(dbContext, passwordHasher, timeProvider);
        app.Logger.LogInformation("Demo data reset: every user and task was deleted and the demo data was inserted again.");
        return;
    }

    await DatabaseInitializer.InitializeAsync(
        dbContext,
        passwordHasher,
        timeProvider,
        seedDemoData: app.Configuration.GetValue("Database:SeedDemoData", true));
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRequestLocalization(localization => localization
    .SetDefaultCulture(supportedCultures[0])
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures));

app.UseCors(FrontendCorsPolicyName);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

public partial class Program { }
