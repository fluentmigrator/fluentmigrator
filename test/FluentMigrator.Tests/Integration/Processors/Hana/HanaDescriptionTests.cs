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

using FluentMigrator.Runner;
using FluentMigrator.Tests.SyntaxRoots;

using NUnit.Framework;

namespace FluentMigrator.Tests.Integration.Processors.Hana
{
    /// <remarks>
    /// <para>
    /// SAP HANA keeps descriptions in the catalog's <c>COMMENTS</c>, in <c>SYS.TABLES</c> and <c>SYS.TABLE_COLUMNS</c>,
    /// set with <c>COMMENT ON</c>.
    /// </para>
    /// <para>
    /// They run on a developer machine only, with <c>Invoke-HanaTests.ps1</c> next to this project, which accepts SAP's
    /// license terms for the HANA image and driver, and are skipped on a build server.
    /// </para>
    /// </remarks>
    [TestFixture]
    [Category("Hana")]
    public class HanaDescriptionTests : BaseDescriptionTests
    {
        [OneTimeSetUp]
        public void SkipOnABuildServer()
        {
            if (BuildServer.IsRunning)
            {
                Assert.Ignore("HANA's description tests run on a developer machine only: see test/FluentMigrator.Tests/Invoke-HanaTests.ps1.");
            }
        }

        protected override IntegrationTestOptions.DatabaseServerOptions ServerOptions => IntegrationTestOptions.Hana;

        protected override void ConfigureRunner(IMigrationRunnerBuilder builder) => builder.AddHana8();

        /// <summary>
        /// HANA 2.0 SPS 08 has no <c>CREATE TABLE IF NOT EXISTS</c>, which the generator writes for <c>IfNotExists()</c>,
        /// and rejects it as a syntax error. SAP's driver leaves the error's number, 257, out of the message.
        /// </summary>
        protected override KnownError KnownFailure(DescriptionRoot root) =>
            root == DescriptionRoot.CreateTableIfNotExists
                ? new KnownError("incorrect syntax near \"IF\"", "HANA's generator writes CREATE COLUMN TABLE IF NOT EXISTS, which HANA 2.0 rejects as a syntax error")
                : null;

        // The tables are created with quoted names, so the catalog stores them as written.
        protected override string TableDescriptionSql(string tableName) =>
            $"SELECT COMMENTS FROM SYS.TABLES WHERE SCHEMA_NAME = CURRENT_SCHEMA AND TABLE_NAME = '{tableName}'";

        protected override string ColumnDescriptionsSql(string tableName, string columnName) =>
            $"SELECT COMMENTS FROM SYS.TABLE_COLUMNS WHERE SCHEMA_NAME = CURRENT_SCHEMA AND TABLE_NAME = '{tableName}' AND COLUMN_NAME = '{columnName}'";
    }
}
