using AegisKernel.Core;
using AegisKernel.Guards;

namespace AegisKernel.Packages.User;

public class UserPackage : BasePackage
{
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
