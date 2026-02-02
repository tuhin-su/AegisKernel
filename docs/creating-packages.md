# Creating Packages

Packages are the core of your application logic. They contain methods that clients can call via WebSocket.

## Overview

- **Location:** `Packages/` folder
- **Base Class:** `BasePackage`
- **Auto-loaded:** Yes (automatically discovered on server startup)
- **Namespace Pattern:** `AegisKernel.Packages.{FolderName}`

## Quick Start

### 1. Create a Package File

Create a new C# file in the `Packages/` folder. You can organize packages in subfolders.

**Example:** `Packages/Chat/ChatPackage.cs`

```csharp
using AegisKernel.Core;
using AegisKernel.Guards;

namespace AegisKernel.Packages.Chat;

public class ChatPackage : BasePackage
{
    // Your methods here
}
```

### 2. Add Methods

Any **public async Task<object>** method can be called by clients.

```csharp
public async Task<object> SendMessage(string message)
{
    await SendExemptMe(new { 
        from = Context.UserId, 
        message,
        timestamp = DateTime.UtcNow 
    });
    
    return new { success = true };
}
```

### 3. Client Calls It

```javascript
ws.send(JSON.stringify({
    exec: "Chat.ChatPackage.SendMessage",
    args: ["Hello everyone!"]
}));
```

## Built-in Properties

### `Core` (AegisCore)

Access to the core system.

```csharp
// Get configuration
var dbConnection = Core.Config<string>("Database:ConnectionString");

// Get an adapter
var dbAdapter = Core.GetAdapter<PgsqlAdapter>();

// Check active connections
// (via Core's internal methods)
```

### `Context` (ConnectionContext)

Information about the current WebSocket connection.

```csharp
// Get current user ID
var userId = Context.UserId;

// Check if authenticated
var isAuth = Context.IsAuthenticated;

// Get connection ID
var connId = Context.ConnectionId;

// Connection time
var connectedAt = Context.ConnectedAt;

// Access WebSocket directly
var ws = Context.WebSocket;

// Custom metadata storage
Context.Metadata["lastActivity"] = DateTime.UtcNow;
var data = Context.Metadata["someKey"];
```

## Built-in Messaging Functions

### `Send(object data)`

Send a message to the **current connection** (the client who called this method).

```csharp
protected async Task Send(object data)
```

**Example:**
```csharp
public async Task<object> GetStatus()
{
    await Send(new { 
        status = "online", 
        users = 42 
    });
    return new { success = true };
}
```

---

### `SendTo(string userId, object data)`

Send a message to a **specific user** by their user ID.

```csharp
protected async Task SendTo(string userId, object data)
```

**Example:**
```csharp
public async Task<object> SendPrivateMessage(string toUserId, string message)
{
    await SendTo(toUserId, new {
        type = "private_message",
        from = Context.UserId,
        message
    });
    
    return new { success = true };
}
```

---

### `SendGroup(string[] userIds, object data)`

Send a message to a **group of users**.

```csharp
protected async Task SendGroup(string[] userIds, object data)
```

**Example:**
```csharp
public async Task<object> NotifyTeam(string[] teamMembers, string notification)
{
    await SendGroup(teamMembers, new {
        type = "team_notification",
        from = Context.UserId,
        message = notification
    });
    
    return new { success = true };
}
```

---

### `SendExemptGroup(string[] userIds, object data)`

Send to **all connected users EXCEPT** the specified group.

```csharp
protected async Task SendExemptGroup(string[] userIds, object data)
```

**Example:**
```csharp
public async Task<object> BroadcastToPublic(string[] adminIds, string announcement)
{
    // Send to everyone except admins
    await SendExemptGroup(adminIds, new {
        type = "public_announcement",
        message = announcement
    });
    
    return new { success = true };
}
```

---

### `SendExemptMe(object data)`

Send to **all connected users EXCEPT** the current user.

```csharp
protected async Task SendExemptMe(object data)
```

**Example:**
```csharp
public async Task<object> BroadcastStatus(string status)
{
    // Notify everyone else about your status
    await SendExemptMe(new {
        userId = Context.UserId,
        status
    });
    
    return new { success = true };
}
```

---

## Using Guards

