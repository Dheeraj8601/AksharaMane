using AksharaMane.API.Middleware;
using AksharaMane.Application;
using AksharaMane.Infrastructure;
using AksharaMane.Infrastructure.Authentication;
using AksharaMane.Persistence;
using AksharaMane.Persistence.DbContexts;
using AksharaMane.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// ------------------------------------------------------------
// Controllers
// ------------------------------------------------------------

builder.Services.AddControllers();


// ------------------------------------------------------------
// Swagger
// ------------------------------------------------------------

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
        "v1",
        new OpenApiInfo
        {
            Title = "AksharaMane API",
            Version = "v1"
        });

    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT access token."
        });

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference =
                        new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                },
                Array.Empty<string>()
            }
        });
});


// ------------------------------------------------------------
// Application / Infrastructure / Persistence
// ------------------------------------------------------------

builder.Services.AddApplication();

builder.Services.AddInfrastructure(
    builder.Configuration);

builder.Services.AddPersistence(
    builder.Configuration);


// ------------------------------------------------------------
// CORS
// ------------------------------------------------------------

var frontendUrl =
    builder.Configuration["Frontend:Url"];

var corsOrigins = new List<string>
{
    "http://localhost:5173",
    "https://localhost:5173"
};

if (!string.IsNullOrWhiteSpace(frontendUrl))
{
    corsOrigins.Add(frontendUrl);
}

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "FrontendPolicy",
        policy =>
        {
            policy
                .WithOrigins(corsOrigins.ToArray())
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
});


// ------------------------------------------------------------
// JWT Authentication
// ------------------------------------------------------------

var jwtSettings =
    builder.Configuration
        .GetSection(JwtSettings.SectionName)
        .Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "JWT configuration is missing.");

if (string.IsNullOrWhiteSpace(jwtSettings.Key))
{
    throw new InvalidOperationException(
        "JWT key is missing.");
}

if (string.IsNullOrWhiteSpace(jwtSettings.Issuer))
{
    throw new InvalidOperationException(
        "JWT issuer is missing.");
}

if (string.IsNullOrWhiteSpace(jwtSettings.Audience))
{
    throw new InvalidOperationException(
        "JWT audience is missing.");
}

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = jwtSettings.Issuer,
                ValidAudience = jwtSettings.Audience,

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            jwtSettings.Key)),

                ClockSkew = TimeSpan.Zero
            };
    });

builder.Services.AddAuthorization();


// ------------------------------------------------------------
// API Validation
// ------------------------------------------------------------

builder.Services.Configure<ApiBehaviorOptions>(
    options =>
    {
        options.InvalidModelStateResponseFactory =
            context =>
            {
                var errors = context.ModelState
                    .Where(x =>
                        x.Value?.Errors.Count > 0)
                    .ToDictionary(
                        x => x.Key,
                        x => x.Value!.Errors
                            .Select(e =>
                                string.IsNullOrWhiteSpace(
                                    e.ErrorMessage)
                                    ? "Invalid value."
                                    : e.ErrorMessage)
                            .ToArray());

                var response =
                    new ValidationProblemDetails(errors)
                    {
                        Status =
                            StatusCodes.Status400BadRequest,

                        Title =
                            "Validation failed",

                        Detail =
                            "One or more request fields are invalid.",

                        Instance =
                            context.HttpContext.Request.Path
                    };

                response.Extensions["traceId"] =
                    context.HttpContext.TraceIdentifier;

                return new BadRequestObjectResult(
                    response);
            };
    });


// ------------------------------------------------------------
// Rate Limiting
// ------------------------------------------------------------

builder.Services.AddRateLimiter(
    options =>
    {
        options.RejectionStatusCode =
            StatusCodes.Status429TooManyRequests;

        options.AddPolicy(
            "PublicOrderPolicy",
            httpContext =>
                RateLimitPartition
                    .GetFixedWindowLimiter(
                        partitionKey:
                            httpContext.Connection
                                .RemoteIpAddress?
                                .ToString()
                            ?? "unknown",

                        factory: _ =>
                            new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 10,

                                Window =
                                    TimeSpan.FromMinutes(1),

                                QueueLimit = 0,

                                AutoReplenishment = true
                            }));
    });


// ------------------------------------------------------------
// Health Checks
// ------------------------------------------------------------

builder.Services
    .AddHealthChecks()
    .AddDbContextCheck<AksharaManeDbContext>();


// ------------------------------------------------------------
// Build Application
// ------------------------------------------------------------

var app = builder.Build();


// ------------------------------------------------------------
// Swagger
// ------------------------------------------------------------

// Enabled in Azure as well as local development.
// This allows us to verify the deployed API.

app.UseSwagger();

app.UseSwaggerUI();


// ------------------------------------------------------------
// Health Check
// ------------------------------------------------------------

app.MapHealthChecks("/health");


// ------------------------------------------------------------
// Global Exception Handling
// ------------------------------------------------------------

app.UseGlobalExceptionHandling();


// ------------------------------------------------------------
// HTTPS
// ------------------------------------------------------------

app.UseHttpsRedirection();


// ------------------------------------------------------------
// Static Files
// ------------------------------------------------------------

app.UseStaticFiles();


// ------------------------------------------------------------
// CORS
// ------------------------------------------------------------

app.UseCors("FrontendPolicy");


// ------------------------------------------------------------
// Authentication / Authorization
// ------------------------------------------------------------

app.UseAuthentication();

app.UseAuthorization();


// ------------------------------------------------------------
// Rate Limiting
// ------------------------------------------------------------

app.UseRateLimiter();


// ------------------------------------------------------------
// Controllers
// ------------------------------------------------------------

app.MapControllers();


// ------------------------------------------------------------
// Seed Admin User
// ------------------------------------------------------------

await AdminUserSeeder.SeedAsync(
    app.Services);


// ------------------------------------------------------------
// Run
// ------------------------------------------------------------

app.Run();