# AegisKernel

A WebSocket-based server that listens on `http://host:port/ws` and returns 404 for all other routes.

## Architecture

### Core
The core holds all loaders and core files. It provides:
- Auto-cleanup of disconnected connections
- All functions run in different threads with isolated tasks
- Configuration access via `Config('key')` from `appsettings.json`

### Packages
The `Packages/` folder holds C# class files that are isolated classes extending the core BasePackage class. These are automatically loaded when the server runs.

### Adapters
The `Adapters/` folder holds C# class files for helpers and adapters (like DB, mail, etc). These also auto-load by extending the BaseAdapter core class.

### Guards
Guards are attribute classes where validation logic is written that returns true or false. For example, a guard takes `conn.user_id`, checks something, and returns true or false. This returns an error message or allows execution of the program. Guards are used like `[Auth]` before function names.

### Configuration
`appsettings.json` is the full app configuration file. It is loaded by core and shared across the full program using `Core.Config('key')`.

## Core Functions

**Connection Management:**
- Auto-cleanup of disconnected users
- All functions run in different threads with isolated tasks

**Messaging API:**
- `send()` - Send message to current connection
- `sendTo(userId)` - Send message to specific user
- `sendGroup(userIds[])` - Send message to group of users
- `sendExemptGroup(userIds[])` - Send message to all except specified IDs
- `sendExemptMe()` - Send message to all except current connection

**Client Protocol:**
Client calls methods using: `{ exec: "pkg.class.function", args: [] }`