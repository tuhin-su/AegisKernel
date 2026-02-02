using AegisKernel.Core;
using AegisKernel.Guards;
using AegisKernel.Adapters.Auth;

namespace AegisKernel.Packages.User;

public class UserPackage : BasePackage
{
    // Login method - no guard needed, returns JWT token
    public async Task<object> Login(string username, string password)
    {
        // TODO: Validate credentials against database
        // For demo purposes, accepting any non-empty credentials
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            throw new Exception("Username and password are required");
        }

        // Simulate credential validation
        // In production, verify against database
        if (password.Length < 4)
        {
            throw new Exception("Invalid credentials");
        }

        var jwtAdapter = Core.GetAdapter<JwtAdapter>();
        if (jwtAdapter == null)
        {
            throw new Exception("JWT adapter not available");
        }

        // Generate user ID (in production, get from database)
        var userId = $"user_{username}";

        // Generate JWT token
        var additionalClaims = new Dictionary<string, string>
        {
            { "username", username },
            { "role", "user" }
        };
        var token = jwtAdapter.GenerateToken(userId, additionalClaims);

        // Authenticate the connection
        Context.UserId = userId;
        Context.IsAuthenticated = true;
        Core.SetUserId(Context.ConnectionId, userId);

        await Task.CompletedTask;

        return new
        {
            success = true,
            token,
            userId,
            username,
            message = "Logged in successfully. Connection is now authenticated."
        };
    }

    [Auth]
    public async Task<object> GetProfile()
    {
        // Example: Get user profile
        return new
        {
            userId = Context.UserId,
            username = "john_doe",
            email = "john@example.com",
            connectedAt = Context.ConnectedAt
        };
    }

    [Auth]
    public async Task<object> UpdateProfile(string username, string email)
    {
        // Example: Update user profile
        await Task.Delay(100); // Simulate DB operation

        return new
        {
            success = true,
            message = "Profile updated successfully",
            data = new { username, email }
        };
    }

    public async Task<object> BroadcastMessage(string message)
    {
        // Example: Broadcast to all except current user
        await SendExemptMe(new
        {
            type = "broadcast",
            from = Context.UserId,
            message
        });

        return new { success = true, message = "Message broadcasted" };
    }

    [Auth]
    public async Task<object> SendPrivateMessage(string toUserId, string message)
    {
        // Example: Send to specific user
        await SendTo(toUserId, new
        {
            type = "private_message",
            from = Context.UserId,
            message
        });

        return new { success = true, message = "Message sent" };
    }

    [Auth]
    public async Task<object> NotifyGroup(string[] userIds, string message)
    {
        // Example: Notify a group of users
        await SendGroup(userIds, new
        {
            type = "group_notification",
            from = Context.UserId,
            message
        });

        return new { success = true, message = $"Notified {userIds.Length} users" };
    }
}
