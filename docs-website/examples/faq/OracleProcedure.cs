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

namespace DocsExamples.Faq.OracleProcedure;

using FluentMigrator;

[Migration(20241208100300)]
public class CreateMemberIndex : Migration
{
    public override void Up()
    {
        #region OracleProcedure
        Execute.Sql(@"
BEGIN
    DBMS_UTILITY.EXEC_DDL_STATEMENT('Create Index Member_AddrId On Member(AddrId)');
END;");
        #endregion OracleProcedure
    }

    public override void Down()
    {
        Execute.Sql("DROP INDEX Member_AddrId");
    }
}
