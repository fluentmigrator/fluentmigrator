# Columns

This comprehensive guide covers all aspects of column management in FluentMigrator, including data types, modifiers, constraints, and best practices for working with database columns across different providers.

## Column Operations

### Adding Columns to Existing Tables

<<< @/examples/columns/AddColumns.cs#AddColumns

If the table already has rows, a NOT NULL column needs a default value, as `CreatedAt` has here, or [`SetExistingRowsTo`](#setting-initial-values-for-existing-rows).

### Modifying Existing Columns

<<< @/examples/columns/ModifyColumns.cs#ModifyColumns

### Removing Columns

<<< @/examples/columns/RemoveColumns.cs#RemoveColumns

## Data Types

Each provider supports a variety of data types. Below are examples of commonly used types in FluentMigrator.

To see the full list of supported data types, refer to the provider specific documentation in the **Database Providers** section. If a provider has no type for a column, such as `AsXml()` on MySQL or SQLite, the migration fails with a `NotSupportedException`.

<<< @/examples/columns/DataTypes.cs#DataTypes

## Nullability and Defaults

A column that you create is NOT NULL unless you call `Nullable()`.

<<< @/examples/columns/NullabilityAndDefaults.cs#NullabilityAndDefaults

## Identity and Primary Keys

<<< @/examples/columns/PrimaryKeys.cs#PrimaryKeys

## Indexing

<<< @/examples/columns/ColumnIndexes.cs#ColumnIndexes

`Unique()` already creates an index, so don't call `Indexed()` on the same column. Both indexes would get the same default name, and the migration would fail.

## Computed Columns

The expression goes into the SQL as you write it. FluentMigrator quotes column names, so on PostgreSQL an expression has to quote names with capital letters too, as the second example does.

### Basic Computed Column

This example is for SQL Server, which allows a NOT NULL computed column only if it is persisted, so don't call `NotNullable()` on one that isn't:

<<< @/examples/columns/ComputedColumn.cs#ComputedColumn

### Persisted Computed Column

<<< @/examples/columns/StoredComputedColumn.cs#StoredComputedColumn

### Changing a Computed Column on SQL Server

SQL Server can't alter a computed column. In `LOOSE` compatibility mode, the default, `Alter.Column(...).Computed(...)` drops the column and creates it again with the new expression, so:

- The column moves to the end of the table, and a description that the migration doesn't set again is lost.
- If an index or a constraint uses the column, the migration fails. Delete the index or constraint first, and create it again afterwards.
- If the column isn't computed yet, the migration fails, because dropping the column would delete its values. Delete it yourself and create it again.

In `STRICT` compatibility mode, it throws a `DatabaseOperationNotSupportedException`.

## Documentation and Descriptions

FluentMigrator provides several methods to document columns and tables, allowing you to add metadata that can be stored in the database (depending on provider support).

### Basic Column Description

Use `WithColumnDescription` to add a primary description for a column:

<<< @/examples/columns/ColumnDescriptions.cs#ColumnDescriptions

### Additional Column Descriptions

Use `WithColumnAdditionalDescription` to add named metadata beyond the primary description:

<<< @/examples/columns/AdditionalDescriptions.cs#AdditionalDescriptions

### Multiple Additional Descriptions

Use `WithColumnAdditionalDescriptions` to add multiple metadata entries at once:

<<< @/examples/columns/DescriptionDictionary.cs#DescriptionDictionary

### Database Provider Support

Column descriptions are supported by different databases with varying storage mechanisms:

| Provider      | Storage Method                                    | Notes                                         |
|---------------|---------------------------------------------------|-----------------------------------------------|
| SQL Server    | Extended Properties                               | `MS_Description`; see below for `Alter.Column` |
| PostgreSQL    | `COMMENT ON COLUMN`                               | Native comment support                        |
| Oracle        | `COMMENT ON COLUMN`                               | Native comment support                        |
| MySQL         | Column `COMMENT`                                  | Native comment support                        |
| Snowflake     | `COMMENT ON COLUMN`, or `COMMENT` in `ALTER COLUMN` | Native comment support                      |
| Redshift      | `COMMENT ON COLUMN`                               | Native comment support                        |
| SAP HANA      | `COMMENT ON COLUMN`                               | Native comment support                        |
| Firebird, Db2 | Not supported                                     | Descriptions are ignored                      |
| SQLite        | Not supported                                     | Descriptions are ignored                      |

A column's additional descriptions are stored with its description, in the same comment, one per line (`\n` on every OS):
`Description:<description>`, then `<name>:<value>` for each. On SQL Server, `Alter.Column(...)` and
`Alter.Table(...).AlterColumn(...)` instead store each one as an extended property of its own, `MS_<name>`.

Every way of declaring a column carries its descriptions: `Create.Table(...).WithColumn(...)`, `Create.Column(...)`,
`Alter.Table(...).AddColumn(...)`, `Alter.Table(...).AlterColumn(...)` and `Alter.Column(...)`.

### Advanced Description Patterns

<<< @/examples/columns/DescriptionPatterns.cs#DescriptionPatterns

## Setting Initial Values for Existing Rows

When adding new columns to existing tables with data, you may need to populate the new column with initial values for existing rows. The `SetExistingRowsTo` method provides this functionality.

### Basic Usage

<<< @/examples/columns/ExistingRows.cs#ExistingRows

### With Nullable Columns

<<< @/examples/columns/ExistingRowsNullable.cs#ExistingRowsNullable

### Database-Specific Handling

<<< @/examples/columns/ExistingRowsByDatabase.cs#ExistingRowsByDatabase

### Complex Value Assignment

<<< @/examples/columns/ExistingRowsCalculated.cs#ExistingRowsCalculated

### Important Notes

- `SetExistingRowsTo` only works when **creating** new columns. When you alter an existing column, it does nothing
- FluentMigrator adds the column as nullable, updates all existing rows with the value, and then makes the column NOT NULL if you called `NotNullable()`
- The value is for existing rows only. New rows don't get it, so use `WithDefaultValue()` for those
- The value provided must be compatible with the column's data type
- Consider using database-specific logic when dealing with different database providers that have varying limitations

## Database-Specific Column Features

Different database providers offer specialized column features and extensions:

### SQL Server Specific
`Create.Table` has two more modifiers for columns, in the `FluentMigrator.Extensions.SqlServer` package:

- **SPARSE columns**: `Sparse()` stores NULLs without using space (SQL Server 2008 and later). Call `Nullable()` too; without
  it, `Sparse()` does nothing
- **ROWGUIDCOL columns**: `RowGuid()` marks the GUID column that identifies a row, for example for replication

<<< @/examples/columns/SparseAndRowGuid.cs#SparseAndRowGuid

### Oracle Specific
- **Sequences Integration**: Advanced sequence usage with columns - [Oracle Provider](../providers/oracle.md)

## See Also
- [Data Types Reference](../operations/create-tables.md#column-types)
- [Constraints](./constraints.md) - Column constraints and validation
- [Foreign Keys](./foreign-keys.md) - Referential integrity
- [Indexes](./indexes.md) - Column indexing strategies

## Best Practices

### Data Type Selection
- Use appropriate precision for `DECIMAL` types: `AsDecimal(10, 2)` for currency
- Consider `VARCHAR` length limits across different database providers
- Use `AsAnsiString()` for non-Unicode strings when appropriate
- Choose `AsInt32()` vs `AsInt64()` based on expected data range

### Nullability Guidelines
- Make columns `NotNullable()` when business logic requires values
- Specify explicitly `Nullable()` for optional fields
- Provide appropriate `WithDefaultValue()` for NOT NULL columns
- Use `SystemMethods.CurrentDateTime` for timestamp defaults
- Consider database-specific defaults with `IfDatabase()` conditionals

### Performance Considerations
- Use `Indexed()` for frequently queried columns
- Avoid over-indexing - each index has maintenance overhead
- Consider composite indexes for multi-column queries (see [Indexes](/basics/indexes.md))
- Use appropriate string lengths to optimize storage and performance

### Cross-Database Compatibility
- Test data types across all target database providers
- Use `AsCustom()` with `IfDatabase()` for provider-specific types
- Be aware of different NULL handling across providers, especially with unique constraints
- Consider maximum identifier lengths for different databases (for example, 30 bytes in Oracle 12.1 and earlier)
