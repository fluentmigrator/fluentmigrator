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

namespace DocsExamples.ExecuteSql.ErrorHandling;

#region ErrorHandling
using FluentMigrator;

[Migration(4)]
public class ErrorHandlingMigration : Migration
{
    public override void Up()
    {
        IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql(@"
            BEGIN TRY
                -- Risky operation
                ALTER TABLE Users ADD CONSTRAINT CK_Users_Email CHECK (Email LIKE '%@%')
            END TRY
            BEGIN CATCH
                -- Log the error, then throw it again: the transaction can't continue after this error,
                -- and without THROW the migration fails with another error, about an uncommittable transaction
                PRINT 'Failed to add email constraint: ' + ERROR_MESSAGE();
                THROW;
            END CATCH
        ");
    }

    public override void Down()
    {
        IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql("ALTER TABLE Users DROP CONSTRAINT IF EXISTS CK_Users_Email");
    }
}
#endregion ErrorHandling