Protect methods with guard attributes:

```csharp
using AegisKernel.Guards;

[Auth]  // Requires authentication
public async Task<object> GetProfile()
{
    return new { userId = Context.UserId };
}

[Auth]
[RateLimit(10, 60)]  // Max 10 calls per 60 seconds
public async Task<object> UpdateProfile(string name)
{
    // Update logic
    return new { success = true };
}
```

## Method Signatures

### Supported Patterns

✅ **Async with return value:**
```csharp
public async Task<object> MethodName(string arg1, int arg2)
{
    // Do work
    return new { result = "data" };
}
```

✅ **Async without work:**
```csharp
public async Task<object> MethodName()
{
    await Task.CompletedTask;
    return new { success = true };
}
```

❌ **NOT supported:**
- Synchronous methods: `public object MethodName()`
- Non-object return: `public async Task<string> MethodName()`
- Non-public methods: `private async Task<object> MethodName()`

### Parameter Types

Arguments are automatically deserialized from JSON:

```csharp
public async Task<object> ComplexMethod(
    string text,           // From JSON string
    int number,            // From JSON number
    bool flag,             // From JSON boolean
    string[] items,        // From JSON array
    CustomObject data      // From JSON object
)
{
    // All parameters automatically converted
}
```

## Accessing Adapters

Use adapters for database, mail, cache, etc:

```csharp
public async Task<object> SaveUser(string name, string email)
{
    var db = Core.GetAdapter<PgsqlAdapter>();
    
    if (db != null)
    {
        await db.Execute(
            "INSERT INTO users (name, email) VALUES (@name, @email)",
            new { name, email }
        );
    }
    
    return new { success = true };
}
```

## Complete Example

**File:** `Packages/Chat/ChatPackage.cs`

```csharp
using AegisKernel.Core;
using AegisKernel.Guards;

namespace AegisKernel.Packages.Chat;

public class ChatPackage : BasePackage
{
    // Public method - no authentication required
    public async Task<object> GetOnlineCount()
    {
        // In production, you'd count from Core
        return new { count = 42 };
    }

    // Requires authentication
    [Auth]
    public async Task<object> SendMessage(string roomId, string message)
    {
        // Broadcast to everyone except sender
        await SendExemptMe(new {
            type = "chat_message",
            roomId,
            from = Context.UserId,
            message,
            timestamp = DateTime.UtcNow
        });

        // Save to database
        var db = Core.GetAdapter<PgsqlAdapter>();
        if (db != null)
        {
            await db.Execute(
                "INSERT INTO messages (room_id, user_id, message) VALUES (@roomId, @userId, @message)",
                new { roomId, userId = Context.UserId, message }
            );
        }

        return new { success = true, messageId = Guid.NewGuid() };
    }

    [Auth]
    [RateLimit(5, 10)]  // Max 5 calls per 10 seconds
    public async Task<object> SendPrivateMessage(string toUserId, string message)
    {
        await SendTo(toUserId, new {
            type = "private_message",
            from = Context.UserId,
            message,
            timestamp = DateTime.UtcNow
        });

        return new { success = true };
    }

    [Auth]
    public async Task<object> NotifyAdmins(string alert)
    {
        // Get admin user IDs (from DB in production)
        var adminIds = new[] { "admin_1", "admin_2" };

        await SendGroup(adminIds, new {
            type = "admin_alert",
            from = Context.UserId,
            alert,
            timestamp = DateTime.UtcNow
        });

        return new { success = true };
    }
}
```

## Tips

1. **Return Values:** Always return an object. Use anonymous objects for simplicity.
2. **Error Handling:** Throw exceptions for errors—they'll be caught and sent to client as error responses.
3. **Async:** Always use `async Task<object>` even if you don't await anything.
4. **Naming:** Use clear, descriptive method names. They become part of your API.
5. **Guards:** Apply guards in order from most to least restrictive.

## Troubleshooting

**Package not loading?**
- Check namespace matches folder structure
- Ensure class extends `BasePackage`
- Class must be `public`
- Restart server to reload

**Method not callable?**
- Must be `public`
- Must return `Task<object>`
- Check `exec` format: `"Namespace.ClassName.MethodName"`
