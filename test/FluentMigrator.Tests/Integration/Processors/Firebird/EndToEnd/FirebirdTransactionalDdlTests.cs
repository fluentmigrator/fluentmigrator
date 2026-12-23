#region License
//
// Copyright (c) 2026, Fluent Migrator Project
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
using System.Collections.Generic;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Generators;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Processors.Firebird;
using FluentMigrator.Tests.Integration.Processors.Firebird.EndToEnd.FailsAfterCreatingATable;

using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Processors.Firebird.EndToEnd
{
    /// <summary>
    /// What the Firebird processor says about a live run (#2543) is what the database shows after a migration fails.
    /// </summary>
    [TestFixture]
    [Category("Integration")]
    [Category("Firebird")]
    public class FirebirdTransactionalDdlTests : FbEndToEndFixture
    {
        private static IEnumerable<TestCaseData> TransactionModels()
        {
            yield return new TestCaseData(FirebirdOptions.AutoCommitBehaviour(), TransactionalDdl.No).SetArgDisplayNames("AutoCommit");
            yield return new TestCaseData(FirebirdOptions.CommitOnCheckFailBehaviour(), TransactionalDdl.No).SetArgDisplayNames("AutoCommitOnCheckFail");
            yield return new TestCaseData(FirebirdOptions.StandardBehaviour(), TransactionalDdl.Yes).SetArgDisplayNames("None");
        }

        [TestCaseSource(nameof(TransactionModels))]
        public void AFailedMigrationKeepsItsTableUnlessDdlIsRolledBack(FirebirdOptions firebirdOptions, TransactionalDdl expected)
        {
            using (var services = new ServiceCollection()
                .AddFluentMigratorCore()
                .ConfigureRunner(builder => builder.AddFirebird(firebirdOptions))
                .AddScoped<IConnectionStringReader>(_ => new PassThroughConnectionStringReader(ConnectionString))
                .WithMigrationsIn(typeof(CreateTableThenFail).Namespace)
                .BuildServiceProvider())
            using (var scope = services.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<FirebirdProcessor>().TransactionalDdl.ShouldBe(expected);

                Should.Throw<Exception>(() => scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp())
                    .ToString().ShouldContain("MISSING", Case.Insensitive);
            }

            TableExists("kept").ShouldBe(expected == TransactionalDdl.No);
        }
    }

    namespace FailsAfterCreatingATable
    {
        [Migration(1)]
        public class CreateTableThenFail : Migration
        {
            public override void Up()
            {
                Create.Table("kept").WithColumn("id").AsInt64().PrimaryKey();
                Execute.Sql("insert into missing (id) values (1)");
            }

            public override void Down()
            {
                Delete.Table("kept");
            }
        }
    }
}
