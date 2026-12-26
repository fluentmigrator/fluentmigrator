# Advanced Logic on Connection

The `Execute.WithConnection` method provides direct access to the database connection and transaction when FluentMigrator's standard fluent API isn't sufficient for complex operations.

## Overview

`Execute.WithConnection` allows you to execute custom logic that requires direct access to the `IDbConnection` and `IDbTransaction` objects. This is useful for advanced scenarios that can't be easily expressed through FluentMigrator's fluent interface.

## Method Signature

<!-- no-compile: signature of a FluentMigrator method -->
```csharp
public void WithConnection(Action<IDbConnection, IDbTransaction> operation)
```

## When to Use

Use `Execute.WithConnection` when you need to:

- Execute complex stored procedures with multiple result sets
- Perform bulk operations requiring fine-grained control
- Execute multiple related commands in a specific sequence
- Access database-specific features not covered by the fluent API
- Perform complex data transformations during migration
- Execute operations that require custom error handling

## Basic Example

<<< @/examples/with-connection/BasicExample.cs#BasicExample

## Advanced Examples

### Bulk Data Operations

Use this pattern when C# has to process the rows. It reads and inserts them in batches, so they aren't all in memory at once. To copy rows unchanged, use `Execute.Sql` with one `INSERT INTO ... SELECT` statement, which is faster.

<<< @/examples/with-connection/BulkData.cs#BulkData

### Complex Stored Procedure Execution

<<< @/examples/with-connection/StoredProcedure.cs#StoredProcedure

### Database-Specific Operations

<<< @/examples/with-connection/DatabaseSpecific.cs#DatabaseSpecific

Some statements, such as SQL Server's `ALTER DATABASE`, can't run in a transaction. See [Per-Migration Transaction Behavior](../intro/configuration.md#per-migration-transaction-behavior).

### Error Handling and Validation

<<< @/examples/with-connection/Validation.cs#Validation

## Important Considerations

### Transaction Management

- The connection is already open
- A transaction is active, unless the migration runs without one (`TransactionBehavior.None` with transaction per migration). `transaction` is then `null`
- **Always** assign the transaction to your commands: `command.Transaction = transaction`
- Do not create or commit transactions manually
- An exception fails the migration and rolls back its transaction, if it has one. On some databases, changes made before the exception stay: see [What a Failed Migration Leaves Behind](../intro/configuration.md#what-a-failed-migration-leaves-behind)

### Connection State

- The connection is already open and ready for use
- Do not close the connection
- Do not dispose of the connection or transaction
- The connection lifetime is managed by FluentMigrator

### Performance Considerations

<<< @/examples/with-connection/PreparedCommand.cs#PreparedCommand

### Database Portability

When using `Execute.WithConnection`, consider database portability:

<<< @/examples/with-connection/Portability.cs#Portability

## Best Practices

1. **Use Sparingly**: Only use `Execute.WithConnection` when the fluent API is insufficient
2. **Assign Transactions**: Always set `command.Transaction = transaction`
3. **Handle Exceptions**: Implement proper error handling and validation
4. **Consider Portability**: Be mindful of database-specific code
5. **Document Complex Logic**: Add comments explaining complex operations
6. **Test Thoroughly**: Test rollback scenarios and error conditions
7. **Use Parameters**: Always use parameterized queries to prevent SQL injection

## Alternative Approaches

Before using `Execute.WithConnection`, consider if these alternatives might work:

- **Execute.Sql**: For simple SQL statements
- **Data Operations**: For standard CRUD operations
- **Custom Extensions**: For reusable database operations
- **Multiple Migrations**: Break complex operations into smaller migrations

## Debugging Tips

- Enable SQL logging to see generated SQL statements
- Use try-catch blocks to capture and log detailed error information
- Test with small data sets first
- Consider adding progress logging for long-running operations

<<< @/examples/with-connection/Logging.cs#Logging
