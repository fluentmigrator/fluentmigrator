<#
===================================================================================================================
 SAP LICENSE TERMS
 BY RUNNING THIS SCRIPT, YOU AGREE TO SAP'S LICENSE TERMS FOR THE FOLLOWING SAP SOFTWARE, WHICH IT DOWNLOADS AND RUNS:
 - SAP HANA, express edition, in the container image saplabs/hanaexpress. The script starts it with
   --agree-to-sap-license, which is how the image records that you accept its license, the Master Software
   Developer License Agreement for SAP HANA, express edition (/hana_license_agreement in the image).
 - The SAP HANA ADO.NET provider (the Sap.Data.Hana.Net.v8.0 NuGet package), which the tests use to connect. Its
   terms are the SAP Developer License Agreement, version 3.2, in licenses/developer-license-3_2.txt in the package.
 Read them first. Among other things, they limit publishing what you create with the software, and using it to train
 artificial intelligence models. If you do not agree to these terms, do not run this script. If you run it on behalf
 of an employer or another organization, make sure you may accept them for it.
===================================================================================================================
#>

<#
.SYNOPSIS
    Runs FluentMigrator's SAP HANA integration tests on this machine, against SAP HANA, express edition, in a container.
.DESCRIPTION
    HANA is not part of the build server's test run, and some HANA tests, such as HanaDescriptionTests, skip themselves
    on a build server. This script runs them on a developer machine:
    1. It checks that Docker runs Linux containers on x86-64, and the host settings HANA needs.
    2. It sets FM_TestConnectionStrings__Hana__IsEnabled and FM_TestConnectionStrings__Hana__ContainerEnabled, so the
       test assembly's setup (IntegrationTestsSetup) starts HANA with Testcontainers (HanaContainer), which accepts the
       image's license.
    3. It builds the test project with IncludeSapHanaDriver=true, which adds SAP's driver package. Other builds leave
       it out.
    4. It runs dotnet test with -Filter.
    Requirements: Docker Engine running Linux containers on x86-64, for example in WSL 2 or on Linux, with the 8 GB of
    memory SAP asks for HANA, express edition. SAP doesn't support Docker Desktop. The first run downloads the image,
    about 2 GB, and HANA takes several minutes to start the first time. The .NET SDK the build server uses, which
    builds every target framework of the solution (setup-dotnet in .github/workflows/pull-requests.yaml).
.PARAMETER Filter
    The dotnet test filter. By default the HANA processor integration tests.
.PARAMETER Framework
    The target framework to test. SAP's driver needs .NET 8 or later.
.PARAMETER Configuration
    The build configuration.
.PARAMETER TestArguments
    More arguments for dotnet test, for example a logger.
.PARAMETER NewContainer
    Removes the HANA container of an earlier run first, with its data. Testcontainers reuses it otherwise.
.EXAMPLE
    ./test/FluentMigrator.Tests/Invoke-HanaTests.ps1
.EXAMPLE
    ./test/FluentMigrator.Tests/Invoke-HanaTests.ps1 -Filter 'FullyQualifiedName~HanaDescriptionTests'
.EXAMPLE
    ./test/FluentMigrator.Tests/Invoke-HanaTests.ps1 -TestArguments '--logger', 'trx', '--results-directory', 'TestResults-Hana'
#>
[CmdletBinding()]
param(
    [string] $Filter = 'FullyQualifiedName~.Integration.Processors.Hana.',

    [string] $Framework = 'net8.0',

    [string] $Configuration = 'Debug',

    [string[]] $TestArguments = @(),

    [switch] $NewContainer
)

$ErrorActionPreference = 'Stop'

# `pwsh -File script.ps1 -TestArguments --logger,trx` passes a single string; accept that too.
$TestArguments = @($TestArguments | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })

Write-Warning (@(
        'By running this script, you have agreed to the SAP license terms for SAP HANA, express edition, and for the'
        'SAP HANA ADO.NET provider, as set out at the top of this script. Press Ctrl+C now if you do not agree.'
    ) -join ' ')

if ($Framework -eq 'net48') {
    throw "SAP's driver package, Sap.Data.Hana.Net.v8.0, needs .NET 8 or later."
}

$project = Join-Path $PSScriptRoot 'FluentMigrator.Tests.csproj'

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker was not found. Testcontainers needs Docker running Linux containers to start HANA.'
}

$dockerInfo = & docker info --format '{{.OSType}} {{.Architecture}}' 2>$null
if ($LASTEXITCODE -ne 0) {
    throw 'Docker is not running, or this user cannot reach it.'
}

$dockerOs = ($dockerInfo -split ' ')[0]
$dockerArchitecture = ($dockerInfo -split ' ')[1]
if ($dockerOs -ne 'linux') {
    throw "Docker runs $dockerOs containers. HANA's image needs Linux containers."
}

if ($dockerArchitecture -notin 'x86_64', 'amd64') {
    throw "Docker runs on $dockerArchitecture. SAP publishes HANA's image for x86-64 only."
}

# HanaContainer names the image, so the check below and the tests use the same one.
$containerSource = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'Containers/HanaContainer.cs')
if ($containerSource -notmatch 'public const string Image = "([^"]+)"') {
    throw 'Containers/HanaContainer.cs no longer names the image in a constant called Image.'
}

$image = $Matches[1]

# vm.max_map_count and fs.aio-max-nr belong to Docker's host, not to one container, so HanaContainer can't set them.
# HANA started with these values when this script was written; SAP's own check, which HANA's startup runs, asks for
# more (fs.aio-max-nr at its maximum, and vm.memory_failure_early_kill=1) but starts HANA anyway.
$hostSettings = [ordered]@{
    'vm.max_map_count' = [long]2147483647
    'fs.aio-max-nr'    = [long]1048576
}

$values = & docker run --rm --entrypoint cat $image /proc/sys/vm/max_map_count /proc/sys/fs/aio-max-nr
if ($LASTEXITCODE -ne 0) {
    throw "Could not read the host settings in a container from $image."
}

$tooLow = @()
$i = 0
foreach ($setting in $hostSettings.GetEnumerator()) {
    if ([decimal]$values[$i] -lt $setting.Value) {
        $tooLow += "$($setting.Key)=$($setting.Value)"
    }

    $i++
}

if ($tooLow) {
    Write-Warning (@(
            "Docker's host has lower settings than HANA needs, so HANA may fail to start. On the host, as root:"
            "sysctl -w $($tooLow -join ' ')"
        ) -join ' ')
}

if ($NewContainer) {
    # Only the container HanaContainer labels, so another HANA on this machine, and its data, is left alone.
    $containers = & docker ps --all --quiet --filter 'label=org.fluentmigrator.tests=hana'
    if ($containers) {
        & docker rm --force @containers | Out-Null
    }
}

$env:FM_TestConnectionStrings__Hana__IsEnabled = 'true'
$env:FM_TestConnectionStrings__Hana__ContainerEnabled = 'true'

& dotnet build $project --framework $Framework --configuration $Configuration -p:IncludeSapHanaDriver=true
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

& dotnet test $project --no-build --framework $Framework --configuration $Configuration --filter $Filter @TestArguments
exit $LASTEXITCODE
