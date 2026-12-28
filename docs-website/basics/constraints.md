# Constraints

Database constraints are essential for maintaining data integrity and enforcing business rules at the database level.
FluentMigrator can create named unique and CHECK constraints on an existing table.

## Unique Constraints

Unique constraints ensure column values are unique across the table.

### Single Column Unique Constraints

<<< @/examples/constraints/SingleColumnUnique.cs#SingleColumnUnique

### Composite Unique Constraints

<<< @/examples/constraints/CompositeUnique.cs#CompositeUnique

## CHECK constraints

Use a named CHECK constraint to enforce a SQL predicate on a table. Supply the predicate in the database's SQL dialect, including any identifier quoting it requires. The provider quotes identifiers and passes the predicate through as written. The SAP HANA provider uses the connection's current schema even when a migration specifies one.

<<< @/examples/constraints/NamedCheck.cs#NamedCheck

To use the default naming convention, supply the columns in the order they should appear in the name:

<<< @/examples/constraints/DefaultCheckName.cs#DefaultCheckName

Use `.Column("quantity")` for a single column. The columns supply the name only. Give `Alter.Check()` and `Delete.Check()` the same columns in the same order as the create operation. Two checks on the same columns receive the same default name, so give at least one an explicit name. You can override the [naming convention](../intro/configuration.md).

To enforce the rule on new writes while you correct existing rows, add it with `.WithNoCheck()`. Once the existing rows satisfy the condition, validate them with `.Enabled()`.

<<< @/examples/constraints/ValidateCheck.cs#ValidateCheck

To suspend enforcement on a provider that supports it, use `Alter.Check(...).OnTable(...).Disabled()`. To replace the predicate, use `Alter.Check(...).OnTable(...).Condition("quantity >= 0")`. Replacing a condition drops the old constraint and creates a new one with the options you specify. For example, replacing a disabled SQL Server check with `.Condition(...)` alone enables it and validates existing rows. Provider-specific settings such as `NOT FOR REPLICATION` are lost unless reapplied.

Check the existing data before replacing a predicate. Firebird accepts the new constraint even when existing rows violate it, and those rows stay in the table. On Oracle and on Firebird with its default per-command commit, a failed replacement can leave the old constraint absent. On SAP HANA, the runner drops and adds the constraint as separate commands, and each DDL statement commits on its own, so a failed add leaves the table with no constraint. On SQL Server and Db2, keep both commands in the migration transaction. MySQL 8 uses one atomic `ALTER TABLE` statement.

| Provider | Create, replace and drop | Skip existing rows on create | Change enforcement or validate |
| --- | --- | --- | --- |
| SQL Server, Oracle | Yes | Yes | Disable, enable and validate, or enable without validation |
| PostgreSQL generators through 15 | Yes | Yes, from PostgreSQL 9.2 | Enable validates. Enable without validation leaves the existing state in place. Disabling is unsupported. |
| PostgreSQL 18 generator | Yes, including disabled checks on 18+ | Yes | Enable validates a `NOT VALID` check. To change enforcement, replace the check with its condition. |
| MySQL 8 | Yes, use 8.0.19+ for all three operations | Unsupported | Disable or enable with validation |
| MariaDB through the MySQL 8 generator | Yes on MariaDB 10.11 | Unsupported | MariaDB rejects MySQL's enforcement switches |
| Firebird | Yes | Always skips existing rows | Unsupported |
| Db2 LUW | Yes | Unsupported | Disable or enable with validation |
| Db2 for i, SAP HANA | Yes | Unsupported | Unsupported |
| MySQL 4/5, SQLite, Snowflake, Redshift | Unsupported | Unsupported | Unsupported |

The PostgreSQL rows describe the [selected generator](../providers/postgresql.md#configuration). `AddPostgres()` selects the 18 generator even on older servers.

On PostgreSQL 18, `Create.Check("ck_qty").OnTable("items").Condition("qty > 0").Disabled()` creates a `NOT ENFORCED` check. Even new rows can violate it. Use `.WithNoCheck()` instead to allow only existing violations. PostgreSQL cannot change a check's enforcement in place. To start enforcing the rule, use `Alter.Check("ck_qty").OnTable("items").Condition("qty > 0")`. Append `.WithNoCheck()` to defer validation, or `.Disabled()` to replace an enforced check with a disabled one. `.Enabled()` alone cannot validate a `NOT ENFORCED` check. Without the condition, `.Disabled()` throws in strict mode and produces no SQL in loose mode.

A Db2 LUW table already in the set-integrity-pending state still requires its usual `SET INTEGRITY` operation. MySQL versions before 8.0.16 do not enforce CHECK constraints. On Oracle, enabling with `.WithNoCheck()` marks a previously validated constraint as unvalidated. On SQL Server, enabling without validation preserves an already enabled, trusted constraint's trust state.

`AutoReversingMigration` reverses a create by dropping the named constraint. To alter or delete a check, inherit from `Migration` and write `Down()` yourself, since the previous predicate and enforcement state are needed to restore it. If a provider supports CHECK constraints but cannot honour a requested create option, creation fails in both compatibility modes. For example, MySQL 8 cannot create an enforced check while skipping validation of existing rows. Enabling a disabled check without validating existing rows (`Alter.Check(...).Enabled().WithNoCheck()`) also fails in both modes on MySQL 8, Db2 LUW and the PostgreSQL 18 generator. Skipping that statement could silently leave the check unenforced. Use `IfDatabase(...)` for provider-specific options. Other unsupported CHECK operations follow the compatibility mode: strict mode throws and loose mode skips the operation.

## Default Constraints

Default constraints provide automatic values when no value is specified.

### Basic Default Values

<<< @/examples/constraints/DefaultValues.cs#DefaultValues

## Managing Existing Constraints

### Adding Constraints to Existing Tables

<<< @/examples/constraints/AddConstraint.cs#AddConstraint

### Removing Constraints

<<< @/examples/constraints/RemoveConstraint.cs#RemoveConstraint

## Database-Specific Constraint Features

Different database providers offer specialized constraint options and advanced features:

### SQL Server Specific
- **Clustered vs Non-Clustered**: Primary key clustering options - [SQL Server Provider](../providers/sql-server.md#sql-server-specific-features)
- **Filtered Unique Constraints**: Conditional unique constraints with WHERE clauses - [SQL Server Provider](../providers/sql-server.md)
- **Include Columns**: Covering constraint optimizations - [SQL Server Provider](../providers/sql-server.md)

If you use a filtered unique constraint only to allow any number of rows with NULL (`WHERE col IS NOT NULL`), use a unique index with the provider-agnostic `NullsDistinct()` instead. For details, see [NULL handling in unique indexes](./indexes.md#null-handling-in-unique-indexes). For arbitrary filters, you still need `Filter()`.

## Troubleshooting

### Common Issues
1. **Constraint Violation Errors**: Review existing data before adding constraints
2. **Performance Impact**: Monitor constraint evaluation performance
3. **Cross-Database Syntax**: Use `IfDatabase()` for provider-specific syntax

## See Also
- [Foreign Keys](./foreign-keys.md) - Referential integrity constraints
- [Indexes](./indexes.md) - Index-backed constraint performance
- [Execute SQL](../operations/execute-sql.md) - Custom constraint implementation
