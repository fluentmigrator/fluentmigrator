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

using System;
using System.Data;
using System.IO;

using FirebirdSql.Data.FirebirdClient;

using FluentMigrator.Exceptions;
using FluentMigrator.Expressions;
using FluentMigrator.Model;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Generators.Firebird;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Logging;
using FluentMigrator.Runner.Processors.Firebird;
using FluentMigrator.Tests.Helpers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Processors.Firebird
{
    [TestFixture]
    [Category("Integration")]
    [Category("Firebird")]
    public class FirebirdProcessorTests
    {
        private readonly FirebirdLibraryProber _prober = new FirebirdLibraryProber();
        private TemporaryDatabase _temporaryDatabase;

        private ServiceProvider ServiceProvider { get; set; }
        private IServiceScope ServiceScope { get; set; }
        private FirebirdProcessor Processor { get; set; }
        private FirebirdQuoter Quoter {get; set; }

        [Test]
        public void CanReadData()
        {
            using (var table = new FirebirdTestTable(Processor, "id int"))
            {
                Processor.CheckTable(table.Name);
                AddTestData(table);

                using (DataSet ds = Processor.Read("SELECT * FROM {0}", Quoter.QuoteTableName(table.Name)))
                {
                    ds.ShouldNotBeNull();
                    ds.Tables.Count.ShouldBe(1);
                    ds.Tables[0].Rows.Count.ShouldBe(3);
                    ds.Tables[0].Rows[2][0].ShouldBe(2);
                }
            }
        }

        [Test]
        public void CanReadTableData()
        {
            using (var table = new FirebirdTestTable(Processor, "id int"))
            {
                Processor.CheckTable(table.Name);
                AddTestData(table);

                using (DataSet ds = Processor.ReadTableData(null, table.Name))
                {
                    ds.ShouldNotBeNull();
                    ds.Tables.Count.ShouldBe(1);
                    ds.Tables[0].Rows.Count.ShouldBe(3);
                    ds.Tables[0].Rows[2][0].ShouldBe(2);
                }
            }
        }

        [Test]
        public void AddingACheckLeavesExistingRowsUnvalidatedAndEnforcesNewRows()
        {
            using var table = new FirebirdTestTable(Processor, "id int");
            var tableName = Quoter.QuoteTableName(table.Name);
            Processor.Execute($"INSERT INTO {tableName} (id) VALUES (0)");

            new CreateCheckConstraintExpression
            {
                Constraint =
                {
                    ConstraintName = "PositiveId",
                    TableName = table.Name,
                    Condition = "id > 0",
                    NoCheck = true,
                },
            }.ExecuteWith(Processor);

            var exception = Should.Throw<Exception>(() => Processor.Execute($"INSERT INTO {tableName} (id) VALUES (0)"));
            Assert.That(exception.InnerException.ShouldBeOfType<FbException>().Message, Does.Contain("POSITIVEID").IgnoreCase);
        }

        [Test]
        public void ChangingACheckConditionExecutesBothStatements()
        {
            using var table = new FirebirdTestTable(Processor, "code varchar(16)");
            var tableName = Quoter.QuoteTableName(table.Name);
            var constraint = new CheckConstraintDefinition
            {
                ConstraintName = "ValidCode",
                TableName = table.Name,
                Condition = "code = 'first'",
            };
            new CreateCheckConstraintExpression { Constraint = constraint }.ExecuteWith(Processor);

            new AlterCheckConstraintExpression
            {
                Action = CheckConstraintAction.ChangeCondition,
                Constraint =
                {
                    ConstraintName = constraint.ConstraintName,
                    TableName = table.Name,
                    Condition = "code = 'one;two'",
                },
            }.ExecuteWith(Processor);

            Processor.Execute($"INSERT INTO {tableName} (code) VALUES ('one;two')");
            var exception = Should.Throw<Exception>(() => Processor.Execute($"INSERT INTO {tableName} (code) VALUES ('first')"));
            Assert.That(exception.InnerException.ShouldBeOfType<FbException>().Message, Does.Contain("VALIDCODE").IgnoreCase);
        }

        [Test]
        public void LooseModeKeepsTheExistingCheckWhenTheReplacementIsUnsupported()
        {
            using var table = new FirebirdTestTable(Processor, "id int");
            var tableName = Quoter.QuoteTableName(table.Name);

            new CreateCheckConstraintExpression
            {
                Constraint =
                {
                    ConstraintName = "PositiveId",
                    TableName = table.Name,
                    Condition = "id > 0",
                },
            }.ExecuteWith(Processor);

            var replacement = new AlterCheckConstraintExpression
            {
                Action = CheckConstraintAction.ChangeCondition,
                Constraint =
                {
                    ConstraintName = "PositiveId",
                    TableName = table.Name,
                    Condition = "id > 1",
                    Enabled = false,
                },
            };

            Assert.Throws<DatabaseOperationNotSupportedException>(() => replacement.ExecuteWith(Processor));
            Processor.Execute($"INSERT INTO {tableName} (id) VALUES (1)");

            var exception = Should.Throw<Exception>(() => Processor.Execute($"INSERT INTO {tableName} (id) VALUES (0)"));
            Assert.That(exception.InnerException.ShouldBeOfType<FbException>().Message, Does.Contain("POSITIVEID").IgnoreCase);
        }

        private void AddTestData(FirebirdTestTable table)
        {
            if (table.Connection.State != ConnectionState.Open)
                table.Connection.Open();

            for (int i = 0; i < 3; i++)
            {
                using (var cmd = table.Connection.CreateCommand())
                {
                    cmd.Transaction = table.Transaction;
                    cmd.CommandText = string.Format("INSERT INTO {0} (id) VALUES ({1})", Quoter.QuoteTableName(table.Name), i);
                    cmd.ExecuteNonQuery();
                }
            }

            Processor.AutoCommit();
        }

        [Test]
        public void CanReadDataWithSchema()
        {
            using (var table = new FirebirdTestTable(Processor, "id int"))
            {
                Processor.CheckTable(table.Name);
                AddTestData(table);

                using (DataSet ds = Processor.Read("SELECT * FROM {0}", Quoter.QuoteTableName(table.Name)))
                {
                    ds.ShouldNotBeNull();
                    ds.Tables.Count.ShouldBe(1);
                    ds.Tables[0].Rows.Count.ShouldBe(3);
                    ds.Tables[0].Rows[2][0].ShouldBe(2);
                }
            }
        }

        [Test]
        public void CanReadTableDataWithSchema()
        {
            using (var table = new FirebirdTestTable(Processor, "id int"))
            {
                Processor.CheckTable(table.Name);
                AddTestData(table);

                using (var ds = Processor.ReadTableData("TestSchema", table.Name))
                {
                    ds.ShouldNotBeNull();
                    ds.Tables.Count.ShouldBe(1);
                    ds.Tables[0].Rows.Count.ShouldBe(3);
                    ds.Tables[0].Rows[2][0].ShouldBe(2);
                }
            }
        }

        [Test]
        public void CanCreateAndDropSequenceWithExistCheck()
        {
            Processor.SequenceExists("", "Sequence").ShouldBeFalse();
            using (new FirebirdTestTable(Processor, "id int"))
            {
                Processor.Process(new CreateSequenceExpression
                {
                    Sequence = { Name = "Sequence" }
                });

                Processor.SequenceExists("", "\"Sequence\"").ShouldBeTrue();
                Processor.SequenceExists("", "Sequence").ShouldBeTrue();

                Processor.Process(new DeleteSequenceExpression { SequenceName = "Sequence" });

                Processor.SequenceExists("", "\"Sequence\"").ShouldBeFalse();
                Processor.SequenceExists("", "Sequence").ShouldBeFalse();
            }
        }

        [Test]
        public void CanAlterSequence()
        {
            using (new FirebirdTestTable(Processor, "id int"))
            {
                Processor.Process(new CreateSequenceExpression
                {
                    Sequence = { Name = "Sequence", StartWith = 6 }
                });

                using (DataSet ds = Processor.Read("SELECT GEN_ID(\"Sequence\", 1) as generated_value FROM RDB$DATABASE"))
                {
                    ds.Tables[0].ShouldNotBeNull();
                    ds.Tables[0].Rows[0].ShouldNotBeNull();
                    ds.Tables[0].Rows[0]["generated_value"].ShouldBe(6); // First gen is the initial value
                }

                Processor.Process(new DeleteSequenceExpression { SequenceName = "Sequence" });

                Processor.SequenceExists(string.Empty, "\"Sequence\"").ShouldBeFalse();
                Processor.SequenceExists("", "Sequence").ShouldBeFalse();
            }
        }

        [Test]
        public void ConnectionlessSequenceScriptSetsTheStartValue()
        {
            Processor.Process(new CreateSequenceExpression { Sequence = { Name = "Live", StartWith = 6 } });

            // What a script made without a connection (--no-connection --preview) holds for the sequence, run
            // statement by statement as the creation script is.
            var script = new FirebirdGenerator(FirebirdOptions.StandardBehaviour()).Generate(new CreateSequenceExpression
            {
                Sequence = { Name = "Scripted", StartWith = 6 }
            });

            foreach (var statement in script.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries))
            {
                Processor.Execute(statement);
            }

            // After RESTART WITH 6, the next value is 6 on Firebird 4 and later, and 7 on older versions.
            var live = NextValue("Live");
            live.ShouldBeInRange(6, 7);
            NextValue("Scripted").ShouldBe(live);

            foreach (var name in new[] { "Live", "Scripted" })
            {
                Processor.Process(new DeleteSequenceExpression { SequenceName = name });
                Processor.SequenceExists("", name).ShouldBeFalse();
            }

            long NextValue(string sequence)
            {
                using (DataSet ds = Processor.Read($"SELECT GEN_ID({sequence}, 1) as generated_value FROM RDB$DATABASE"))
                {
                    return Convert.ToInt64(ds.Tables[0].Rows[0]["generated_value"]);
                }
            }
        }

        [Test]
        public void CallingSequenceExistsReturnsFalseIfSequenceDoesNotExist()
        {
            Processor.SequenceExists("", "DoesNotExist").ShouldBeFalse();
        }

        [Test]
        public void CanCreateTrigger()
        {
            using (var table = new FirebirdTestTable(Processor, "id int"))
            {
                Processor.Process(Processor.CreateTriggerExpression(table.Name, "TestTrigger", true, TriggerEvent.Insert, "as begin end"));
                Processor.TriggerExists(string.Empty, table.Name, "TestTrigger").ShouldBeTrue();
            }
        }

        [Test]
        public void CanDropTrigger()
        {
            using (var table = new FirebirdTestTable(Processor, "id int"))
            {
                Processor.Process(Processor.CreateTriggerExpression(table.Name, "TestTrigger", true, TriggerEvent.Insert, "as begin end"));
                Processor.TriggerExists(string.Empty, table.Name, "TestTrigger").ShouldBeTrue();

                Processor.Process(Processor.DeleteTriggerExpression(table.Name, "TestTrigger"));
                Processor.TriggerExists(string.Empty, table.Name, "TestTrigger").ShouldBeFalse();
            }
        }

        [Test]
        public void IdentityCanCreateIdentityColumn()
        {
            using (var table = new FirebirdTestTable(Processor, "bogus int"))
            {
                Processor.Process(new CreateColumnExpression
                {
                    TableName = table.Name,
                    Column = { Name = "id", IsIdentity = true, Type = DbType.Int64 }
                });
                Processor.ColumnExists(string.Empty, table.Name, "id").ShouldBeTrue();
                Processor.SequenceExists(string.Empty, string.Format("gen_{0}_id", table.Name)).ShouldBeTrue();
                Processor.TriggerExists(string.Empty, table.Name, string.Format("gen_id_{0}_id", table.Name)).ShouldBeTrue();
            }
        }

        [Test]
        public void IdentityCanDropIdentityColumn()
        {
            using (var table = new FirebirdTestTable(Processor, "bogus int"))
            {
                Processor.Process(new CreateColumnExpression
                {
                    TableName = table.Name,
                    Column = { Name = "id", IsIdentity = true, Type = DbType.Int64 }
                });
                Processor.ColumnExists(string.Empty, table.Name, "id").ShouldBeTrue();
                Processor.SequenceExists(string.Empty, string.Format("gen_{0}_id", table.Name)).ShouldBeTrue();
                Processor.TriggerExists(string.Empty, table.Name, string.Format("gen_id_{0}_id", table.Name)).ShouldBeTrue();

                Processor.Process(new DeleteColumnExpression
                {
                    TableName = table.Name,
                    ColumnNames = { "id" }
                });
                Processor.ColumnExists(string.Empty, table.Name, "id").ShouldBeFalse();
                Processor.SequenceExists(string.Empty, string.Format("gen_{0}_id", table.Name)).ShouldBeFalse();
                Processor.TriggerExists(string.Empty, table.Name, string.Format("gen_id_{0}_id", table.Name)).ShouldBeFalse();
            }
        }

        [Test]
        public void IdentityCanAlterColumnToIdentity()
        {
            using (var table = new FirebirdTestTable(Processor, "bogus int"))
            {
                Processor.Process(new CreateColumnExpression
                {
                    TableName = table.Name,
                    Column = { Name = "id", IsIdentity = false, Type = DbType.Int64 }
                });
                Processor.ColumnExists(string.Empty, table.Name, "id").ShouldBeTrue();
                Processor.SequenceExists(string.Empty, string.Format("gen_{0}_id", table.Name)).ShouldBeFalse();
                Processor.TriggerExists(string.Empty, table.Name, string.Format("gen_id_{0}_id", table.Name)).ShouldBeFalse();

                Processor.Process(new AlterColumnExpression
                {
                    TableName = table.Name,
                    Column = { Name = "id", IsIdentity = true, Type = DbType.Int64 }
                });
                Processor.ColumnExists(string.Empty, table.Name, "id").ShouldBeTrue();
                Processor.SequenceExists(string.Empty, string.Format("gen_{0}_id", table.Name)).ShouldBeTrue();
                Processor.TriggerExists(string.Empty, table.Name, string.Format("gen_id_{0}_id", table.Name)).ShouldBeTrue();
            }
        }

        [Test]
        public void IdentityCanAlterColumnToNotIdentity()
        {
            using (var table = new FirebirdTestTable(Processor, "bogus int"))
            {
                Processor.Process(new CreateColumnExpression
                {
                    TableName = table.Name,
                    Column = { Name = "id", IsIdentity = true, Type = DbType.Int64 }
                });
                Processor.ColumnExists(string.Empty, table.Name, "id").ShouldBeTrue();
                Processor.SequenceExists(string.Empty, string.Format("gen_{0}_id", table.Name)).ShouldBeTrue();
                Processor.TriggerExists(string.Empty, table.Name, string.Format("gen_id_{0}_id", table.Name)).ShouldBeTrue();

                Processor.Process(new AlterColumnExpression
                {
                    TableName = table.Name,
                    Column = { Name = "id", IsIdentity = false, Type = DbType.Int64 }
                });
                Processor.ColumnExists(string.Empty, table.Name, "id").ShouldBeTrue();
                Processor.SequenceExists(string.Empty, string.Format("gen_{0}_id", table.Name)).ShouldBeFalse();
                Processor.TriggerExists(string.Empty, table.Name, string.Format("gen_id_{0}_id", table.Name)).ShouldBeFalse();
            }
        }

        [Test]
        public void IdentityCanInsert()
        {
            using (var table = new FirebirdTestTable(Processor, "bogus int"))
            {
                Processor.Process(new CreateColumnExpression
                {
                    TableName = table.Name,
                    Column = { Name = "id", IsIdentity = true, Type = DbType.Int64, IsPrimaryKey = true }
                });

                var insert = new InsertDataExpression { TableName = table.Name };
                var item = new Model.InsertionDataDefinition();
                item.Add(new System.Collections.Generic.KeyValuePair<string, object>("BOGUS", 0));
                insert.Rows.Add(item);
                Processor.Process(insert);

                using (DataSet ds = Processor.ReadTableData(string.Empty, table.Name))
                {
                    ds.Tables.Count.ShouldBe(1);
                    ds.Tables[0].Rows.Count.ShouldBe(1);
                    ds.Tables[0].Rows[0]["BOGUS"].ShouldBe(0);
                    ds.Tables[0].Rows[0]["id"].ShouldBe(1);
                }
            }
        }

        [Test]
        public void IdentityCanInsertMultiple()
        {
            using (var table = new FirebirdTestTable(Processor, "bogus int"))
            {
                Processor.Process(new CreateColumnExpression
                {
                    TableName = table.Name,
                    Column = { Name = "id", IsIdentity = true, Type = DbType.Int64, IsPrimaryKey = true }
                });

                var insert = new InsertDataExpression { TableName = table.Name };
                var item = new Model.InsertionDataDefinition();
                item.Add(new System.Collections.Generic.KeyValuePair<string, object>("BOGUS", 0));
                insert.Rows.Add(item);

                //Process 5 times = insert 5 times
                Processor.Process(insert);
                Processor.Process(insert);
                Processor.Process(insert);
                Processor.Process(insert);
                Processor.Process(insert);

                using (DataSet ds = Processor.ReadTableData(string.Empty, table.Name))
                {
                    ds.Tables.Count.ShouldBe(1);
                    ds.Tables[0].Rows.Count.ShouldBe(5);
                    ds.Tables[0].Rows[0]["BOGUS"].ShouldBe(0);
                    ds.Tables[0].Rows[0]["id"].ShouldBe(1);
                    ds.Tables[0].Rows[1]["id"].ShouldBe(2);
                    ds.Tables[0].Rows[2]["id"].ShouldBe(3);
                    ds.Tables[0].Rows[3]["id"].ShouldBe(4);
                    ds.Tables[0].Rows[4]["id"].ShouldBe(5);
                }

            }
        }

        /// <summary>
        /// FirebirdGenerator has no transaction statements for scripts, and FirebirdProcessor opts out of scripted
        /// transactions (#2529), so preview writes a comment that says so (#2540) and the operation's comment.
        /// </summary>
        [Test]
        public void CallingProcessWithPerformDbOperationExpressionWhenInPreviewOnlyModeWillNotMakeDbChanges()
        {
            var output = new StringWriter();
            var services = FbDatabase.CreateFirebirdServices(_prober, out var temporaryDatabase)
                .ConfigureRunner(r => r.AsGlobalPreview())
                .AddSingleton<ILoggerProvider>(new SqlScriptFluentMigratorLoggerProvider(output));

            try
            {
                using (var serviceProvider = services.BuildServiceProvider())
                using (var scope = serviceProvider.CreateScope())
                {
                    var processor = scope.ServiceProvider.GetRequiredService<FirebirdProcessor>();
                    bool tableExists;

                    try
                    {
                        var expression =
                            new PerformDBOperationExpression
                            {
                                Operation = (con, trans) =>
                                {
                                    var command = con.CreateCommand();
                                    command.CommandText = "CREATE TABLE ProcessTestTable (test int)";
                                    command.Transaction = trans;

                                    command.ExecuteNonQuery();
                                }
                            };

                        processor.BeginTransaction();
                        processor.Process(expression);

                        tableExists = processor.TableExists(null, "ProcessTestTable");
                    }
                    finally
                    {
                        processor.RollbackTransaction();
                    }

                    tableExists.ShouldBeFalse();
                }
            }
            finally
            {
                temporaryDatabase.Dispose();
            }

            output.ToString().ShouldBeScript(@"/* This script has no transaction statements for Firebird. An error partway can leave the earlier statements in place, so run it with a client that stops at the first error. */
/* Performing DB Operation */
");
        }

        [SetUp]
        public void SetUp()
        {
            IntegrationTestOptions.Firebird.IgnoreIfNotEnabled();

            var services = FbDatabase.CreateFirebirdServices(_prober, out _temporaryDatabase);

            ServiceProvider = services.BuildServiceProvider();
            ServiceScope = ServiceProvider.CreateScope();
            Processor = ServiceScope.ServiceProvider.GetRequiredService<FirebirdProcessor>();
            Quoter = ServiceScope.ServiceProvider.GetRequiredService<FirebirdQuoter>();
        }

        [TearDown]
        public void TearDown()
        {
            ServiceScope?.Dispose();
            ServiceProvider?.Dispose();
            Processor?.Dispose();
            _temporaryDatabase?.Dispose();
        }
    }
}
