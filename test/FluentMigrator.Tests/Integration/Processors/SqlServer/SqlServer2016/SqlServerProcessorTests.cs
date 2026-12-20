#region License
//
// Copyright (c) 2018, Fluent Migrator Project
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//   http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
#endregion

using System.IO;
using System.Linq;

using FluentMigrator.Expressions;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Logging;
using FluentMigrator.Tests.Helpers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Processors.SqlServer.SqlServer2016
{
    [TestFixture]
    [Category("Integration")]
    [Category("SqlServer2016")]
    public class SqlServerProcessorTests : SqlServerIntegrationTests
    {
        /// <summary>
        /// The output of a connected run is the script a preview writes (#2529): the same statements, with the header's
        /// <c>SET XACT_ABORT ON;</c> before the first transaction. Only the comments differ, because a connected run also
        /// says when it begins and commits its ADO.NET transaction.
        /// </summary>
        [Test]
        public void AConnectedRunWritesTheStatementsAPreviewWrites()
        {
            var connected = Statements(RunOneTransaction(preview: false));
            var preview = Statements(RunOneTransaction(preview: true));

            connected.ShouldBe(preview);
            connected.ShouldBe(new[] { "SET XACT_ABORT ON;", "BEGIN TRANSACTION;", "SELECT 1;", "COMMIT TRANSACTION;" });
        }

        private string RunOneTransaction(bool preview)
        {
            var output = new StringWriter();

            using (var serviceProvider = CreateProcessorServices(
                       services =>
                       {
                           services.AddSingleton<ILoggerProvider>(new SqlScriptFluentMigratorLoggerProvider(output));
                           if (preview)
                           {
                               services.ConfigureRunner(r => r.AsGlobalPreview());
                           }
                       }))
            using (var scope = serviceProvider.CreateScope())
            {
                var processor = scope.ServiceProvider.GetRequiredService<IMigrationProcessor>();
                processor.BeginTransaction();
                processor.Execute("SELECT 1;");
                processor.CommitTransaction();
            }

            return output.ToString();
        }

        private static string[] Statements(string script)
        {
            return script.Split('\n')
                .Select(line => line.Trim())
                .Where(line => line.Length > 0 && !line.StartsWith("/*"))
                .ToArray();
        }

        [Test]
        public void CallingColumnExistsReturnsFalseIfColumnExistsInDifferentSchema()
        {
            using (var table = new SqlServerTestTable(Processor, "test_schema", "id int"))
                Processor.ColumnExists("test_schema2", table.Name, "id").ShouldBeFalse();
        }

        [Test]
        public void CallingConstraintExistsReturnsFalseIfConstraintExistsInDifferentSchema()
        {
            using (var table = new SqlServerTestTable(Processor, "test_schema", "id int",
                "wibble int CONSTRAINT c1 CHECK(wibble > 0)"))
                Processor.ConstraintExists("test_schema2", table.Name, "c1").ShouldBeFalse();
        }

        [Test]
        public void CallingTableExistsReturnsFalseIfTableExistsInDifferentSchema()
        {
            using (var table = new SqlServerTestTable(Processor, "test_schema", "id int"))
                Processor.TableExists("test_schema2", table.Name).ShouldBeFalse();
        }

        [Test]
        public void CallingProcessWithPerformDbOperationExpressionWhenInPreviewOnlyModeWillNotMakeDbChanges()
        {
            var output = new StringWriter();

            bool tableExists;

            var serviceProvider = CreateProcessorServices(
                services => services
                    .AddSingleton<ILoggerProvider>(new SqlScriptFluentMigratorLoggerProvider(output))
                    .ConfigureRunner(r => r.AsGlobalPreview()));
            using (serviceProvider)
            {
                using (var scope = serviceProvider.CreateScope())
                {
                    var processor = scope.ServiceProvider.GetRequiredService<IMigrationProcessor>();
                    try
                    {
                        var expression =
                            new PerformDBOperationExpression
                            {
                                Operation = (con, trans) =>
                                {
                                    var command = con.CreateCommand();
                                    command.CommandText = "CREATE TABLE ProcessTestTable (test int NULL) ";
                                    command.Transaction = trans;

                                    command.ExecuteNonQuery();
                                }
                            };

                        processor.BeginTransaction();
                        processor.Process(expression);

                        tableExists = processor.TableExists("", "ProcessTestTable");
                    }
                    finally
                    {
                        processor.RollbackTransaction();
                    }
                }
            }

            tableExists.ShouldBeFalse();

            output.ToString().ShouldBeScript(@"/* Run this script with sqlcmd -b, or with :on error exit in SQLCMD mode, so that it stops at the first error. SET XACT_ABORT ON rolls the open transaction back on an error, but SSMS and sqlcmd without -b go on with the next batch, outside any transaction. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
/* Performing DB Operation */
ROLLBACK TRANSACTION;
");
        }
    }
}
