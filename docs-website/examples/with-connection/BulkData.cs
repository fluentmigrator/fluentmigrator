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

namespace DocsExamples.WithConnection.BulkData;

#region BulkData
using System;
using System.Collections.Generic;
using System.Data;

using FluentMigrator;

[Migration(20240101002)]
public class BulkDataMigration : Migration
{
    // SQL Server allows about 2,100 parameters per command, and each row uses three
    private const int BatchSize = 500;

    public override void Up()
    {
        Execute.WithConnection((connection, transaction) =>
        {
            var maxIdCommand = connection.CreateCommand();
            maxIdCommand.Transaction = transaction;
            maxIdCommand.CommandText = "SELECT COALESCE(MAX(Id), 0) FROM OldUsers";
            var maxId = Convert.ToInt64(maxIdCommand.ExecuteScalar());

            // Each batch covers a range of IDs, which start at 1
            for (long lastId = 0; lastId < maxId; lastId += BatchSize)
            {
                var users = ReadUsers(connection, transaction, lastId);

                if (users.Count > 0)
                {
                    InsertUsers(connection, transaction, users);
                }
            }
        });
    }

    private static List<(object Id, string Name, object Email)> ReadUsers(
        IDbConnection connection, IDbTransaction transaction, long lastId)
    {
        var users = new List<(object Id, string Name, object Email)>();

        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT Id, Name, Email FROM OldUsers WHERE Id > @lastId AND Id <= @endId";
        AddParameter(command, "@lastId", lastId);
        AddParameter(command, "@endId", lastId + BatchSize);

        // Close the reader before inserting: most drivers can't run another command while it is open
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                // Process the row in C#. This example normalizes its Unicode characters
                var name = ((string)reader["Name"]).Normalize();

                users.Add((reader["Id"], name, reader["Email"]));
            }
        }

        return users;
    }

    private static void InsertUsers(
        IDbConnection connection, IDbTransaction transaction, List<(object Id, string Name, object Email)> users)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        AddParameter(command, "@created", DateTime.UtcNow);

        // Insert the whole batch with one command
        var rows = new List<string>();
        for (var i = 0; i < users.Count; i++)
        {
            rows.Add($"(@id{i}, @name{i}, @email{i}, @created)");
            AddParameter(command, $"@id{i}", users[i].Id);
            AddParameter(command, $"@name{i}", users[i].Name);
            AddParameter(command, $"@email{i}", users[i].Email);
        }

        command.CommandText =
            "INSERT INTO NewUsers (LegacyId, FullName, EmailAddress, CreatedDate) VALUES " + string.Join(", ", rows);
        command.ExecuteNonQuery();
    }

    private static void AddParameter(IDbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    public override void Down()
    {
        // Only this migration sets LegacyId, so this keeps all other users
        Execute.Sql("DELETE FROM NewUsers WHERE LegacyId IS NOT NULL");
    }
}
#endregion BulkData
