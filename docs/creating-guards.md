# Creating Guards

Guards are attributes you attach to package methods to add validation, authorization, rate limiting, and other pre-execution checks.

## Overview

- **Location:** `Guards/` folder
- **Base Class:** `BaseGuard` (extends `Attribute`)
- **Auto-loaded:** Yes (automatically discovered on server startup)
- **Namespace Pattern:** `AegisKernel.Guards`
- **Usage:** Applied as attributes to package methods

## Quick Start

### 1. Create a Guard File

Create a new C# file in the `Guards/` folder.

**Example:** `Guards/AdminOnly.cs`

```csharp
using AegisKernel.Core;

namespace AegisKernel.Guards;

public class AdminOnly : BaseGuard
{
    public AdminOnly()
    {
        ErrorMessage = "Admin access required";
    }

    public override Task<bool> Execute(ConnectionContext context, AegisCore core)
    {
        // Check if user is admin
        var isAdmin = context.UserId?.StartsWith("admin_") ?? false;
        return Task.FromResult(isAdmin);
    }
}
```

### 2. Use on Package Methods

```csharp
using AegisKernel.Guards;

public class UserPackage : BasePackage
{
    [AdminOnly]
    public async Task<object> DeleteUser(string userId)
    {
        // Only admins can execute this
        return new { success = true };
    }

    [Auth]
    [AdminOnly]
    public async Task<object> ViewAdminPanel()
    {
        // Requires both authentication AND admin role
        return new { data = "sensitive admin data" };
    }
}
```

## Built-in Properties

### `ErrorMessage` (string)

The error message returned to the client if validation fails.

```csharp
protected string ErrorMessage { get; protected set; }
```

**Usage:**
```csharp
public class CustomGuard : BaseGuard
{
    public CustomGuard()
    {
        ErrorMessage = "This is the default error message";
    }

    public override Task<bool> Execute(ConnectionContext context, AegisCore core)
    {
        if (someCondition)
        {
            // Can dynamically change error message
            ErrorMessage = "Specific error: you don't have X permission";
            return Task.FromResult(false);
        }
        return Task.FromResult(true);
    }
}
```

## Built-in Methods

### `Execute(ConnectionContext context, AegisCore core)`

The validation logic. Return `true` to allow, `false` to block.

```csharp
public abstract Task<bool> Execute(ConnectionContext context, AegisCore core);
```

**Parameters:**
- `context` - Information about the current connection
- `core` - Access to the core system

**Return:**
- `true` - Allow method execution
- `false` - Block execution and return `ErrorMessage` to client

## ConnectionContext Properties

Available in the `Execute` method:

```csharp
public override Task<bool> Execute(ConnectionContext context, AegisCore core)
{
    // User ID (null if not set)
    var userId = context.UserId;

    // Authentication status
    var isAuthenticated = context.IsAuthenticated;

    // Connection ID
    var connectionId = context.ConnectionId;

    // When connected
    var connectedAt = context.ConnectedAt;

    // Custom metadata
    var customData = context.Metadata["someKey"];

    // WebSocket instance
    var ws = context.WebSocket;

    // Your validation logic
    return Task.FromResult(true);
}
```

## AegisCore Methods

Available in the `Execute` method:

```csharp
public override Task<bool> Execute(ConnectionContext context, AegisCore core)
{
    // Get configuration
    var maxAttempts = core.Config<int>("Security:MaxLoginAttempts");

    // Get an adapter
    var db = core.GetAdapter<PgsqlAdapter>();

    // Get connection by user ID
    var userConnection = core.GetConnectionByUserId("some_user_id");

    return Task.FromResult(true);
}
```

## Example Guards

### Authentication Guard

**File:** `Guards/Auth.cs`

```csharp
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
```

**Usage:**
```csharp
[Auth]
public async Task<object> GetProfile() { ... }
```

---

### Rate Limiting Guard

**File:** `Guards/RateLimit.cs`

```csharp
using AegisKernel.Core;

namespace AegisKernel.Guards;

public class RateLimit : BaseGuard
{
    private static readonly Dictionary<string, List<DateTime>> _requests = new();
    private readonly int _maxRequests;
    private readonly TimeSpan _timeWindow;

    public RateLimit(int maxRequests = 10, int windowSeconds = 60)
    {
        _maxRequests = maxRequests;
        _timeWindow = TimeSpan.FromSeconds(windowSeconds);
        ErrorMessage = $"Rate limit exceeded. Maximum {maxRequests} requests per {windowSeconds} seconds.";
    }

    public override Task<bool> Execute(ConnectionContext context, AegisCore core)
    {
        var key = context.UserId ?? context.ConnectionId;
        var now = DateTime.UtcNow;

        lock (_requests)
        {
            if (!_requests.ContainsKey(key))
            {
                _requests[key] = new List<DateTime>();
            }

            var userRequests = _requests[key];
            
            // Remove old requests outside the time window
            userRequests.RemoveAll(time => now - time > _timeWindow);

            // Check if limit exceeded
            if (userRequests.Count >= _maxRequests)
            {
                return Task.FromResult(false);
            }

            // Add current request
            userRequests.Add(now);
        }

        return Task.FromResult(true);
    }
}
```

**Usage:**
```csharp
[RateLimit(5, 60)]  // Max 5 calls per 60 seconds
public async Task<object> ExpensiveOperation() { ... }

[RateLimit(10, 30)]  // Max 10 calls per 30 seconds
public async Task<object> ModerateOperation() { ... }
```

---

### Role-Based Access Guard

**File:** `Guards/RequireRole.cs`

