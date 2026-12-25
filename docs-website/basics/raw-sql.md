# Raw SQL Helper

FluentMigrator provides a RawSql helper class that allows you to embed SQL expressions within structured operations like Insert and Update.
Starting with [version 7.0.0](https://github.com/fluentmigrator/fluentmigrator/releases/tag/v7.0.0), RawSql.Insert can also be used in SET and WHERE clauses for Update and Delete operations.

Where an example doesn't name a database or use `IfDatabase`, its SQL is for SQL Server.

## RawSql Helper for Insert Operations

### Basic RawSql.Insert Usage

When you need to use database functions in insert operations, `RawSql.Insert()` allows you to embed SQL expressions:

<<< @/examples/raw-sql/BasicInsert.cs#BasicInsert

### Database-Specific Functions

#### SQL Server Functions
<<< @/examples/raw-sql/SqlServerFunctions.cs#SqlServerFunctions

#### PostgreSQL Functions
<<< @/examples/raw-sql/PostgreSqlFunctions.cs#PostgreSqlFunctions

#### MySQL Functions
<<< @/examples/raw-sql/MySqlFunctions.cs#MySqlFunctions

### Cross-Database Insert Examples

<<< @/examples/raw-sql/CrossDatabaseInsert.cs#CrossDatabaseInsert

## RawSql in Update and Delete Operations (v7.0.0+)

Starting with [FluentMigrator v7.0.0](https://github.com/fluentmigrator/fluentmigrator/releases/tag/v7.0.0), `RawSql.Insert()` can be used in SET and WHERE clauses for Update and Delete operations.

### Update Operations with RawSql

#### Using RawSql in SET clauses

<<< @/examples/raw-sql/UpdateSet.cs#UpdateSet

#### Using RawSql in WHERE clauses

<<< @/examples/raw-sql/UpdateWhere.cs#UpdateWhere

### Delete Operations with RawSql

#### Using RawSql in WHERE clauses for Delete

A delete has no `Where()`. Its conditions go in `Row()`, which deletes every row that matches all of them:

<<< @/examples/raw-sql/DeleteWhere.cs#DeleteWhere

#### Complex Delete Conditions

<<< @/examples/raw-sql/DeleteConditions.cs#DeleteConditions

## Advanced RawSql Patterns

### Combining RawSql with Conditional Logic

<<< @/examples/raw-sql/ConditionalLogic.cs#ConditionalLogic

### Data Transformation with RawSql

<<< @/examples/raw-sql/DataTransformation.cs#DataTransformation

## Best Practices and Limitations

### When to Use RawSql

**✅ Good uses:**
- Database function calls (timestamps, GUIDs, user functions)
- Mathematical calculations
- String transformations
- Date/time operations
- Conditional expressions that can't be expressed in the fluent API

**❌ Avoid for:**
- Complex logic (use Execute.Sql instead)
- Multi-statement operations
- Operations that vary significantly between databases without conditional wrapping

### Cross-Database Compatibility

<<< @/examples/raw-sql/DatabaseDifferences.cs#DatabaseDifferences

### Performance Considerations

<<< @/examples/raw-sql/Performance.cs#Performance
