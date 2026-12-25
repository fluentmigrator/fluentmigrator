# Altering Tables

FluentMigrator provides comprehensive support for modifying existing database tables. This guide covers all aspects of table alterations, from adding and removing columns to renaming tables and changing table constraints.

## Basic Table Alterations

### Renaming Tables

<<< @/examples/alter-tables/RenameTable.cs#RenameTable

### Adding Columns to Existing Tables

<<< @/examples/alter-tables/AddColumns.cs#AddColumns

### Removing Columns

<<< @/examples/alter-tables/RemoveColumns.cs#RemoveColumns

## Advanced Column Modifications

### Conditional Table Alterations

Use `IfExists()` to skip an `ALTER TABLE` statement when the target table doesn't exist. This avoids the boilerplate of manually checking `Schema.Table(...).Exists()` before altering a table, and is especially useful when a migration touches an optional or database-specific table.

<<< @/examples/alter-tables/ConditionalAlteration.cs#ConditionalAlteration

`IfExists()` applies to the columns added or altered via the same `Alter.Table(...)` call (`AddColumn`/`AlterColumn`). Support for a conditional `ALTER TABLE` varies by database provider; where a provider lacks native support, the clause is silently ignored (in `LOOSE` compatibility mode) or throws a `DatabaseOperationNotSupportedException` (in `STRICT` compatibility mode).

Conditional column changes cannot be automatically reversed safely because the target table might not have existed when `Up()` ran. Use a `ForwardOnlyMigration`, or avoid `IfExists()` when the migration must support automatic reversal.


### Changing Column Properties

<<< @/examples/alter-tables/ColumnProperties.cs#ColumnProperties

### Renaming Columns

<<< @/examples/alter-tables/RenameColumns.cs#RenameColumns

## Table Documentation

Use `WithDescription` to add or update documentation for existing tables. This is useful for adding context to tables created in earlier migrations.

### Adding Table Descriptions

<<< @/examples/alter-tables/TableDescription.cs#TableDescription

### Provider-Specific Description Management

Different databases handle description updates differently:

<<< @/examples/alter-tables/ProviderDescriptions.cs#ProviderDescriptions

## Working with Table Constraints

### Adding Unique Constraints

<<< @/examples/alter-tables/AddUniqueConstraint.cs#AddUniqueConstraint

For comprehensive constraint management and cross-database compatibility, see [Constraints](/basics/constraints.md).

### Removing Table Constraints

<<< @/examples/alter-tables/RemoveUniqueConstraint.cs#RemoveUniqueConstraint

## Best Practices for Table Alterations

### 1. Always Provide Rollback Logic

<<< @/examples/alter-tables/RollbackLogic.cs#RollbackLogic

### 2. Handle Data Migration

The SQL in this example is for SQL Server:

<<< @/examples/alter-tables/DataMigration.cs#DataMigration

### 3. Test with Large Datasets

When altering tables with significant data:

- Consider performance implications
- Test on production-sized datasets
- Plan for potential downtime
- Use database-specific optimization techniques

### 4. Handle Dependencies

<<< @/examples/alter-tables/Dependencies.cs#Dependencies

## Common Patterns

### Adding Audit Columns

<<< @/examples/alter-tables/AuditColumns.cs#AuditColumns

### Soft Delete Implementation

<<< @/examples/alter-tables/SoftDelete.cs#SoftDelete

## Troubleshooting Common Issues

### Issue: Column Already Exists

<<< @/examples/alter-tables/ColumnExists.cs#ColumnExists

### Issue: Cannot Make Column Not Null

<<< @/examples/alter-tables/NotNull.cs#NotNull

## Database-Specific Table Alteration Features

Different database providers offer specialized table alteration capabilities and advanced modification options:

### SQL Server Specific
- **Identity Column Modifications**: Altering identity seed and increment - [SQL Server Provider](../providers/sql-server.md#identity-columns)
- **Sparse Column Conversion**: Converting to/from SPARSE columns - [SQL Server Provider](../providers/sql-server.md#sql-server-specific-features)

### PostgreSQL Specific
- **Identity Column Changes**: Modifying GENERATED ALWAYS/BY DEFAULT - [PostgreSQL Provider](../providers/postgresql.md#overriding-identity-values-extensions)

## See Also
- [Creating Tables](./create-tables.md) - Initial table creation patterns
- [Columns](../basics/columns.md) - Column-specific modification strategies
- [Constraints](../basics/constraints.md) - Constraint alteration patterns
- [Execute SQL](./execute-sql.md) - Complex alteration scenarios
