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

namespace DocsExamples.Maintenance.Stages;

#region RequirePrimaryKeys
using System;

using FluentMigrator;

[Maintenance(MigrationStage.AfterEach)]
public class RequirePrimaryKeys : ForwardOnlyMigration
{
    public override void Up()
    {
        Execute.WithConnection((connection, transaction) =>
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"
                SELECT MIN(t.TABLE_NAME)
                FROM INFORMATION_SCHEMA.TABLES t
                WHERE t.TABLE_TYPE = 'BASE TABLE'
                    AND t.TABLE_SCHEMA IN ('dbo', 'public')
                    AND t.TABLE_NAME <> 'VersionInfo'
                    AND NOT EXISTS (
                        SELECT 1
                        FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS c
                        WHERE c.TABLE_SCHEMA = t.TABLE_SCHEMA
                            AND c.TABLE_NAME = t.TABLE_NAME
                            AND c.CONSTRAINT_TYPE = 'PRIMARY KEY')";

            if (command.ExecuteScalar() is string table)
            {
                throw new InvalidOperationException($"The table {table} has no primary key");
            }
        });
    }
}
#endregion RequirePrimaryKeys
