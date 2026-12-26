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

namespace FluentMigrator.Runner.Generators
{
    /// <summary>
    /// Whether DDL statements are rolled back with the transaction they run in.
    /// </summary>
    public enum TransactionalDdl
    {
        /// <summary>
        /// Not known, so FluentMigrator makes no claim about it, and scripts get no transaction statements,
        /// only a comment that says so.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// DDL and data statements roll back together, so a transaction makes a migration all-or-nothing.
        /// </summary>
        Yes,

        /// <summary>
        /// DDL statements are committed as they run, so a failed migration keeps the ones that already ran.
        /// </summary>
        No,
    }
}
