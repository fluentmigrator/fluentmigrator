// Copyright (c) 2024, Fluent Migrator Project
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

namespace DocsExamples.InProcess.ErrorHandling;

using System;

using FluentMigrator;
using FluentMigrator.Exceptions;
using FluentMigrator.Runner;

using Microsoft.Data.SqlClient;

public static class MigrationErrors
{
    public static void Basic(IMigrationRunner runner)
    {
        #region ErrorHandling
        try
        {
            runner.MigrateUp();
            Console.WriteLine("Migrations completed successfully");
        }
        catch (FluentMigratorException ex)
        {
            // Found by FluentMigrator: no migrations, no connection, an invalid migration, ...
            Console.WriteLine($"FluentMigrator can't run the migrations: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            // Raised by the database, or by the code of a migration
            Console.WriteLine($"Migration failed: {ex.Message}");
            Console.WriteLine($"Cause: {ex.GetBaseException().Message}");
            throw;
        }
        #endregion ErrorHandling
    }

    public static void Details(IMigrationRunner runner)
    {
        #region DatabaseError
        try
        {
            runner.MigrateUp();
        }
        // The runner wraps the error of a statement, but not one from your own code in Execute.WithConnection
        catch (Exception ex) when ((ex as SqlException ?? ex.InnerException) is SqlException error)
        {
            Console.WriteLine($"SQL Server error {error.Number}, line {error.LineNumber}: {error.Message}");
            throw;
        }
        #endregion DatabaseError
    }
}

[Migration(20241211100500)]
public class FailingMigration : Migration
{
    public override void Up() => Execute.Sql("DROP TABLE DoesNotExist");

    public override void Down()
    {
    }
}
