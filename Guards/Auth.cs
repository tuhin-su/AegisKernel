using AegisKernel.Core;
using AegisKernel.Adapters.Auth;

namespace AegisKernel.Guards;

public class Auth : BaseGuard
{
    public Auth()
    {
        ErrorMessage = "Authentication required. Please login first.";
    }

    public override Task<bool> Execute(ConnectionContext context, AegisCore core)
    {
        // If connection is already authenticated, allow access
        if (context.IsAuthenticated && !string.IsNullOrEmpty(context.UserId))
        {
            return Task.FromResult(true);
        }

        // Check if JWT token is provided in metadata
        if (context.Metadata.TryGetValue("jwt_token", out var tokenObj) && tokenObj is string token)
        {
            var jwtAdapter = core.GetAdapter<JwtAdapter>();
            if (jwtAdapter != null)
            {
                var userId = jwtAdapter.GetUserIdFromToken(token);
                if (!string.IsNullOrEmpty(userId))
                {
                    // Authenticate the connection
                    context.UserId = userId;
                    context.IsAuthenticated = true;
                    core.SetUserId(context.ConnectionId, userId);
                    return Task.FromResult(true);
                }
            }
        }

        return Task.FromResult(false);
    }
}
