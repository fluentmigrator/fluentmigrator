# PostgreSQL Provider

FluentMigrator provides comprehensive support for PostgreSQL with extensions for PostgreSQL-specific features.

## Supported Versions

FluentMigrator supports:
- **PostgreSQL 18** ✅
- **PostgreSQL 17** ✅
- **PostgreSQL 16** ✅
- **PostgreSQL 15** ✅
- **PostgreSQL 14** ✅
- **PostgreSQL 13** ✅
- **PostgreSQL 12** ✅
- **PostgreSQL 11** ✅ (Minimum supported)

## Installation

Install the PostgreSQL provider package:

```bash
# For .NET CLI
dotnet add package FluentMigrator.Runner.Postgres

# For Package Manager Console
Install-Package FluentMigrator.Runner.Postgres
```

## Configuration

`AddPostgres()` and the `Postgres` and `PostgreSQL` aliases select the latest generator, currently PostgreSQL 18. They do not detect the server version. To select a specific dialect, use `AddPostgres18_0()` or `AddPostgres15_0()` in the runner, or `-p PostgreSQL18_0` or `-p PostgreSQL15_0` in `dotnet fm`.

If your in-process runner sets `SelectingProcessorAccessorOptions.ProcessorId` or `SelectingGeneratorAccessorOptions.GeneratorId` to `PostgreSQL15_0`, change `AddPostgres()` to `AddPostgres15_0()`. Setting the ID alone does not register that dialect. `AddAllDatabases()` registers both versions.

