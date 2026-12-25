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

namespace DocsExamples.WithConnection.BasicExample;

#region BasicExample
using System;

using FluentMigrator;

[Migration(20240101001)]
public class ExampleMigration : Migration
{
    public override void Up()
    {
        Execute.WithConnection((connection, transaction) =>
        {
            var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "SELECT COUNT(*) FROM Users WHERE Active = 1";

            // COUNT(*) is an int on SQL Server and a long on most other databases
            var activeUserCount = Convert.ToInt32(command.ExecuteScalar());

            // Use the result for conditional logic
            if (activeUserCount > 1000)
            {
                var updateCommand = connection.CreateCommand();
                updateCommand.Transaction = transaction;
                updateCommand.CommandText = "UPDATE Settings SET MaxUsers = @count";

                var parameter = updateCommand.CreateParameter();
                parameter.ParameterName = "@count";
                parameter.Value = activeUserCount * 2;
                updateCommand.Parameters.Add(parameter);

                updateCommand.ExecuteNonQuery();
            }
        });
    }

    public override void Down()
    {
        // Reverse the operation if needed
        Execute.WithConnection((connection, transaction) =>
        {
            var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "UPDATE Settings SET MaxUsers = 1000";
            command.ExecuteNonQuery();
        });
    }
}
#endregion BasicExample
