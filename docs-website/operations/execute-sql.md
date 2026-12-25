# SQL Scripts

FluentMigrator provides the Execute.Sql family of methods for running custom SQL when the fluent API doesn't cover your specific needs. This guide covers all Execute.Sql methods and patterns for executing custom SQL scripts.

The SQL in the examples is for SQL Server, unless they say otherwise.

## Execute.Sql Methods

### Basic SQL Execution

::: info
Note that these examples are possible with FluentMigrator's fluent API as well (see [Operations > Data](./data.md))
:::

<<< @/examples/execute-sql/SimpleStatements.cs#SimpleStatements

### Multi-Statement SQL Blocks

<<< @/examples/execute-sql/MultipleStatements.cs#MultipleStatements

## Using Parameters in SQL Scripts

FluentMigrator supports parameterized SQL scripts through the `parameters` argument available in `Execute.Sql`, `Execute.Script`, and `Execute.EmbeddedScript` methods. Parameters use token replacement and come in two flavors:

- `$(parameterName)` performs a **raw, unescaped** substitution. The parameter value is inserted verbatim, so it is appropriate for identifiers (table/column names) and SQL fragments/keywords (e.g. `GETDATE()`) that must not be quoted. Because the value is not escaped in any way, **you are responsible for validating/sanitizing** any value used with this syntax to avoid SQL injection.
- `$[parameterName]` performs a **safely quoted** substitution. The parameter value is wrapped in single quotes and any embedded single quotes are escaped by doubling them (the standard ANSI SQL escaping mechanism), producing a valid SQL string literal. Prefer this syntax whenever a parameter represents string data rather than raw SQL.

::: info Available Since
FluentMigrator 9.0.0 added `$[parameterName]` and parameters of type `Dictionary<string, object>`. Earlier versions take a `Dictionary<string, string>` and only replace `$(parameterName)`.
:::

::: warning
`$(parameterName)` does **not** sanitize its value in any way - it is a plain text substitution, not a parameterized query. Only use it with trusted values (e.g. hard-coded constants or values validated against an allow-list). Use `$[parameterName]` for any value that should be treated as data rather than SQL.
:::

### Date and time values

`$(parameterName)` inserts the value's `ToString()` result under the invariant culture. It does not format the value as a SQL date literal. A `DateTime` renders as `MM/dd/yyyy HH:mm:ss` (for example `07/28/2026 13:45:06`), and a `DateTimeOffset` renders as `MM/dd/yyyy HH:mm:ss zzz` (for example `07/28/2026 13:45:06 -04:00`). Database engines read that form differently. On SQL Server, for example, the result depends on the `DATEFORMAT` and language settings of the session, so the same migration can produce different dates on different servers.

