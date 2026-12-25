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

namespace DocsExamples.WithConnection.StoredProcedure;

#region StoredProcedure
using System;
using System.Data;

using FluentMigrator;

[Migration(20240101003)]
public class StoredProcedureMigration : Migration
{
    public override void Up()
    {
        // Create the stored procedure first
        Execute.Sql(@"
            CREATE PROCEDURE ComplexDataMigration
                @BatchSize INT = 1000,
                @ProcessedCount INT OUTPUT
            AS
            BEGIN
                -- Complex stored procedure logic here
                SET @ProcessedCount = @@ROWCOUNT;
            END
        ");

        // Execute the stored procedure with output parameters
        Execute.WithConnection((connection, transaction) =>
        {
            var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "ComplexDataMigration";
            command.CommandType = CommandType.StoredProcedure;

            var batchSizeParam = command.CreateParameter();
            batchSizeParam.ParameterName = "@BatchSize";
            batchSizeParam.Value = 500;
            command.Parameters.Add(batchSizeParam);

            var processedCountParam = command.CreateParameter();
            processedCountParam.ParameterName = "@ProcessedCount";
            processedCountParam.Direction = ParameterDirection.Output;
            processedCountParam.DbType = DbType.Int32;
            command.Parameters.Add(processedCountParam);

            command.ExecuteNonQuery();

            var processedCount = (int)processedCountParam.Value;
            Console.WriteLine($"Processed {processedCount} records");
        });
    }

    public override void Down()
    {
        Execute.Sql("DROP PROCEDURE ComplexDataMigration");
    }
}
#endregion StoredProcedure
