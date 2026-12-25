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

namespace DocsExamples.WithConnection.DatabaseSpecific;

#region DatabaseSpecific
using FluentMigrator;

[Migration(20240101004)]
public class DatabaseSpecificMigration : Migration
{
    public override void Up()
    {
        IfDatabase(ProcessorIdConstants.SqlServer).Execute.WithConnection((connection, transaction) =>
        {
            // SQL Server specific operations
            var command = connection.CreateCommand();
            command.Transaction = transaction;
            // Rolling back the migration doesn't undo this statement
            command.CommandText = "UPDATE STATISTICS Users WITH FULLSCAN";
            command.CommandTimeout = 600; // in seconds
            command.ExecuteNonQuery();
        });

        IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.WithConnection((connection, transaction) =>
        {
            // PostgreSQL specific operations
            var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "CREATE EXTENSION IF NOT EXISTS \"uuid-ossp\"";
            command.ExecuteNonQuery();
        });
    }

    public override void Down()
    {
        // Reverse operations if necessary
    }
}
#endregion DatabaseSpecific
