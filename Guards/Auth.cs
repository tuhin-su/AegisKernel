using AegisKernel.Core;

namespace AegisKernel.Guards;

public class Auth : BaseGuard
{
    public Auth()
    {
        ErrorMessage = "Authentication required. Please set user ID first.";
    }

    public override Task<bool> Execute(ConnectionContext context, AegisCore core)
    {
        // Check if user is authenticated (has a user ID set)
        var isAuthenticated = !string.IsNullOrEmpty(context.UserId);
        return Task.FromResult(isAuthenticated);
    }
}
