using Auth.Business.Implementations;
using Auth.Business.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Auth.Business;

public static class Startup
{
    /// <summary>
    /// Composes the layer below (Repository, which cascades to Utilities) and
    /// registers Business services.
    /// </summary>
    public static IServiceCollection Register(IServiceCollection services, IConfiguration configuration)
    {
        // Cascade — Business directly references Repository only
        Auth.Repository.Startup.Register(services, configuration);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        return services;
    }
}
