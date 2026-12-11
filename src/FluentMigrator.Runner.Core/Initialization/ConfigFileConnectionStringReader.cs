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
using System.IO;
using System.Linq;
#if !NETFRAMEWORK
using System.Collections.Generic;
using System.Xml.Linq;
#endif

#if NETFRAMEWORK
using FluentMigrator.Runner.Initialization.NetFramework;
#endif

using JetBrains.Annotations;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FluentMigrator.Runner.Initialization
{
    /// <summary>
    /// A <see cref="IConnectionStringReader"/> that resolves a connection string name from the
    /// <c>&lt;connectionStrings&gt;</c> section of .NET <c>.config</c> files.
    /// </summary>
    /// <remarks>
    /// The files are searched in this order:
    /// <list type="number">
    /// <item><description>the file given by <see cref="ConfigFileConnectionStringReaderOptions.ConnectionStringConfigPath"/></description></item>
    /// <item><description>the <c>.config</c> file of the migration assembly (when there is exactly one)</description></item>
    /// <item><description>the <c>machine.config</c> (.NET Framework only)</description></item>
    /// </list>
    /// On .NET Framework the files are read with <c>System.Configuration</c>; elsewhere the
    /// <c>&lt;connectionStrings&gt;</c> section is read from the XML directly.
    /// When the name isn't found, <see langword="null"/> is returned, so that the value is used as connection string.
    /// </remarks>
    public class ConfigFileConnectionStringReader : IConnectionStringReader
    {
        [NotNull]
        private readonly IAssemblySource _assemblySource;

        [NotNull]
        private readonly ILogger _logger;

        [NotNull]
        private readonly ConfigFileConnectionStringReaderOptions _options;

#if NETFRAMEWORK
        [NotNull]
        private readonly INetConfigManager _configManager;
#endif

#if NETFRAMEWORK
        /// <summary>
        /// Initializes a new instance of the <see cref="ConfigFileConnectionStringReader"/> class.
        /// </summary>
        /// <param name="configManager">Loads the .NET configuration files</param>
        /// <param name="assemblySource">The migration assemblies, whose <c>.config</c> file is searched</param>
        /// <param name="logger">The logger</param>
        /// <param name="options">The reader options</param>
        public ConfigFileConnectionStringReader(
            [NotNull] INetConfigManager configManager,
            [NotNull] IAssemblySource assemblySource,
            [NotNull] ILogger<ConfigFileConnectionStringReader> logger,
            [NotNull] IOptions<ConfigFileConnectionStringReaderOptions> options)
        {
            _configManager = configManager;
            _assemblySource = assemblySource;
            _logger = logger;
            _options = options.Value;
        }
#else
        /// <summary>
        /// Initializes a new instance of the <see cref="ConfigFileConnectionStringReader"/> class.
        /// </summary>
        /// <param name="assemblySource">The migration assemblies, whose <c>.config</c> file is searched</param>
        /// <param name="logger">The logger</param>
        /// <param name="options">The reader options</param>
        public ConfigFileConnectionStringReader(
            [NotNull] IAssemblySource assemblySource,
            [NotNull] ILogger<ConfigFileConnectionStringReader> logger,
            [NotNull] IOptions<ConfigFileConnectionStringReaderOptions> options)
        {
            _assemblySource = assemblySource;
            _logger = logger;
            _options = options.Value;
        }
#endif

        /// <inheritdoc />
        public int Priority { get; } = 0;

        /// <inheritdoc />
        public string GetConnectionString(string connectionStringOrName)
        {
            var name = string.IsNullOrEmpty(connectionStringOrName)
                ? _options.MachineName ?? Environment.MachineName
                : connectionStringOrName;

            var configPath = _options.ConnectionStringConfigPath;
            if (!string.IsNullOrEmpty(configPath))
            {
                if (!File.Exists(configPath))
                {
                    throw new FileNotFoundException(
                        $"The configuration file \"{configPath}\" given to resolve the connection string \"{name}\" does not exist",
                        configPath);
                }

                var connectionString = FindConnectionString(configPath, name);
                if (connectionString != null)
                {
                    return connectionString;
                }
            }

            var assemblies = _assemblySource.Assemblies;
            var assemblyLocation = assemblies.Count == 1 ? assemblies.Single().Location : null;
            if (!string.IsNullOrEmpty(assemblyLocation))
            {
                var connectionString = FindConnectionString(assemblyLocation, name);
                if (connectionString != null)
                {
                    return connectionString;
                }
            }

#if NETFRAMEWORK
            var machineConfiguration = _configManager.LoadFromMachineConfiguration();
            return ReadConnectionString(machineConfiguration.ConnectionStrings.ConnectionStrings[name], machineConfiguration.FilePath);
#else
            return null;
#endif
        }

#if NETFRAMEWORK
        /// <summary>
        /// Searches the given configuration file (and the machine.config it inherits from) for the connection string
        /// </summary>
        /// <param name="path">The configuration file path, <c>.config</c> is appended when missing</param>
        /// <param name="name">The connection string name</param>
        /// <returns>The connection string or <see langword="null"/> when not found</returns>
        [CanBeNull]
        private string FindConnectionString([NotNull] string path, [NotNull] string name)
        {
            var configuration = _configManager.LoadFromFile(path);
            return ReadConnectionString(configuration.ConnectionStrings.ConnectionStrings[name], configuration.FilePath);
        }

        [CanBeNull]
        private string ReadConnectionString([CanBeNull] System.Configuration.ConnectionStringSettings setting, string source)
        {
            if (string.IsNullOrEmpty(setting?.ConnectionString))
            {
                return null;
            }

            _logger.LogSay($"Using connection {setting.Name} from configuration file {source}");
            return setting.ConnectionString;
        }
#else
        /// <summary>
        /// Searches the <c>&lt;connectionStrings&gt;</c> section of the given configuration file for the connection string
        /// </summary>
        /// <param name="path">The configuration file path, <c>.config</c> is appended when missing</param>
        /// <param name="name">The connection string name</param>
        /// <returns>The connection string or <see langword="null"/> when not found</returns>
        [CanBeNull]
        private string FindConnectionString([NotNull] string path, [NotNull] string name)
        {
            var configFile = path.Trim();
            if (!configFile.EndsWith(".config", StringComparison.OrdinalIgnoreCase))
            {
                configFile += ".config";
            }

            if (!File.Exists(configFile))
            {
                return null;
            }

            var connectionStrings = ReadConnectionStrings(configFile);
            if (!connectionStrings.TryGetValue(name, out var connectionString) || string.IsNullOrEmpty(connectionString))
            {
                return null;
            }

            _logger.LogSay($"Using connection {name} from configuration file {Path.GetFullPath(configFile)}");
            return connectionString;
        }

        /// <summary>
        /// Reads the <c>&lt;add&gt;</c>, <c>&lt;remove&gt;</c> and <c>&lt;clear&gt;</c> entries of the
        /// <c>&lt;connectionStrings&gt;</c> section, following its <c>configSource</c> attribute
        /// </summary>
        [NotNull]
        private static IDictionary<string, string> ReadConnectionStrings([NotNull] string configFile)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var section = XDocument.Load(configFile).Root?.Elements()
                .FirstOrDefault(e => e.Name.LocalName == "connectionStrings");
            if (section == null)
            {
                return result;
            }

            var configSource = (string) section.Attribute("configSource");
            if (!string.IsNullOrEmpty(configSource))
            {
                var configDirectory = Path.GetDirectoryName(Path.GetFullPath(configFile)) ?? string.Empty;
                section = XDocument.Load(Path.Combine(configDirectory, configSource)).Root;
                if (section == null || section.Name.LocalName != "connectionStrings")
                {
                    throw new InvalidOperationException(
                        $"The configSource \"{configSource}\" of the connectionStrings section in \"{configFile}\" must contain a connectionStrings element");
                }
            }

            if (section.Attribute("configProtectionProvider") != null)
            {
                throw new NotSupportedException(
                    $"The connectionStrings section in \"{configFile}\" is encrypted, which is only supported on .NET Framework");
            }

            foreach (var element in section.Elements())
            {
                var entryName = (string) element.Attribute("name");
                switch (element.Name.LocalName)
                {
                    case "add" when entryName != null:
                        result[entryName] = (string) element.Attribute("connectionString");
                        break;
                    case "remove" when entryName != null:
                        result.Remove(entryName);
                        break;
                    case "clear":
                        result.Clear();
                        break;
                }
            }

            return result;
        }
#endif
    }
}
