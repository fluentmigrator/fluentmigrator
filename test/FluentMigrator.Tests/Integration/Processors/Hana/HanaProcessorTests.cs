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

using FluentMigrator.Expressions;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Logging;
using FluentMigrator.Runner.Processors.Hana;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Processors.Hana
{
    [TestFixture]
    [Category("Integration")]
    [Category("Hana")]
    public class HanaProcessorTests
    {
        private ServiceProvider ServiceProvider { get; set; }
        private IServiceScope ServiceScope { get; set; }
        private HanaProcessor Processor { get; set; }
        private StringWriter Output { get; set; }

        [Test]
        public void CallingProcessWithPerformDbOperationExpressionWhenInPreviewOnlyModeWillNotMakeDbChanges()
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

            bool tableExists;
            string script;

            try
            {
                Processor.BeginTransaction();
                Processor.Process(expression);

                // Taken before the existence check: unlike the other processors, HanaProcessor.Exists writes its query
                // to the log, so the check would add a SELECT that isn't part of what preview writes for the operation.
                script = Output.ToString();

                tableExists = Processor.TableExists("", "ProcessTestTable");
            }
            finally
            {
                Processor.RollbackTransaction();
            }

            tableExists.ShouldBeFalse();

            // DDL commits on its own, so preview writes no transaction statements, only a comment that says so (#2540).
            script.ShouldBeScript(@"/* Hana commits each DDL statement on its own, so the migrations in this script are not wrapped in transactions. */
/* Performing DB Operation */
");
        }

        [SetUp]
        public void SetUp()
        {
            IntegrationTestOptions.Hana.IgnoreIfNotEnabled();

            Output = new StringWriter();
            var serivces = ServiceCollectionExtensions.CreateServices()
                .ConfigureRunner(builder => builder.AddHana8().AsGlobalPreview())
                .AddSingleton<ILoggerProvider>(new SqlScriptFluentMigratorLoggerProvider(Output))
                .AddScoped<IConnectionStringReader>(
                    _ => new PassThroughConnectionStringReader(IntegrationTestOptions.Hana.ConnectionString));
            ServiceProvider = serivces.BuildServiceProvider();
            ServiceScope = ServiceProvider.CreateScope();
            Processor = ServiceScope.ServiceProvider.GetRequiredService<HanaProcessor>();
        }

        [TearDown]
        public void TearDown()
        {
            ServiceScope?.Dispose();
            ServiceProvider?.Dispose();
            Processor?.Dispose();
            Output?.Dispose();
        }
    }
}
