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

namespace DocsExamples.WithConnection.Logging;

using System;

using FluentMigrator;

[Migration(1)]
public class LoggingMigration : Migration
{
    public override void Up()
    {
        #region Logging
        Execute.WithConnection((connection, transaction) =>
        {
            Console.WriteLine("Starting complex migration...");

            try
            {
                // Your complex logic here
                Console.WriteLine("Migration completed successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Migration failed: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                throw;
            }
        });
        #endregion Logging
    }

    public override void Down()
    {
    }
}
