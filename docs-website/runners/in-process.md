# In-Process Migration Runner

The in-process runner is the **recommended approach** for most applications. It provides the best integration with your application lifecycle, dependency injection, and error handling.

## Quick Start

### Basic Setup

::: code-group

<<< @/examples/in-process/QuickStart.cs#QuickStart [.NET 8+]

<<< @/examples/in-process/QuickStartConnectionString.cs#QuickStart [.NET Framework / .NET Standard]

:::

`AddLogTable` is any migration in your assembly, for example:

<<< @/examples/in-process/AddLogTable.cs#AddLogTable

## Configuration

> [!NOTE]
> For .NET 8 and later, prefer configuring a provider `DbDataSource` and passing it to FluentMigrator with `WithDataSource(...)`. `WithDataSource(...)` is only available when targeting .NET 8+; on .NET Framework and .NET Standard use `WithGlobalConnectionString(...)`, which also remains supported everywhere for existing applications and simpler setups. Where the two differ, the examples on this page show both variants — pick the tab that matches your target framework.

### Basic Provider Setup

In an application with its own services, put the configuration in an extension method:

::: code-group

<<< @/examples/in-process/ProviderSetup.cs#ProviderSetup [.NET 8+]

<<< @/examples/in-process/ProviderSetupConnectionString.cs#ProviderSetup [.NET Framework / .NET Standard]

:::

The in-process runner offers extensive configuration options for database providers, [assembly scanning](/intro/configuration.md#assembly-scanning-configuration), processor options, and more.

For comprehensive configuration details, see the [Configuration Guide](/intro/configuration.md).

### Custom connections and rotating credentials

Use `WithConnectionFactory(...)` when the connection has to be built by your own code, for example
when the credential is an access token that is resolved per connection (Azure Entra ID, AWS RDS IAM,
Vault-issued secrets) or when the target database depends on the current tenant. In this example,
`ITokenProvider` is a service of the application:

<<< @/examples/in-process/Connections.cs#AccessToken

The factory is registered with a scoped lifetime and is asked for a connection **once per migration
processor** - that is, once per connection and never once per command - so each migration scope
observes the credential that is current at that moment.

By default the migration processor closes and disposes the connection it receives. Pass
`ownsConnection: false` when the application keeps ownership of the connection:

<<< @/examples/in-process/Connections.cs#OwnConnection

Both `WithConnectionFactory(...)` and `WithDataSource(...)` take precedence over
`WithGlobalConnectionString(...)` regardless of the order in which they are configured, and the last
configured factory wins.

## Application Integration

These examples run the migrations when the application starts. They use `AddMigrations` from [Basic Provider Setup](#basic-provider-setup) and this extension method:

<<< @/examples/in-process/MigrateDatabase.cs#MigrateDatabase

If several instances of the application can start at the same time, [take a lock](/intro/faq.md#how-can-i-run-migrations-safely-from-multiple-application-servers).

### ASP.NET Core Startup

::: code-group

<!-- no-compile: needs ASP.NET Core -->
```csharp [Program.cs]
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMigrations(builder.Configuration.GetConnectionString("DefaultConnection"));

var app = builder.Build();

// Before the application handles requests
app.Services.MigrateDatabase();

app.Run();
```

<!-- no-compile: needs ASP.NET Core -->
```csharp [Startup.cs]
public class Startup
{
    private readonly IConfiguration _configuration;

    public Startup(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddMigrations(_configuration.GetConnectionString("DefaultConnection"));
    }

    public void Configure(IApplicationBuilder app)
    {
        // Before the application handles requests
        app.ApplicationServices.MigrateDatabase();
    }
}
```

:::

### Console Application with Hosting

<!-- no-compile: needs the Microsoft.Extensions.Hosting package -->
```csharp
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

public static class Program
{
    public static async Task Main(string[] args)
    {
        using (var host = CreateHostBuilder(args).Build())
        {
            // Before the hosted services start
            host.Services.MigrateDatabase();

            await host.RunAsync();
        }
    }

    public static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .ConfigureServices((context, services) =>
                services.AddMigrations(context.Configuration.GetConnectionString("DefaultConnection")));
}
```

## Migration Operations

### Migrate to Latest Version

<<< @/examples/in-process/Operations.cs#MigrateUp

### Migrate to Specific Version

<<< @/examples/in-process/Operations.cs#MigrateUpToVersion

### Rollback Migrations

<<< @/examples/in-process/Operations.cs#MigrateDown

<<< @/examples/in-process/Operations.cs#Rollback

### List Applied Migrations

<<< @/examples/in-process/Operations.cs#ListMigrations

## Error Handling

### Basic Error Handling

When a statement fails, the runner doesn't raise a `FluentMigratorException`. With most databases it raises an `Exception` that has the SQL in its message and the database's error as its `InnerException`. With some, such as MySQL, it raises the database's error itself. So catch both kinds:

<<< @/examples/in-process/ErrorHandling.cs#ErrorHandling

The examples throw the error again, so that the application doesn't start with a database that isn't up to date. See also [What a Failed Migration Leaves Behind](/intro/configuration.md#what-a-failed-migration-leaves-behind).

### Advanced Error Handling

To get the details of the database's error, catch the exception type of its driver. For SQL Server:

<<< @/examples/in-process/ErrorHandling.cs#DatabaseError

For advanced processor configuration options, see the [Configuration Guide](/intro/configuration.md#global-processor-options).

## Logging

The in-process runner supports various logging configurations. See the [Configuration Guide](/intro/configuration.md#logging-configuration) for comprehensive logging setup options.

When elapsed-time logging is enabled, the final `=>` line after a successful migration reports the whole migration duration. Expression durations and batched-insert totals are measured in independent disposable performance-logging scopes, for both forward migrations and rollbacks. A failed non-insert expression also reports its elapsed time before the error is logged; failed inserts are excluded from the insert totals.

### Basic Console Logging

<<< @/examples/configuration/Logging.cs#ConsoleLogging

ASP.NET Core and the generic host have logging of their own, which shows FluentMigrator's messages too, SQL included. To see only warnings and errors, set `Logging:LogLevel:FluentMigrator` to `Warning` in `appsettings.json`.

## Best Practices

### ✅ Do
- Use dependency injection for better testability
- Configure proper logging for production deployments
- Handle migration errors gracefully
- Use transactions appropriately
- Test migrations in a staging environment first

### ❌ Don't
- Run migrations without proper error handling
- Use in-process runner in high-concurrency scenarios without [locks](/intro/faq.md#how-can-i-run-migrations-safely-from-multiple-application-servers)
- Ignore migration failures
- Run untested migrations in production

## Troubleshooting

See [Common Configuration Problems](/intro/configuration.md#common-configuration-problems) for the errors that you can get when the runner starts, and what to do about them.

See the [FAQ](/intro/faq.md) for more troubleshooting help.