Only use [disabled CHECK constraints](../basics/constraints.md#check-constraints) on PostgreSQL 18 or later. Earlier servers reject `NOT ENFORCED`.

### Basic Configuration

<<< @/examples/postgresql/Configuration.cs#Configuration

### Dynamic Passwords

For scenarios where the password or authentication token is generated at runtime, configure an `NpgsqlDataSource` and pass it to FluentMigrator with `WithDataSource(...)` or `.WithConnectionFactory(...)`.
This is useful for cloud-hosted databases that use rotating credentials or short-lived authentication tokens.

<<< @/examples/postgresql/DynamicPassword.cs#DynamicPassword

Use `WithConnectionFactory` instead when you need full control over how the `IDbConnection` is created, for example from a tenant resolver, secret provider or token service. .NET Framework has only `WithConnectionFactory`, so create the connection there with `sp.GetRequiredService<NpgsqlDataSource>().CreateConnection()`.

### AWS RDS IAM authentication

The same abstraction covers AWS RDS/Aurora IAM authentication, where the password is a short-lived
authentication token that has to be regenerated periodically:

<!-- no-compile: needs the AWSSDK.RDS package -->
```csharp
using Amazon.RDS.Util;

services.AddSingleton(sp =>
{
    var builder = new NpgsqlDataSourceBuilder("Host=my-cluster.eu-west-1.rds.amazonaws.com;Database=myapp;Username=myuser");

    builder.UsePeriodicPasswordProvider(
        (settings, cancellationToken) => new ValueTask<string>(
            RDSAuthTokenGenerator.GenerateAuthToken(settings.Host, settings.Port, settings.Username)),
        TimeSpan.FromMinutes(10),
        TimeSpan.FromSeconds(5));

    return builder.Build();
});

services
    .AddFluentMigratorCore()
    .ConfigureRunner(runner => runner
        .AddPostgres()
        .WithDataSource(sp => sp.GetRequiredService<NpgsqlDataSource>())
        .ScanIn(typeof(SomeMigration).Assembly).For.Migrations());
```

FluentMigrator asks the configured factory or data source for a connection **once per migration
processor** (that is, once per connection and never once per command), so every new migration scope
picks up the token that is current at that moment.

### Connection ownership

By default the migration processor closes and disposes the connection it received from the factory.
When the connection is owned by the application - for example an already open connection that is
shared with the rest of the application - opt out of that behavior:

<<< @/examples/postgresql/SharedConnection.cs#SharedConnection

## PostgreSQL Extensions Package

For advanced PostgreSQL features, install the extensions package:

```bash
# For .NET CLI
dotnet add package FluentMigrator.Extensions.Postgres

# For Package Manager Console
Install-Package FluentMigrator.Extensions.Postgres
```

```xml
<PackageReference Include="FluentMigrator.Extensions.Postgres" Version="7.2.0" />
```

The methods from this package need `using FluentMigrator.Postgres;` at the top of the file.

## PostgreSQL Specific Features

### Data Types

Column types are specified in the [PostgresTypeMap](https://github.com/fluentmigrator/fluentmigrator/blob/main/src/FluentMigrator.Runner.Postgres/Generators/Postgres/PostgresTypeMap.cs).

### Sequences

Create a sequence, and use it for the default value of a column:

<<< @/examples/postgresql/Sequence.cs#Sequence

### Indexes and Advanced Index Types

#### Basic PostgreSQL Index Types

<<< @/examples/postgresql/BasicIndex.cs#BasicIndex

#### Algorithm-Specific Indexes

<<< @/examples/postgresql/IndexAlgorithms.cs#IndexAlgorithms

The API needs `.Ascending()` or `.Descending()` before `.WithOptions()`. Only B-tree indexes are sorted, so FluentMigrator leaves the direction out of the SQL for the others.

#### Partial Indexes

<<< @/examples/postgresql/PartialIndexes.cs#PartialIndexes

The filter is written to the SQL as it is, so quote names with capital letters. PostgreSQL doesn't accept functions such as `NOW()` in it, because their result changes.

#### Expression Indexes

`Create.Index` takes column names only. Use `Execute.Sql` to index an expression:

<<< @/examples/postgresql/ExpressionIndexes.cs#ExpressionIndexes

### Extensions

#### Enable Extensions

<<< @/examples/postgresql/EnableExtensions.cs#EnableExtensions

#### Using UUID Extension

<<< @/examples/postgresql/UuidKey.cs#UuidKey

PostgreSQL 13 and later have a built-in function for this, `gen_random_uuid()`, which needs no extension.

### PostgreSQL Extensions Usage

#### Overriding Identity Values Extensions

For PostgreSQL identity columns, use `WithOverridingSystemValue()` and `WithOverridingUserValue()` extensions:

<<< @/examples/postgresql/IdentityInserts.cs#IdentityInserts

| Insert with an explicit value | `PostgresGenerationType.Always` | `PostgresGenerationType.ByDefault` |
|---|---|---|
| Without an extension | Fails | Uses the explicit value |
| `WithOverridingSystemValue()` | Uses the explicit value | Uses the explicit value |
| `WithOverridingUserValue()` | Uses a generated value | Uses a generated value |

An explicit value doesn't move the identity forward, so a value that is generated later can be the same and violate the primary key. After inserting explicit values, move it past them with `ALTER TABLE ... ALTER COLUMN ... RESTART WITH ...`.

#### Best Practices
- Use `PostgresGenerationType.ByDefault` for flexibility with occasional explicit values
- Use `PostgresGenerationType.Always` when you never want explicit identity values
- `WithOverridingSystemValue()` is only needed for `GENERATED ALWAYS` columns
- `WithOverridingUserValue()` forces system generation even for `GENERATED BY DEFAULT` columns

#### Advanced PostgreSQL Data Types

<<< @/examples/postgresql/AdvancedTypes.cs#AdvancedTypes

### JSON/JSONB Operations

#### Working with JSONB

<<< @/examples/postgresql/JsonbTable.cs#JsonbTable

#### Complex JSONB Operations

<<< @/examples/postgresql/JsonbData.cs#JsonbData

### Full-Text Search

#### Text Search Configuration

<<< @/examples/postgresql/FullTextSearch.cs#FullTextSearch

### Arrays

#### Array Columns

<<< @/examples/postgresql/Arrays.cs#Arrays

### Enums

#### PostgreSQL Enums

<<< @/examples/postgresql/Enums.cs#Enums

### Table Inheritance

#### PostgreSQL Table Inheritance

<<< @/examples/postgresql/Inheritance.cs#Inheritance

## Performance Optimization

### VACUUM and ANALYZE

<<< @/examples/postgresql/Vacuum.cs#Vacuum

`TransactionBehavior.None` needs a run with one transaction per migration, which is the default. See [Per-Migration Transaction Behavior](../intro/configuration.md#per-migration-transaction-behavior).
The in-process runner finds maintenance migrations only with `.ScanIn(...).For.All()`.

## Common Issues and Solutions

### Issue: Case Sensitivity

PostgreSQL converts names without quotes to lower case. FluentMigrator quotes the names that you give it, so a table that a migration creates as `Users` is `"Users"` in SQL:

<<< @/examples/postgresql/NameCase.cs#NameCase

### Issue: UUID Generation

The error `function uuid_generate_v4() does not exist` means that the `uuid-ossp` extension is missing in this database. Enable it before you use its functions, as in [Using UUID Extension](#using-uuid-extension).

### Issue: JSON Operations

Use `JSONB` instead of `JSON` for data that you query, because only `JSONB` columns can have a GIN index. See [Working with JSONB](#working-with-jsonb).

## Security Labels

::: warning Minimum Version
Security Labels support is available starting from **FluentMigrator 8.0**.
:::

PostgreSQL Security Labels allow you to apply access control labels to database objects. This is commonly used with security label providers like SELinux (sepgsql) or [PostgreSQL Anonymizer](https://postgresql-anonymizer.readthedocs.io/) (anon).

### Raw Security Labels

Name the provider and write its label as text:

<<< @/examples/postgresql/RawAnonLabels.cs#RawAnonLabels

Schemas and views can have labels too:

<<< @/examples/postgresql/RawSepgsqlLabels.cs#RawSepgsqlLabels

### PostgreSQL Anonymizer Integration

FluentMigrator provides strongly-typed support for [PostgreSQL Anonymizer](https://postgresql-anonymizer.readthedocs.io/) masking rules using a generic builder type. When using the typed builder, the provider is automatically set to "anon".

#### Using the Generic Builder

Use `Create.SecurityLabel<AnonSecurityLabelBuilder>()` to access the strongly-typed API. The examples below need these `using` lines:

<!-- no-compile: only the using lines of the examples below -->
```csharp
using FluentMigrator.Builder.SecurityLabel.Provider;
using FluentMigrator.Postgres;
```

The database needs the `anon` extension, and the server has to load its library. See [its installation guide](https://postgresql-anonymizer.readthedocs.io/en/stable/INSTALL/). The `fake_` functions return `NULL` until you have run `SELECT anon.init()`.

::: warning
PostgreSQL stores a masking rule without checking it. A rule with a function that doesn't exist, or with arguments of the wrong type, fails only when the data is masked, so try each rule after the migration.
:::

#### Fake Data Masking

<<< @/examples/postgresql/FakeData.cs#FakeData

#### Static Value Masking

<<< @/examples/postgresql/StaticValue.cs#StaticValue

#### Pseudo-Anonymization

<<< @/examples/postgresql/PseudoData.cs#PseudoData

#### Random Data Masking

<<< @/examples/postgresql/RandomData.cs#RandomData

#### Partial Scrambling

<<< @/examples/postgresql/PartialScrambling.cs#PartialScrambling

#### Custom Function Masking

Call any masking function, for example with a padding of three characters:

<<< @/examples/postgresql/CustomFunction.cs#CustomFunction

#### Role-Based Masking

<<< @/examples/postgresql/MaskedRole.cs#MaskedRole

### Financial Data Masking (French formats)

<<< @/examples/postgresql/FinancialData.cs#FinancialData

### Creating Custom Security Label Providers

You can create your own security label builder by extending `SecurityLabelSyntaxBuilderBase`. This allows you to create strongly-typed, provider-specific APIs for any PostgreSQL security label provider.

#### Step 1: Create the Builder Class

<<< @/examples/postgresql/CustomProviderBuilder.cs#CustomProviderBuilder

#### Step 2: Use the Builder in Migrations

<<< @/examples/postgresql/CustomProvider.cs#CustomProvider

#### Key Points for Custom Providers

1. **Extend `SecurityLabelSyntaxBuilderBase`**: This base class provides the `RawLabel()` method and implements `ISecurityLabelSyntaxBuilder`.

2. **Override `ProviderName`**: This property returns the provider name used in the SQL `SECURITY LABEL FOR provider` clause.

3. **Return `this` from methods**: This enables method chaining within the builder.

4. **Use `RawLabel()` to set the label**: Call this method to set the actual label string that will be used in the SQL statement.

5. **Available for both Create and Delete**: Use `Create.SecurityLabel<YourBuilder>()` and `Delete.SecurityLabel<YourBuilder>()` for consistency.

### Complete Example Migration

<<< @/examples/postgresql/DataMasking.cs#DataMasking
