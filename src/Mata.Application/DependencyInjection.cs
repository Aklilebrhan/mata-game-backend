using Mata.Application.Accounts;
using Mata.Application.Analytics;
using Mata.Application.Avatars;
using Mata.Application.Community;
using Mata.Application.Economy;
using Mata.Application.Moderation;
using Mata.Application.Notifications;
using Mata.Application.Profiles;
using Mata.Application.Sessions;
using Mata.Application.Social;
using Mata.Application.World;
using Mata.Application.WorldState;
using Mata.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace Mata.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddMataApplication(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();

        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IAvatarService, AvatarService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<IPlayerStateService, PlayerStateService>();
        services.AddScoped<ISocialService, SocialService>();
        services.AddScoped<ICommunityService, CommunityService>();
        services.AddScoped<IWorldNpcService, WorldNpcService>();
        services.AddScoped<IEconomyService, EconomyService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IModerationService, ModerationService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();

        return services;
    }
}
