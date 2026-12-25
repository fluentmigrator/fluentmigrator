# Data Operations

FluentMigrator provides powerful capabilities for manipulating data during migrations. This guide covers inserting, updating, deleting, and transforming data as part of your database schema evolution.

Where an example contains SQL and doesn't use `IfDatabase`, the SQL is for SQL Server.

## Basic Data Operations

### Inserting Data

<<< @/examples/data/BasicInsert.cs#BasicInsert

## Database-Specific Column Features

Different database providers offer specialized insert features and extensions:

### SQL Server Specific
- **Identity Insert Operations**: Use `WithIdentityInsert()` for explicit identity values - [SQL Server Provider](../providers/sql-server.md#identity-insert-operations)

### PostgreSQL Specific
- **Identity Column Overrides**: `WithOverridingSystemValue()` and `WithOverridingUserValue()` - [PostgreSQL Provider](../providers/postgresql.md#overriding-identity-values-extensions)

### Updating Data

<<< @/examples/data/BasicUpdate.cs#BasicUpdate

#### Using Dictionaries for Dynamic Updates

::: info Available Since
FluentMigrator 7.2.0
:::

The `Set()` and `Where()` methods support `IDictionary<string, object>` in addition to anonymous objects. This is particularly useful when:

- Building updates dynamically at runtime
- Reading column values from configuration
- Creating reusable migration helpers
- Working with reflection-based scenarios

<<< @/examples/data/DynamicUpdate.cs#DynamicUpdate

#### Mixing Anonymous Objects and Dictionaries

You can use both approaches within the same migration:

<<< @/examples/data/MixedUpdate.cs#MixedUpdate

### Deleting Data

<<< @/examples/data/BasicDelete.cs#BasicDelete

## Advanced Data Operations

### Data Migration Between Columns

<<< @/examples/data/ColumnMigration.cs#ColumnMigration

### Data Type Conversions

<<< @/examples/data/TypeConversion.cs#TypeConversion

### Bulk Data Operations

For comprehensive bulk operations examples, see [Execute code on connection](../operations/with-connection.md#bulk-data-operations).

<<< @/examples/data/BulkData.cs#BulkData

## Advanced SQL Operations

For comprehensive examples of advanced Execute.Sql operations including:
- Batch processing for large datasets
- Complex data transformations
- Database-specific optimizations
- Error handling and validation
- Transaction control

See: [Execute SQL](/operations/execute-sql.md) and [Execute code on connection](../operations/with-connection.md).
