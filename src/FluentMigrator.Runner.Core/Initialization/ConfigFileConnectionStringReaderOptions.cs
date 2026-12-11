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

using System;

using JetBrains.Annotations;

namespace FluentMigrator.Runner.Initialization
{
    /// <summary>
    /// Options for the <see cref="ConfigFileConnectionStringReader"/>
    /// </summary>
    public class ConfigFileConnectionStringReaderOptions
    {
        /// <summary>
        /// Gets or sets the path of the <c>.config</c> file (e.g. <c>Web.config</c>) whose
        /// <c>&lt;connectionStrings&gt;</c> section is searched first for the connection string name
        /// </summary>
        [CanBeNull]
        public string ConnectionStringConfigPath { get; set; }

        /// <summary>
        /// Gets or sets the connection string name to look up when no connection string (name) was given
        /// </summary>
        [CanBeNull]
        public string MachineName { get; set; } = Environment.MachineName;
    }
}
