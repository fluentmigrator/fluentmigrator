#region License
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
#endregion

using System;
using System.Collections.Generic;

using Docker.DotNet.Models;

using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace FluentMigrator.Tests.Containers;

/// <summary>
/// SAP HANA, express edition, from SAP's <c>saplabs/hanaexpress</c> image.
/// </summary>
/// <remarks>
/// <para>
/// Only <c>Invoke-HanaTests.ps1</c> enables it. Starting the image accepts SAP's license for it
/// (<c>--agree-to-sap-license</c>), which that script asks for, and the image needs host settings that the script checks.
/// </para>
/// <para>
/// HANA takes several minutes to start the first time. The container is reused, and it is ready once its tenant database
/// <c>HXE</c> answers a query, not when its log says it started, since a reused container's log already says so.
/// </para>
/// </remarks>
public class HanaContainer : ContainerBase
{
    /// <summary>
    /// The image, by tag, so a new image is a deliberate change.
    /// </summary>
    public const string Image = "saplabs/hanaexpress:2.00.088.00.20251110.1";

    /// <summary>
    /// The SYSTEM user's password, which the test settings' HANA connection string uses. Only for this test container.
    /// </summary>
    public const string Password = "FluentMigrator1";

    /// <summary>
    /// A label on the container, so <c>Invoke-HanaTests.ps1 -NewContainer</c> removes this container and no other HANA.
    /// </summary>
    public const string Label = Db2Container.Label;

    /// <inheritdoc />
    protected override IntegrationTestOptions.DatabaseServerOptions ServerOptions => IntegrationTestOptions.Hana;

    /// <summary>
    /// The SQL port of the tenant database HXE (instance 90).
    /// </summary>
    protected override int Port => 39041;

    /// <inheritdoc />
    protected override DockerContainer Build() =>
        (DockerContainer)new ContainerBuilder()
            .WithImage(Image)
            .WithHostname("hxehost")
            .WithPortBinding(Port, assignRandomHostPort: true)
            .WithCommand("--master-password", Password, "--agree-to-sap-license")
            .WithCreateParameterModifier(
                parameters =>
                {
                    // The settings SAP's documentation gives for docker run. The host-wide ones, vm.max_map_count and
                    // fs.aio-max-nr, can't be set for one container: Invoke-HanaTests.ps1 checks them on the host.
                    parameters.HostConfig.Sysctls = new Dictionary<string, string>
                    {
                        ["kernel.shmmax"] = "1073741824",
                        ["net.ipv4.ip_local_port_range"] = "40000 60999",
                        ["kernel.shmmni"] = "4096",
                        ["kernel.shmall"] = "8388608",
                    };
                    parameters.HostConfig.Ulimits = new List<Ulimit>
                    {
                        new Ulimit { Name = "nofile", Soft = 1048576, Hard = 1048576 },
                    };
                })
            .WithWaitStrategy(
                Wait.ForUnixContainer().UntilCommandIsCompleted(
                    ["/usr/sap/HXE/HDB90/exe/hdbsql", "-i", "90", "-d", "HXE", "-u", "SYSTEM", "-p", Password, "SELECT 1 FROM DUMMY"],
                    wait => wait.WithTimeout(TimeSpan.FromMinutes(20))))
            .WithLabel(Label, "hana")
            .WithReuse(true)
            .Build();
}
