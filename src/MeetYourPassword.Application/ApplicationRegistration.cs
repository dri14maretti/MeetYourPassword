using MeetYourPassword.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MeetYourPassword.Application;

public static class ApplicationRegistration
{
    public static IServiceCollection AddVaultApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordVaultService, PasswordVaultService>();
        return services;
    }
}
