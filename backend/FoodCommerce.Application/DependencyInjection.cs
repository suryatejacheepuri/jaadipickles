using FluentValidation;
using FoodCommerce.Application.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace FoodCommerce.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
