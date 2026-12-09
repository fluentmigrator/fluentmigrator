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
using System.Linq;

namespace FluentMigrator.Tests.Integration
{
    /// <summary>
    /// Whether the tests run on a build server, for tests that run on a developer machine only, such as those whose
    /// database's license is accepted by a script there (<c>Invoke-Db2Tests.ps1</c>, <c>Invoke-HanaTests.ps1</c>).
    /// </summary>
    public static class BuildServer
    {
        /// <summary>
        /// GitHub Actions sets <c>GITHUB_ACTIONS</c>, Azure Pipelines <c>TF_BUILD</c>, and most CI systems <c>CI</c>.
        /// </summary>
        public static bool IsRunning =>
            new[] { "GITHUB_ACTIONS", "TF_BUILD", "CI" }
                .Select(Environment.GetEnvironmentVariable)
                .Any(value => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase));
    }
}
