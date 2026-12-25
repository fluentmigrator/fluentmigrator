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

namespace DocsExamples.WithConnection.Portability;

using FluentMigrator;

[Migration(1)]
public class PortabilityMigration : Migration
{
    public override void Up()
    {
        #region Portability
        Execute.WithConnection((connection, transaction) =>
        {
            var sql = "SELECT 1"; // Standard SQL

            // Avoid database-specific syntax unless necessary
            if (connection.GetType().Name.Contains("SqlConnection"))
            {
                sql = "SELECT @@VERSION"; // SQL Server specific
            }
            else if (connection.GetType().Name.Contains("NpgsqlConnection"))
            {
                sql = "SELECT version()"; // PostgreSQL specific
            }

            var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;

            var result = command.ExecuteScalar();
        });
        #endregion Portability
    }

    public override void Down()
    {
    }
}
