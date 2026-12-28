using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;
using SignalRPlayground.Application.Abstractions;

namespace SignalRPlayground.Api.Endpoints;

/// <summary>Name and password in, token out. The client sends that token with everything it does next.</summary>
public static class LoginEndpoint
{
    public record LoginRequest(string? Name, string? Password);

    public static IResult Handle(LoginRequest request, IUserDirectory users)
    {
        if (request.Name is null || request.Password is null || !users.CheckPassword(request.Name, request.Password))
            return Results.Unauthorized();

        // NameIdentifier is the claim SignalR uses for Context.UserIdentifier and Clients.User(...).
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, request.Name)],
            BearerTokenDefaults.AuthenticationScheme);

        return Results.SignIn(new ClaimsPrincipal(identity), authenticationScheme: BearerTokenDefaults.AuthenticationScheme);
    }
}
