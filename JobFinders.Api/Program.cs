using JobFinders.Api.Configuration;

using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.EntityFrameworkCore;

using JobFinders.Application.Services;

using JobFinders.DAL;
using JobFinders.DAL.Repositories;

using JobFinders.Domain.Interfaces;
using JobFinders.Domain.Models;
using JobFinders.Domain.Entities;

using System.Text;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using JobFinders.Api.Middleware;
using JobFinders.Application.Interfaces;
using JobFinders.Api.Background;
using Serilog;
using Serilog.Events;
using Serilog.Filters;
using JobFinders.Api.Services;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("JobFinders.Api.Background.JobSearchBackground", LogEventLevel.Debug)
    .WriteTo.Console()
    .WriteTo.Logger(lc => lc
        .Filter.ByIncludingOnly(Matching.FromSource<JobSearchBackground>())
        .WriteTo.File("../Logs/.log", rollingInterval: RollingInterval.Day))
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog();

builder.Services.AddControllers();
var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>();

builder.Services.AddCors(options => options.AddPolicy("AllowClient",
    new CorsPolicyBuilder()
    .WithOrigins(origins ?? [])
    .AllowAnyHeader().AllowAnyMethod().AllowCredentials().Build()));

builder.Services.AddMemoryCache();
builder.Services.ConfigureMapster();

var jwtSettings = new JwtSettings
{
    Secret = builder.Configuration["JwtSecret"],
    Audience = builder.Configuration["JwtAudience"],
    Issuer = builder.Configuration["JwtIssuer"],
    ExpiryMinutes = int.Parse(builder.Configuration["AccessTokenMinutes"] ?? throw new InvalidOperationException("AccessTokenMinutes not configured")),
};

var key = Encoding.ASCII.GetBytes(jwtSettings?.Secret ?? throw new InvalidOperationException("JwtSecret not configured"));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtSettings.Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        NameClaimType = "id",
        RoleClaimType = "role",
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            if (ctx.Request.Cookies.TryGetValue("access_token", out var token))
            { 
                ctx.Token = token;
            }

            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IJobFinderManager, JobFinderManager>();
builder.Services.AddScoped<IEmailSender, AzureEmailSender>();
builder.Services.AddScoped<IHtmlLoader, HtmlLoader>();
builder.Services.AddScoped<ITransliterator, Transliterator>();
builder.Services.AddSingleton<IPageObserver, PageObserver>();
builder.Services.AddScoped<IUserManager, UserManager>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IJobsSearchService, JobsSearchService>();

builder.Services.AddScoped<IRepository<User>, Repository<User>>();
builder.Services.AddScoped<IRepository<Role>, Repository<Role>>();
builder.Services.AddScoped<IRepository<UserRole>, Repository<UserRole>>();
builder.Services.AddScoped<IRepository<ConfirmationCode>, Repository<ConfirmationCode>>();
builder.Services.AddScoped<IRepository<RefreshToken>, Repository<RefreshToken>>();
builder.Services.AddScoped<IRepository<SearchResult>, Repository<SearchResult>>();
builder.Services.AddScoped<IRepository<AutoSearchSetting>, Repository<AutoSearchSetting>>();
builder.Services.AddScoped<IRepository<SuggestedJobs>, Repository<SuggestedJobs>>();
builder.Services.AddScoped<IRepository<SavedJobs>, Repository<SavedJobs>>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddHttpContextAccessor();

builder.Services.AddSingleton<ICryptoService, AesCryptoService>();

builder.Services.AddHostedService<JobSearchBackground>();

builder.Services.Configure<List<JobFinderSetting>>(builder.Configuration.GetSection("JobFinderSettings"));

var connectionString = builder.Configuration["JobFinderDB"];
builder.Services.AddDbContext<JobFinderDbContext>(options => options.UseSqlite(connectionString));

Directory.CreateDirectory("../DB");

var app = builder.Build();

using var scope = app.Services.CreateAsyncScope();

//var cryptoService = scope.ServiceProvider.GetService<ICryptoService>();
//var text = cryptoService?.Decrypt("p6bI3uyWXfokFS/YOP1l536EXOQluPeud2rgU26mjKk=");

var dbContext = scope.ServiceProvider.GetService<JobFinderDbContext>();

if (dbContext is null)
{
    throw new InvalidOperationException(nameof(dbContext) + $" - DbContext is null.");
}

try
{
    await dbContext.Database.MigrateAsync();
}
catch (Exception ex)
{
    Console.ForegroundColor = ex.Message switch
    {
        var m when m.Contains("warning") => ConsoleColor.Yellow,
        var m when m.Contains("error") => ConsoleColor.Red,
        _ => ConsoleColor.Gray,
    };

    Console.WriteLine(ex.Message);
    throw;
}

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<ExceptionMiddleware>();
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseHttpsRedirection();

app.MapDefaultControllerRoute();

app.Run();

public partial class Program { }