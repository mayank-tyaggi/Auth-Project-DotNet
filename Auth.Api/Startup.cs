using System.Text;
using Auth.Api.Filters;
using Auth.Api.Middlewares;
using Auth.Common.Responses;
using Auth.Utilities.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace Auth.Api;

/// <summary>
/// Composition root. <see cref="Register"/> wires DI by delegating to each layer's
/// Startup; <see cref="Configure"/> builds the HTTP pipeline. Called from Program.cs.
/// </summary>
public static class Startup
{
    public static IServiceCollection Register(IServiceCollection services, IConfiguration configuration)
    {
        // Cascade — Api directly references Business only; Business chains down through
        // Repository → Utilities and each layer registers its own services on the way.
        Auth.Business.Startup.Register(services, configuration);

        // ---------- API-specific: auth, MVC, filters, validation, swagger ----------
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
            ?? throw new InvalidOperationException("JWT settings are not configured.");

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
                    ClockSkew = TimeSpan.Zero
                };

                // JWT Bearer short-circuits the pipeline on auth failures — the global
                // exception middleware and response envelope filter never run in those cases.
                // These events intercept 401 / 403 and write the same ApiResponse envelope
                // that every other endpoint returns.
                options.Events = new JwtBearerEvents
                {
                    // No token supplied, or token is invalid / expired → 401
                    OnChallenge = async ctx =>
                    {
                        ctx.HandleResponse(); // suppress the default empty-body 401

                        var message = ctx.AuthenticateFailure is not null
                            ? $"Unauthorized: {ctx.AuthenticateFailure.Message}"
                            : "Unauthorized. A valid Bearer token is required.";

                        ctx.Response.StatusCode  = StatusCodes.Status401Unauthorized;
                        ctx.Response.ContentType = "application/json";

                        await ctx.Response.WriteAsJsonAsync(
                            ApiResponse.Fail(message, StatusCodes.Status401Unauthorized));
                    },

                    // Authenticated but missing the required role / policy → 403
                    OnForbidden = async ctx =>
                    {
                        ctx.Response.StatusCode  = StatusCodes.Status403Forbidden;
                        ctx.Response.ContentType = "application/json";

                        await ctx.Response.WriteAsJsonAsync(
                            ApiResponse.Fail(
                                "Forbidden. You do not have permission to access this resource.",
                                StatusCodes.Status403Forbidden));
                    }
                };
            });

        services.AddAuthorization();

        services.AddControllers(options =>
        {
            options.Filters.Add<ResponseEnvelopeFilter>();
        });

        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = ValidationProblemFactory.Create;
        });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Auth API",
                Version = "v1",
                Description = "Authentication & user management API."
            });

            // --- JWT Bearer security scheme ---
            // Defines a single security scheme named "Bearer" that lights up the
            // Authorize button in Swagger UI. The user pastes the raw JWT (no
            // "Bearer " prefix) and Swagger sends it on every request.
            const string schemeName = "Bearer";
            options.AddSecurityDefinition(schemeName, new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Paste the JWT only — Swagger will add the 'Bearer ' prefix automatically."
            });

            // Apply the scheme globally. Endpoints with [AllowAnonymous] (or no
            // [Authorize]) still work; Swagger just attaches the header when set.
            // Microsoft.OpenApi 2.x uses OpenApiSecuritySchemeReference (host doc
            // and external resource can be null at registration time — Swashbuckle
            // fixes them up when emitting the document).
            options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecuritySchemeReference(schemeName, doc, externalResource: null!),
                    new List<string>()
                }
            });
        });

        return services;
    }

    public static WebApplication Configure(WebApplication app)
    {
        // Swagger is enabled in all environments (dev + production).
        // In production the base URL is read from "Swagger:BaseUrl" in appsettings
        // so the "Try it out" feature hits the correct host (e.g. Azure App Service).
        app.UseSwagger(options =>
        {
            var baseUrl = app.Configuration["Swagger:BaseUrl"];
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                options.PreSerializeFilters.Add((swaggerDoc, _) =>
                {
                    swaggerDoc.Servers =
                    [
                        new OpenApiServer { Url = baseUrl }
                    ];
                });
            }
        });

            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Auth API v1");
            options.RoutePrefix = string.Empty; // Swagger UI served at "/"
            });

        // Middleware order:
        // 1. exception handler (catches everything below)
        // 2. request logger (records final status code)
        app.UseMiddleware<GlobalExceptionHandlingMiddleware>();
        app.UseMiddleware<RequestLoggingMiddleware>();

        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }
}
