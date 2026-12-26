# Auto-Reversing Migrations

FluentMigrator supports automatic reversal of many migration operations through its auto-reversing capability. When a migration inherits from `AutoReversingMigration`, you write only the `Up()` method, and FluentMigrator generates the operations that reverse it.

The SQL in the examples is for SQL Server.

## How Auto-Reversing Works

FluentMigrator tracks the operations performed in your `Up()` method and can reverse many of them automatically when rolling back migrations. This feature reduces boilerplate code and ensures consistency between forward and backward migrations.

### Supported Auto-Reversing Operations

The following operations support automatic reversal:

#### Table Operations
<<< @/examples/auto-reversing/CreateTable.cs#CreateTable

#### Column Operations
<<< @/examples/auto-reversing/AddColumns.cs#AddColumns

#### Index Operations
<<< @/examples/auto-reversing/CreateIndexes.cs#CreateIndexes

#### Foreign Key Constraints
<<< @/examples/auto-reversing/ForeignKeys.cs#ForeignKeys

#### Schema Operations
<<< @/examples/auto-reversing/CreateSchema.cs#CreateSchema

### Complete Auto-Reversible Example

<<< @/examples/auto-reversing/CompleteExample.cs#CompleteExample

## Operations That Don't Auto-Reverse

Some operations cannot be automatically reversed because they might result in data loss or require custom logic. `AutoReversingMigration` has no `Execute`, `Update` or `Delete` of its own, so the compiler rejects those. Others, such as `Alter.Column`, `Create.Sequence` and `IfDatabase(...).Execute.Sql`, compile and run, and fail only when you roll the migration back.

### Data Operations
`Insert.IntoTable` can be used in an `AutoReversingMigration`. A rollback deletes every row that has the inserted values, including rows that were there before the migration, so insert a unique key too. Updates and deletes need your own `Down()`:

<<< @/examples/auto-reversing/DataOperations.cs#DataOperations

### Execute.Sql Operations
<<< @/examples/auto-reversing/CustomSql.cs#CustomSql

### Column Modifications
<<< @/examples/auto-reversing/ColumnChanges.cs#ColumnChanges

## Auto-Reversal Order

FluentMigrator reverses operations in the opposite order they were created, respecting dependency relationships:

<<< @/examples/auto-reversing/ReversalOrder.cs#ReversalOrder

The rollback does the same as this `Down()`:

<<< @/examples/auto-reversing/ReversalOrderDown.cs#ReversalOrderDown

## Writing Your Own Down()

`AutoReversingMigration` seals `Down()`, so a migration can't combine automatic reversal with its own `Down()`. When you need one, inherit from `Migration` and reverse every operation yourself:

<<< @/examples/auto-reversing/CustomDown.cs#CustomDown

You can also split the work: put the operations that reverse automatically in an `AutoReversingMigration`, and the rest in a `Migration`. See [Schema Evolution with Auto-Reversal](#schema-evolution-with-auto-reversal).

## Best Practices

### ✅ Recommended Practices

1. **Use auto-reversal for simple structural changes** (tables, columns, indexes, constraints)
2. **Test rollback operations** in development environments
3. **Provide explicit Down() methods for data operations** and complex logic
4. **Document any data loss implications** in migration comments
5. **Use auto-reversal to reduce code duplication** and maintain consistency

### ❌ Avoid

1. **Don't rely on auto-reversal for data migrations** - always provide explicit Down() methods
2. **Don't assume auto-reversal works for custom SQL** - it only applies to fluent API operations
3. **Don't forget to test rollback scenarios** even with auto-reversible migrations
4. **Don't use operations that can't be reversed**, such as `Alter.Column`, in an `AutoReversingMigration`: the rollback fails
5. **Don't use conditional DDL such as `IfNotExists()` or `IfExists()`** because FluentMigrator cannot know whether the database applied or skipped the operation

## Complex Scenarios

### Conditional Auto-Reversal
<<< @/examples/auto-reversing/ConditionalReversal.cs#ConditionalReversal

### Schema Evolution with Auto-Reversal
Create the new structure in one migration, which reverses automatically, and copy the data in a second one with its own `Down()`:

<<< @/examples/auto-reversing/SchemaEvolution.cs#SchemaEvolution

## Error Handling in Auto-Reversible Migrations

If a rollback fails, the runner rolls back its transaction, and the migration stays recorded as applied. On some databases, the operations that were already reversed stay reversed: see [What a Failed Migration Leaves Behind](../intro/configuration.md#what-a-failed-migration-leaves-behind).

A `try`/`catch` in `Up()` can't handle an error from the migration's operations, in an auto-reversing migration or any other. `Up()` only collects them, and the runner executes them after it returns. Only checks such as `Schema.Table("Users").Exists()` query the database during `Up()`.

Auto-reversing migrations in FluentMigrator provide a powerful way to reduce boilerplate code while maintaining clean rollback capabilities. Use them for structural changes, and use `Migration` with your own `Down()` for data changes and complex business logic.
