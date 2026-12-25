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

namespace DocsExamples.WithConnection.PreparedCommand;

using System;
using System.Data;

using FluentMigrator;

[Migration(1)]
public class PreparedCommandMigration : Migration
{
    public static string[] Values { get; set; } = [];

    public override void Up()
    {
        var values = Values;

        #region PreparedCommand
        // Good: Reuse command objects when possible
        Execute.WithConnection((connection, transaction) =>
        {
            var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO Tags (Name) VALUES (@value)";

            var parameter = command.CreateParameter();
            parameter.ParameterName = "@value";
            // Prepare() needs the type, and SQL Server also the size. Use the column's size
            parameter.DbType = DbType.String;
            parameter.Size = 100;
            command.Parameters.Add(parameter);

            // Prepare once, execute many times
            command.Prepare();

            foreach (var value in values)
            {
                // SQL Server would cut the value off without an error
                if (value.Length > parameter.Size)
                {
                    throw new InvalidOperationException($"'{value}' is longer than {parameter.Size} characters");
                }

                parameter.Value = value;
                command.ExecuteNonQuery();
            }
        });
        #endregion PreparedCommand
    }

    public override void Down()
    {
    }
}
