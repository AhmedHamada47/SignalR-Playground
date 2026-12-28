using Microsoft.AspNetCore.Authentication.BearerToken;

namespace SignalRPlayground.Api;

public static class HubTokenSetup
{
    public const string HubPath = "/hub";

    public static void AddTokenLogin(this IServiceCollection services)
    {
        services
            .AddAuthentication(BearerTokenDefaults.AuthenticationScheme)
            .AddBearerToken(options =>
            {
                options.BearerTokenExpiration = TimeSpan.FromHours(1);

                // A browser cannot add an Authorization header to a WebSocket, so the SignalR client
                // puts the token in the URL. Accept it there for the hub ONLY. JWT uses the same event.
                options.Events.OnMessageReceived = context =>
                {
                    if (context.Request.Path.StartsWithSegments(HubPath)
                        && context.Request.Query["access_token"] is { Count: > 0 } token)
                        context.Token = token;

                    return Task.CompletedTask;
                };
            });

        services.AddAuthorization();
    }
}
