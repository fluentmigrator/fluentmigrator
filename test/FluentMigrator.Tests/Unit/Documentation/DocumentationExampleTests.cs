#region License
// Copyright (c) 2024, Fluent Migrator Project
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

using DotNet.Testcontainers.Containers;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Documentation;

/// <summary>
/// Checks the C# examples of the documentation. A page shows an example with
/// <c>&lt;&lt;&lt; @/examples/folder/File.cs#Region</c>, and the project in <c>docs-website/examples</c> compiles it.
/// </summary>
[TestFixture]
[Category("Documentation")]
public class DocumentationExampleTests
{
    private static readonly string s_docs = FindDocs();

    public static IEnumerable<string> Pages => Directory
        .EnumerateFiles(s_docs, "*.md", SearchOption.AllDirectories)
        .Select(path => path.Substring(s_docs.Length + 1).Replace('\\', '/'))
        .Where(page => !page.StartsWith("node_modules/", StringComparison.Ordinal))
        .OrderBy(page => page, StringComparer.Ordinal);

    /// <summary>
    /// VitePress shows the whole file, without an error, when it doesn't find the region.
    /// </summary>
    [TestCaseSource(nameof(Pages))]
    public void EveryReferenceFindsItsRegion(string page)
    {
        var lines = ReadPage(page);
        foreach (var (line, reference) in References(page))
        {
            // Directly after text, it isn't a reference to VitePress, and readers see the line itself.
            var before = line == 1 ? string.Empty : lines[line - 2];
            Regex.IsMatch(before, @"^\s*(#+ .*|:::.*)?$").ShouldBeTrue($"{page}:{line}: put an empty line before the reference");

            var match = Regex.Match(reference, @"^@/(?<file>examples/[\w/-]+(\.cs#(?<region>\w+)|\.sql))$");
            match.Success.ShouldBeTrue($"{page}:{line}: '{reference}' must look like @/examples/folder/File.cs#Region or @/examples/folder/File.sql");

            var name = match.Groups["file"].Value.Split('#')[0];
            var file = Path.Combine(s_docs, name);
            File.Exists(file).ShouldBeTrue($"{page}:{line}: {name} doesn't exist");

            // A page shows a SQL script as a whole.
            if (!match.Groups["region"].Success)
            {
                continue;
            }

            // VitePress needs the name after #endregion too.
            var region = match.Groups["region"].Value;
            var source = File.ReadAllLines(file).Select(l => l.Trim()).ToList();
            source.Count(l => l == $"#region {region}").ShouldBe(1, $"{page}:{line}: '#region {region}' in {file}");
            source.Count(l => l == $"#endregion {region}").ShouldBe(1, $"{page}:{line}: '#endregion {region}' in {file}");
        }
    }

    /// <summary>
    /// Pages move to compiled examples one at a time. On a page that has one, every other C# block needs a comment
    /// that says why it isn't compiled.
    /// </summary>
    [TestCaseSource(nameof(Pages))]
    public void PageWithCompiledExamplesHasNoUncheckedCSharp(string page)
    {
        if (!References(page).Any())
        {
            return;
        }

        var lines = ReadPage(page);
        var missing = Enumerable.Range(0, lines.Length)
            .Where(i => Regex.IsMatch(lines[i], @"^\s*```(csharp|cs|c#)(?!\w)"))
            .Where(i => i == 0 || !Regex.IsMatch(lines[i - 1], @"^\s*<!-- no-compile: \S.* -->$"))
            .Select(i => $"{page}:{i + 1}")
            .ToList();

        missing.ShouldBeEmpty(
            "Move these blocks to docs-website/examples, or put '<!-- no-compile: reason -->' on the line before them");
    }

    [Test]
    public void EveryRegionIsUsed()
    {
        var used = Pages.SelectMany(References).Select(r => r.Reference).ToList();
        var regions = Directory
            .EnumerateFiles(Path.Combine(s_docs, "examples"), "*.cs", SearchOption.AllDirectories)
            .Select(path => new { Path = path, Name = path.Substring(s_docs.Length + 1).Replace('\\', '/') })
            .Where(f => !Regex.IsMatch(f.Name, "/(bin|obj)/"))
            .SelectMany(f => File.ReadAllLines(f.Path)
                .Select(l => Regex.Match(l, @"^\s*#region (\w+)\s*$"))
                .Where(m => m.Success)
                .Select(m => $"@/{f.Name}#{m.Groups[1].Value}"))
            .ToList();

        regions.ShouldNotBeEmpty();
        regions.Except(used).ShouldBeEmpty("No page shows these examples");
    }

    private static IEnumerable<(int Line, string Reference)> References(string page)
    {
        var inCodeBlock = false;
        var lines = ReadPage(page);
        for (var i = 0; i < lines.Length; i++)
        {
            inCodeBlock ^= Regex.IsMatch(lines[i], @"^\s*```");

            // In a code group, the title of the tab is after the reference: <<< @/examples/folder/File.cs#Region [Title]
            var match = Regex.Match(lines[i], @"^\s*<<<\s*(.+?)(\s+\[[^\]]+\])?\s*$");
            if (match.Success && !inCodeBlock)
            {
                yield return (i + 1, match.Groups[1].Value);
            }
        }
    }

    private static string[] ReadPage(string page) => File.ReadAllLines(Path.Combine(s_docs, page));

    private static string FindDocs()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            var docs = Path.Combine(directory.FullName, "docs-website");
            if (Directory.Exists(docs))
            {
                return docs;
            }
        }

        throw new DirectoryNotFoundException($"docs-website not found above {AppContext.BaseDirectory}");
    }
}
