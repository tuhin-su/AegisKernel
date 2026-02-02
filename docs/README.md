# AegisKernel Documentation

Welcome to the AegisKernel documentation! This guide will help you build real-time WebSocket applications with auto-loading components, JWT authentication, and powerful messaging capabilities.

## Table of Contents

### Getting Started
- [Quick Start](#quick-start)
- [Project Structure](#project-structure)
- [Configuration](#configuration)

### Component Guides
- **[Creating Packages](creating-packages.md)** - Build your application logic with auto-loading packages
- **[Creating Adapters](creating-adapters.md)** - Add reusable services like database, email, cache
- **[Creating Guards](creating-guards.md)** - Implement authentication, authorization, and validation

### Core Concepts
- [WebSocket Protocol](#websocket-protocol)
- [Authentication Flow](#authentication-flow)
- [Messaging System](#messaging-system)

## Quick Start

### 1. Build and Run

```bash
cd /workplace/AegisKernel
dotnet restore
dotnet build
dotnet run
```

Server starts on `http://localhost:5000`  
WebSocket endpoint: `ws://localhost:5000/ws`

### 2. Test with HTML Client

Open `test-client.html` in your browser for a ready-to-use test interface.

### 3. Connect from JavaScript

```javascript
const ws = new WebSocket('ws://localhost:5000/ws');

ws.onopen = () => {
    // Login to get JWT token
    ws.send(JSON.stringify({
        exec: "User.UserPackage.Login",
        args: ["testuser", "password123"]
    }));
};

ws.onmessage = (event) => {
    const response = JSON.parse(event.data);
    console.log(response);
    
    // After login, call protected methods
    if (response.data && response.data.token) {
        ws.send(JSON.stringify({
            exec: "User.UserPackage.GetProfile",
            args: []
        }));
    }
};
```

## Project Structure

```
AegisKernel/
├── Core/                   # Core framework (don't modify)
│   ├── AegisCore.cs
│   ├── WebSocketHandler.cs
│   ├── BasePackage.cs
│   ├── BaseAdapter.cs
│   └── BaseGuard.cs
├── Packages/               # Your application logic
│   └── User/
│       └── UserPackage.cs
├── Adapters/              # Reusable services
│   ├── Auth/
│   │   └── JwtAdapter.cs
│   └── Database/
│       └── PgsqlAdapter.cs
├── Guards/                # Validation & authorization
│   ├── Auth.cs
│   └── RateLimit.cs
├── docs/                  # Documentation
├── appsettings.json      # Configuration
└── test-client.html      # Test interface
```

## Configuration

Edit `appsettings.json` to configure your application:

```json
{
  "Server": {
    "Host": "localhost",
    "Port": 5000
  },
  "Jwt": {
    "Secret": "your-secret-key-min-32-characters-long",
    "Issuer": "AegisKernel",
    "Audience": "AegisKernelClients",
    "ExpiryMinutes": 1440
  },
  "Database": {
    "ConnectionString": "Host=localhost;Database=mydb;..."
  }
}
```

Access in code:
```csharp
var port = Core.Config<int>("Server:Port");
var secret = Core.Config<string>("Jwt:Secret");
```

## WebSocket Protocol

### Request Format

```json
{
  "exec": "Namespace.ClassName.MethodName",
  "args": ["arg1", "arg2"],
  "token": "optional.jwt.token"
}
```

### Success Response

```json
{
  "success": true,
  "data": { ... }
}
```

### Error Response

```json
{
  "success": false,
  "error": "Error message"
}
```

## Authentication Flow

### 1. Login

```javascript
ws.send(JSON.stringify({
    exec: "User.UserPackage.Login",
    args: ["username", "password"]
}));
```

**Response:**
```json
{
  "success": true,
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIs...",
    "userId": "user_username",
    "message": "Logged in successfully"
  }
}
```

### 2. Use Protected Methods

After login, the connection is authenticated. No need to send JWT again:

```javascript
// This works! Connection is authenticated
ws.send(JSON.stringify({
    exec: "User.UserPackage.GetProfile",
    args: []
}));
```

## Messaging System

Send messages to users from your package methods:

```csharp
public class ChatPackage : BasePackage
{
    // Send to current user
    await Send(new { message = "Hello" });

    // Send to specific user
    await SendTo("user123", new { message = "Private msg" });

    // Send to group
    await SendGroup(new[] { "user1", "user2" }, new { message = "Group msg" });

    // Send to all except group
    await SendExemptGroup(new[] { "admin1" }, new { message = "Public announcement" });

    // Send to all except current user
    await SendExemptMe(new { message = "Someone joined" });
}
```

## Creating Components

### Quick Links

- **[Creating Packages](creating-packages.md)** - Your application logic
  - Built-in messaging functions (Send, SendTo, SendGroup, etc.)
  - Using guards for protection
  - Accessing adapters
  - Complete examples

- **[Creating Adapters](creating-adapters.md)** - Reusable services
  - Database access
  - Email sending
  - Caching
  - Third-party APIs
  - Configuration management

- **[Creating Guards](creating-guards.md)** - Security & validation
  - Authentication
  - Authorization
  - Rate limiting
  - IP whitelisting
  - Custom validation logic

## Built-in Examples

### User Package

Example methods showing authentication and messaging:

```csharp
// Login - generates JWT, authenticates connection
Login(username, password)

// Protected methods (require [Auth])
GetProfile()
BroadcastMessage(message)
SendPrivateMessage(toUserId, message)
NotifyGroup(userIds[], message)
```

### JWT Adapter

Token generation and validation:

```csharp
var token = jwtAdapter.GenerateToken(userId, claims);
var isValid = jwtAdapter.IsTokenValid(token);
var userId = jwtAdapter.GetUserIdFromToken(token);
```

### PostgreSQL Adapter

Database operations:

```csharp
var result = await db.QuerySingle<string>("SELECT name FROM users WHERE id = @id", new { id = 1 });
var rowsAffected = await db.Execute("UPDATE users SET name = @name WHERE id = @id", new { name, id });
```

### Guards

Pre-execution validation:

```csharp
[Auth]  // Requires authentication
[RateLimit(10, 60)]  // Max 10 calls per 60 seconds
[RequireRole("admin")]  // Custom role check
public async Task<object> ProtectedMethod() { ... }
```

## Auto-Loading

All components are automatically discovered and loaded on server startup:

✅ **Packages** - Found in `Packages/` folder, extend `BasePackage`  
✅ **Adapters** - Found in `Adapters/` folder, extend `BaseAdapter`  
✅ **Guards** - Found in `Guards/` folder, extend `BaseGuard`

**Just create files and restart the server!** No manual registration needed.

## Best Practices

### Packages
- Keep methods focused (single responsibility)
- Use guards for protection, not manual checks
- Return meaningful objects
- Handle errors with exceptions

### Adapters
- Initialize in `Initialize()`, cleanup in `Dispose()`
- Make thread-safe (adapters are singletons)
- Store configuration in `appsettings.json`
- Don't hold connection state

### Guards
- Keep validation logic simple and fast
- Set clear error messages
- Order guards from cheap to expensive
- Use parameters for configuration

## Troubleshooting

### Component Not Loading?

- Check namespace matches folder structure
- Ensure class is `public`
- Verify extends correct base class
- Restart server

### Method Not Callable?

- Must be `public async Task<object>`
- Check `exec` format: `"Namespace.Class.Method"`
- Verify guards aren't blocking

### Configuration Issues?

- Use colon `:` for nested keys: `"Jwt:Secret"`
- Check type matches: `Config<string>()`, `Config<int>()`
- Verify JSON syntax in `appsettings.json`

## Next Steps

1. **Read the component guides** above to understand how to create Packages, Adapters, and Guards
2. **Explore the examples** in the codebase
3. **Modify the test client** to experiment with your own methods
4. **Build your application!**

## Support

- View source code: [GitHub Repository](https://github.com/tuhin-su/AegisKernel)
- Read the detailed guides in the `docs/` folder
- Check the `test-client.html` for usage examples

Happy coding! 🛡️
