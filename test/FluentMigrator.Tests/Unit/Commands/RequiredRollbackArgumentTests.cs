#region License
// Copyright (c) 2026, Fluent Migrator Project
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
#endregion

#if !NETFRAMEWORK
using System.ComponentModel.DataAnnotations;
using System.Linq;

using FluentMigrator.DotNet.Cli;
using FluentMigrator.DotNet.Cli.Commands;

using McMaster.Extensions.CommandLineUtils;
using McMaster.Extensions.CommandLineUtils.Abstractions;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Commands
{
    /// <summary>
    /// A missing version was read as 0, so <c>rollback to</c> reverted every migration (#2562).
    /// </summary>
    [TestFixture]
    public class RequiredRollbackArgumentTests
    {
        [TestCase("to", "The version field is required.")]
        [TestCase("by", "The steps field is required.")]
        public void RollbackFailsWithoutItsArgument(string subcommand, string expected)
        {
            var command = Parse("rollback", subcommand);

            command.GetValidationResult().ErrorMessage.ShouldBe(expected);
        }

        [TestCase("0", 0L)]
        [TestCase("20090906205342", 20090906205342L)]
        public void RollbackToPassesTheVersionOn(string version, long expected)
        {
            var command = Parse("rollback", "to", version);

            command.GetValidationResult().ShouldBe(ValidationResult.Success);
            MigratorOptions.CreateRollbackTo(Model<RollbackTo>(command)).TargetVersion.ShouldBe(expected);
        }

        [Test]
        public void RollbackByPassesTheStepsOn()
        {
            var command = Parse("rollback", "by", "2");

            command.GetValidationResult().ShouldBe(ValidationResult.Success);
            var model = Model<RollbackBy>(command);
            MigratorOptions.CreateRollbackBy(model.Parent, model.Steps).Steps.ShouldBe(2);
        }

        /// <summary>
        /// Reverting everything is what <c>migrate down</c> is documented to do without a target.
        /// </summary>
        [Test]
        public void MigrateDownWithoutATargetRevertsEverything()
        {
            var command = Parse("migrate", "down");

            command.GetValidationResult().ShouldBe(ValidationResult.Success);
            MigratorOptions.CreateMigrateDown(Model<MigrateDown>(command)).TargetVersion.ShouldBe(0);
        }

        private static CommandLineApplication Parse(string command, params string[] subcommand)
        {
            var app = new CommandLineApplication<Root>();
            app.Conventions.UseDefaultConventions();

            var args = new[] { command, "-p", "SQLite", "-a", "Migrations.dll" }.Concat(subcommand).ToArray();
            return app.Parse(args).SelectedCommand;
        }

        private static T Model<T>(CommandLineApplication command)
        {
            return ((IModelAccessor)command).GetModel().ShouldBeOfType<T>();
        }
    }
}
#endif
