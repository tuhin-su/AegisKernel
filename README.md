# AegisKernel

A powerful WebSocket-based server framework in C# with auto-loading packages, adapters, guards, and dynamic method invocation.

## Features

- 🚀 **WebSocket Server** - Listens on `/ws` endpoint, returns 404 for all other routes
- 🔄 **Auto-loading** - Automatically loads Packages, Adapters, and Guards on startup
- 🛡️ **Guard System** - Attribute-based validation before method execution (e.g., `[Auth]`, `[RateLimit]`)
- 📦 **Package System** - Isolated class files that extend BasePackage
- 🔌 **Adapter System** - Helper classes for DB, mail, etc. that extend BaseAdapter
- 💬 **Rich Messaging API** - Multiple ways to send messages to clients
- ⚙️ **Configuration** - Centralized config via `appsettings.json`
- 🧵 **Thread-Isolated** - Each request executes in its own isolated task

## Quick Start

### 1. Build and Run

```bash
cd /workplace/AegisKernel
dotnet restore
dotnet build
dotnet run
```

The server will start on `http://localhost:5000`

## 📚 Documentation

**New to AegisKernel?** Check out the comprehensive guides:

- **[📖 Documentation Index](docs/README.md)** - Start here for an overview
- **[📦 Creating Packages](docs/creating-packages.md)** - Build your application logic
  - All built-in messaging functions (Send, SendTo, SendGroup, etc.)
  - Using guards and adapters
  - Complete code examples
- **[🔌 Creating Adapters](docs/creating-adapters.md)** - Add reusable services
  - Database, email, cache, third-party APIs
  - Configuration management
  - Lifecycle methods (Initialize, Dispose)
- **[🛡️ Creating Guards](docs/creating-guards.md)** - Implement security
  - Authentication and authorization
  - Rate limiting and validation
  - Multiple guard examples

### 2. Connect from Client

```javascript
const ws = new WebSocket('ws://localhost:5000/ws');

ws.onopen = () => {
    // First, set your user ID
    ws.send(JSON.stringify({
        exec: "core.setUserId",
        args: ["user123"]
    }));
};

ws.onmessage = (event) => {
    const response = JSON.parse(event.data);
    console.log(response);
};

// Call a package method
ws.send(JSON.stringify({
    exec: "User.UserPackage.GetProfile",
    args: []
}));
```

## Architecture

### Client Protocol

**Request Format:**
```json
{
    "exec": "PackageNamespace.ClassName.MethodName",
    "args": [arg1, arg2, ...]
}
```

**Success Response:**
```json
{
    "success": true,
    "data": { ... }
}
```

**Error Response:**
```json
{
    "success": false,
    "error": "Error message"
}
```

### Messaging Functions

All messaging functions are available in your Package classes:

```csharp
// Send to current connection
await Send(data);

// Send to specific user
await SendTo("userId", data);

// Send to group of users
await SendGroup(new[] { "user1", "user2" }, data);

// Send to all except specific group
await SendExemptGroup(new[] { "user1", "user2" }, data);

// Send to all except current user
await SendExemptMe(data);
```

## Creating Components

AegisKernel uses auto-loading for all components. Just create files in the right folders and restart!

### Quick Reference

**📦 Packages** - Your application logic  
**Location:** `Packages/` folder | **Extends:** `BasePackage`

```csharp
public class ChatPackage : BasePackage
{
    [Auth]
    public async Task<object> SendMessage(string message)
    {
        await SendExemptMe(new { from = Context.UserId, message });
        return new { success = true };
    }
}
```

**🔌 Adapters** - Reusable services (DB, mail, cache)  
**Location:** `Adapters/` folder | **Extends:** `BaseAdapter`

```csharp
public class MailAdapter : BaseAdapter
{
    public override async Task Initialize()
    {
        var host = Config<string>("Mail:SmtpHost");
        // Setup mail client
    }
    
    public async Task SendEmail(string to, string subject, string body)
    {
        // Send email
    }
}
```

**🛡️ Guards** - Validation & authorization  
**Location:** `Guards/` folder | **Extends:** `BaseGuard`

```csharp
public class AdminOnly : BaseGuard
{
    public AdminOnly()
    {
        ErrorMessage = "Admin access required";
    }
    
    public override Task<bool> Execute(ConnectionContext context, AegisCore core)
    {
        return Task.FromResult(context.UserId?.StartsWith("admin_") ?? false);
    }
}
```

### 📖 Detailed Guides

For complete documentation with all built-in functions, examples, and best practices:

- **[Creating Packages Guide](docs/creating-packages.md)** - All messaging functions, guards, adapters
- **[Creating Adapters Guide](docs/creating-adapters.md)** - Configuration, lifecycle, examples
- **[Creating Guards Guide](docs/creating-guards.md)** - Auth, rate limiting, custom validation

## Configuration

Edit `appsettings.json` to configure your application:

```json
{
  "Server": {
    "Host": "localhost",
    "Port": 5000,
    "WebSocketPath": "/ws"
  },
  "Database": {
    "ConnectionString": "Host=localhost;Database=mydb;..."
  },
  "Mail": {
    "SmtpHost": "smtp.gmail.com",
    "SmtpPort": 587
  }
}
```

Access config in your code:
```csharp
var dbConnection = Core.Config<string>("Database:ConnectionString");
```

## Project Structure

```
AegisKernel/
├── Core/
│   ├── AegisCore.cs           # Main core class
│   ├── WebSocketHandler.cs    # WebSocket lifecycle handler
│   ├── ConnectionContext.cs   # Connection tracking
│   ├── BasePackage.cs         # Base class for packages
│   ├── BaseAdapter.cs         # Base class for adapters
│   └── BaseGuard.cs           # Base class for guards
├── Packages/
│   └── User/
│       └── UserPackage.cs     # Example package
├── Adapters/
│   └── Database/
│       └── PgsqlAdapter.cs    # PostgreSQL adapter
├── Guards/
│   ├── Auth.cs                # Authentication guard
│   └── RateLimit.cs           # Rate limiting guard
├── Program.cs                 # Entry point
├── appsettings.json          # Configuration
└── AegisKernel.csproj        # Project file
```

## Built-in Examples

### UserPackage

The framework includes a complete example package with authentication and messaging:

```javascript
// Get user profile (requires auth)
ws.send(JSON.stringify({
    exec: "User.UserPackage.GetProfile",
    args: []
}));

// Send private message
ws.send(JSON.stringify({
    exec: "User.UserPackage.SendPrivateMessage",
    args: ["user456", "Hello!"]
}));

// Broadcast to all
ws.send(JSON.stringify({
    exec: "User.UserPackage.BroadcastMessage",
    args: ["Important announcement!"]
}));

// Notify group
ws.send(JSON.stringify({
    exec: "User.UserPackage.NotifyGroup",
    args: [["user1", "user2", "user3"], "Team update!"]
}));
```

## How It Works

1. **Server Startup**: Core auto-loads all Packages, Adapters, and Guards via reflection
2. **Client Connection**: Client connects to `/ws` endpoint
3. **Authentication**: Client sends `core.setUserId` to authenticate
4. **Method Calls**: Client sends method invocation requests
5. **Guard Validation**: Guards are checked before method execution
6. **Execution**: Method runs in isolated task with access to Core and Context
7. **Response**: Result is sent back to client in JSON format
8. **Auto-cleanup**: Disconnected clients are automatically removed

## License

MIT