FluentMigrator keeps this behavior, because changing it would silently change the SQL that existing migrations emit. From 9.0.0, the `FluentMigrator.Analyzers` package reports [FM0007](../advanced/analyzers.md#fm0007-date-time-value-substituted-through-a-raw-name-token) when it can see that a `$(name)` token receives a `DateTime` or `DateTimeOffset`. Its code fix rewrites the token to `$[name]`.

To pass a date or time value, use one of these approaches:

- Use `$[parameterName]`, which formats the value as a quoted literal through the provider's quoter.
- Format the value yourself when you build the parameter, and quote it in the SQL:

  <<< @/examples/execute-sql/DateParameter.cs#DateParameter

### Basic Parameter Usage with Execute.Sql

<<< @/examples/execute-sql/BasicParameters.cs#BasicParameters

Note that `$[DefaultStatus]` is rendered as a quoted string literal (e.g. `'Active'`), so it isn't wrapped in additional quotes in the SQL - unlike `$(TablePrefix)` and `$(CurrentDate)`, which are inserted as raw SQL.

### Parameter Usage with Execute.Script

<<< @/examples/execute-sql/ScriptParameters.cs#ScriptParameters

**Scripts/CreateAppSettings.sql:**

<<< @/examples/execute-sql/Scripts/CreateAppSettings.sql

### Parameter Usage with Execute.EmbeddedScript

<<< @/examples/execute-sql/EmbeddedScriptParameters.cs#EmbeddedScriptParameters

**Scripts/CreateReportingSchema.sql:**

<<< @/examples/execute-sql/Scripts/CreateReportingSchema.sql

### Parameter Overloads with Descriptions

<<< @/examples/execute-sql/DescribedParameters.cs#DescribedParameters

### Database-Specific Parameters

<<< @/examples/execute-sql/DatabaseSpecificParameters.cs#DatabaseSpecificParameters

### Parameter Escaping

When you need to include the literal text `$(parameterName)` or `$[parameterName]` in your SQL (not as a parameter), double the dollar sign and brackets/parentheses. `COMMENT ON` is for PostgreSQL and Oracle:

<<< @/examples/execute-sql/EscapedParameters.cs#EscapedParameters

### Environment-Based Parameters

<<< @/examples/execute-sql/EnvironmentParameters.cs#EnvironmentParameters

### Parameters with File Scripts - Advanced Example

<<< @/examples/execute-sql/TenantScripts.cs#TenantScripts

**Scripts/CreateTenantSchema.sql:**

<<< @/examples/execute-sql/Scripts/CreateTenantSchema.sql

**Scripts/DropTenantSchema.sql:**

<<< @/examples/execute-sql/Scripts/DropTenantSchema.sql

### Best Practices for Parameters

**✅ Good practices:**
- Use descriptive parameter names that clearly indicate their purpose
- Use the `$[name]` syntax for string data so values are safely quoted/escaped, and reserve `$(name)` for identifiers/raw SQL that has been validated
- Validate parameter values before passing them to avoid SQL injection
- Use parameters for table names, column names, and configuration values that change between environments
- Keep parameter dictionaries organized and well-documented
- Use consistent naming conventions across your migrations

**❌ Avoid:**
- Using parameters for complex logic that should be in C# code instead
- Passing user input directly as parameters without validation
- Using parameters for values that never change (use constants in SQL instead)
- Creating overly complex parameter hierarchies that are hard to maintain

<<< @/examples/execute-sql/ValidatedParameters.cs#ValidatedParameters

### Conditional SQL Execution

<<< @/examples/execute-sql/ConditionalSql.cs#ConditionalSql

## Data Querying with Returns

While FluentMigrator is primarily for schema changes, sometimes you need to query data during migrations:

<<< @/examples/execute-sql/MissingStatus.cs#MissingStatus

### Retrieving Data for Migration Decisions

<<< @/examples/execute-sql/ConditionalData.cs#ConditionalData

## Advanced Execute.Sql Patterns

### Complex Migration Logic

<<< @/examples/execute-sql/BatchUpdate.cs#BatchUpdate

### Error Handling in SQL

<<< @/examples/execute-sql/ErrorHandling.cs#ErrorHandling

### Dynamic SQL Generation

<<< @/examples/execute-sql/DynamicSql.cs#DynamicSql

## Database-Specific Operations

### SQL Server Specific Features

<<< @/examples/execute-sql/SqlServerFeatures.cs#SqlServerFeatures

### PostgreSQL Specific Features

<<< @/examples/execute-sql/PostgreSqlFeatures.cs#PostgreSqlFeatures

## Best Practices and Limitations

### What Execute.Sql Should Be Used For

**✅ Good uses:**
- Database-specific operations not supported by the fluent API
- Complex data transformations during migration
- Bulk operations on existing data
- Creating database-specific objects (stored procedures, functions, views)
- Performance-critical operations requiring custom SQL

**❌ Avoid for:**
- Simple schema changes (use fluent API instead)
- Cross-database compatible operations
- Operations that might be rolled back frequently

### Performance Considerations

<<< @/examples/execute-sql/Performance.cs#UpdateAtOnce

<<< @/examples/execute-sql/Performance.cs#UpdateInBatches

### SQL Injection Prevention

<<< @/examples/execute-sql/InjectionPrevention.cs#InjectionRisk

<<< @/examples/execute-sql/InjectionPrevention.cs#InjectionPrevention

::: warning
The `$(parameterName)` token syntax is a plain text substitution and provides **no protection against SQL injection** on its own - it is functionally equivalent to string interpolation. Only use it for trusted, validated values such as identifiers checked against an allow-list.

When a parameter represents string data (rather than an identifier or raw SQL fragment), use the `$[parameterName]` syntax instead. It renders the value as a properly quoted and escaped SQL string literal, so values containing single quotes (e.g. `isn't active`) are handled safely:

<<< @/examples/execute-sql/QuotedParameter.cs#QuotedParameter
:::

## Integration with Migration Features

### Working with Tags

<<< @/examples/execute-sql/TaggedMigration.cs#TaggedMigration

### Working with Profiles

<<< @/examples/execute-sql/ProfileMigration.cs#ProfileMigration

### Maintenance Migrations with SQL

<<< @/examples/execute-sql/MaintenanceMigration.cs#MaintenanceMigration

See also [Execute code on connection](../operations/with-connection.md) for more complex scenarios involving direct SQL execution.
