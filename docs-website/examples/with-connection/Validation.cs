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

namespace DocsExamples.WithConnection.Validation;

#region Validation
using System;

using FluentMigrator;

[Migration(20240101005)]
public class ValidatedMigration : Migration
{
    public override void Up()
    {
        Execute.WithConnection((connection, transaction) =>
        {
            try
            {
                // Check if data meets requirements
                var validationCommand = connection.CreateCommand();
                validationCommand.Transaction = transaction;
                validationCommand.CommandText = @"
                    SELECT COUNT(*)
                    FROM Users
                    WHERE Email IS NULL OR Email = ''";

                var invalidCount = Convert.ToInt32(validationCommand.ExecuteScalar());

                if (invalidCount > 0)
                {
                    throw new InvalidOperationException(
                        $"Cannot proceed with migration: {invalidCount} users have invalid emails");
                }

                // Proceed with the actual migration
                var migrationCommand = connection.CreateCommand();
                migrationCommand.Transaction = transaction;
                migrationCommand.CommandText = @"
                    UPDATE Users
                    SET EmailVerified = 0
                    WHERE EmailVerified IS NULL";

                migrationCommand.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                // Log the error or perform cleanup
                Console.WriteLine($"Migration failed: {ex.Message}");
                throw; // Re-throw to rollback the transaction
            }
        });
    }

    public override void Down()
    {
        // Leave EmailVerified alone: clearing it would also affect users who had a value before the migration
    }
}
#endregion Validation