```csharp
using AegisKernel.Core;

namespace AegisKernel.Guards;

public class RequireRole : BaseGuard
{
    private readonly string _requiredRole;

    public RequireRole(string role)
    {
        _requiredRole = role;
        ErrorMessage = $"Requires role: {role}";
    }

    public override async Task<bool> Execute(ConnectionContext context, AegisCore core)
    {
        if (string.IsNullOrEmpty(context.UserId))
        {
            ErrorMessage = "Authentication required";
            return false;
        }

        // Get user role from database
        var db = core.GetAdapter<PgsqlAdapter>();
        if (db != null)
        {
            var userRole = await db.QuerySingle<string>(
                "SELECT role FROM users WHERE user_id = @userId",
                new { userId = context.UserId }
            );

            if (userRole == _requiredRole)
            {
                return true;
            }
        }

        ErrorMessage = $"Access denied. Required role: {_requiredRole}";
        return false;
    }
}
```

**Usage:**
```csharp
[Auth]
[RequireRole("admin")]
public async Task<object> AdminFunction() { ... }

[Auth]
[RequireRole("moderator")]
public async Task<object> ModeratorFunction() { ... }
```

---

### IP Whitelist Guard

**File:** `Guards/IpWhitelist.cs`

```csharp
using AegisKernel.Core;

namespace AegisKernel.Guards;

public class IpWhitelist : BaseGuard
{
    private readonly HashSet<string> _allowedIps;

    public IpWhitelist(params string[] allowedIps)
    {
        _allowedIps = new HashSet<string>(allowedIps);
        ErrorMessage = "Access denied from your IP address";
    }

    public override Task<bool> Execute(ConnectionContext context, AegisCore core)
    {
        // Get IP from metadata (you'd need to add this when accepting connection)
        if (context.Metadata.TryGetValue("ip_address", out var ipObj) && ipObj is string ip)
        {
            if (_allowedIps.Contains(ip))
            {
                return Task.FromResult(true);
            }
        }

        return Task.FromResult(false);
    }
}
```

**Usage:**
```csharp
[IpWhitelist("192.168.1.1", "10.0.0.1")]
public async Task<object> RestrictedFunction() { ... }
```

---

### Time-Based Access Guard

**File:** `Guards/BusinessHoursOnly.cs`

```csharp
using AegisKernel.Core;

namespace AegisKernel.Guards;

public class BusinessHoursOnly : BaseGuard
{
    private readonly int _startHour;
    private readonly int _endHour;

    public BusinessHoursOnly(int startHour = 9, int endHour = 17)
    {
        _startHour = startHour;
        _endHour = endHour;
        ErrorMessage = $"This function is only available during business hours ({startHour}:00 - {endHour}:00)";
    }

    public override Task<bool> Execute(ConnectionContext context, AegisCore core)
    {
        var currentHour = DateTime.UtcNow.Hour;
        var isBusinessHours = currentHour >= _startHour && currentHour < _endHour;
        return Task.FromResult(isBusinessHours);
    }
}
```

**Usage:**
```csharp
[BusinessHoursOnly(9, 18)]  // 9 AM to 6 PM
public async Task<object> SupportRequest() { ... }
```

## Guard Constructor Parameters

Guards can accept parameters for configuration:

```csharp
public class CustomGuard : BaseGuard
{
    private readonly string _param1;
    private readonly int _param2;

    public CustomGuard(string param1, int param2)
    {
        _param1 = param1;
        _param2 = param2;
        ErrorMessage = "Validation failed";
    }

    public override Task<bool> Execute(ConnectionContext context, AegisCore core)
    {
        // Use _param1 and _param2 in validation
        return Task.FromResult(true);
    }
}
```

**Usage:**
```csharp
[CustomGuard("value", 42)]
public async Task<object> MyMethod() { ... }
```

## Multiple Guards

Stack multiple guards on a method. They execute in order:

```csharp
[Auth]                      // First: Check authentication
[RequireRole("admin")]      // Second: Check role
[RateLimit(5, 60)]         // Third: Check rate limit
[IpWhitelist("10.0.0.1")]  // Fourth: Check IP
public async Task<object> SuperSecureMethod()
{
    // All guards must pass
    return new { success = true };
}
```

## Async Guards

Guards can be async if you need to call databases or external services:

```csharp
public override async Task<bool> Execute(ConnectionContext context, AegisCore core)
{
    var db = core.GetAdapter<PgsqlAdapter>();
    if (db != null)
    {
        var isAllowed = await db.QuerySingle<bool>(
            "SELECT is_allowed FROM permissions WHERE user_id = @userId",
            new { userId = context.UserId }
        );
        return isAllowed;
    }
    return false;
}
```

## Tips

1. **Fail Fast:** Return `false` as soon as you know validation failed
2. **Clear Messages:** Set descriptive `ErrorMessage` values
3. **Thread Safety:** Use locks if maintaining shared state
4. **Performance:** Keep guards lightweight—they run on every call
5. **Order Matters:** Put cheaper checks first (e.g., Auth before database checks)

## Troubleshooting

**Guard not loading?**
- Check namespace is `AegisKernel.Guards`
- Ensure class extends `BaseGuard`
- Class must be `public`
- Restart server

**Guard not blocking?**
- Verify you're returning `false` when validation fails
- Check guard is applied to method: `[YourGuard]`
- Ensure guard is before method, not after

**Error message not showing?**
- Set `ErrorMessage` in constructor or before returning `false`
- Client receives: `{ "success": false, "error": "Your error message" }`
