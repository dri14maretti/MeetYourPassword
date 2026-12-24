using MeetYourPassword.Application.Abstractions;
using MeetYourPassword.Infrastructure.Persistence;
using MeetYourPassword.Infrastructure.Security;
using Microsoft.Extensions.DependencyInjection;

namespace MeetYourPassword.Infrastructure;

public static class InfrastructureRegistration
{
    public static IServiceCollection AddVaultInfrastructure(this IServiceCollection services, string vaultFilePath)
    {
        services.AddSingleton(new VaultDatabase(vaultFilePath));
        services.AddSingleton<IPasswordEntryRepository, SqlitePasswordEntryRepository>();
        services.AddSingleton<IFolderRepository, SqliteFolderRepository>();
        services.AddSingleton<ITipRepository, SqliteTipRepository>();
        services.AddSingleton<ISecretCipher, Argon2AesGcmSecretCipher>();
        return services;
    }
}
