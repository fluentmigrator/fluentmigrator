using FluentMigrator.Generation;
using FluentMigrator.Runner.Generators.Generic;

namespace FluentMigrator.Runner.Generators.Hana
{
    /// <summary>
    /// A description generator for SAP HANA database.
    /// </summary>
    /// <remarks>
    /// This class generates SQL statements to set descriptions for tables and columns
    /// in a SAP HANA database. It extends the functionality of the <see cref="FluentMigrator.Runner.Generators.Generic.GenericDescriptionGenerator"/> 
    /// by providing HANA-specific SQL syntax for table and column comments.
    /// </remarks>
    public class HanaDescriptionGenerator : GenericDescriptionGenerator
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="HanaDescriptionGenerator"/> class
        /// that writes table and column names as given.
        /// </summary>
        public HanaDescriptionGenerator()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HanaDescriptionGenerator"/> class
        /// that quotes table and column names with <paramref name="quoter"/>, as the generator does.
        /// </summary>
        /// <param name="quoter">The quoter used for table and column names.</param>
        public HanaDescriptionGenerator(IQuoter quoter)
        {
            Quoter = quoter;
        }

        /// <summary>
        /// Gets the quoter used for table and column names, or <c>null</c> when they are written as given.
        /// </summary>
        protected IQuoter Quoter { get; }

        #region Constants

        private const string TableDescriptionTemplate = "COMMENT ON TABLE {0} IS '{1}'";
        private const string ColumnDescriptionTemplate = "COMMENT ON COLUMN {0}.{1} IS '{2}'";

        #endregion

        private string GetFullTableName(string schemaName, string tableName)
        {
            if (Quoter is not null)
                return Quoter.QuoteTableName(tableName, schemaName);

            return string.IsNullOrEmpty(schemaName)
               ? tableName
               : $"{schemaName}.{tableName}";
        }

        /// <inheritdoc />
        protected override string GenerateTableDescription(
            string schemaName, string tableName, string tableDescription)
        {
            if (string.IsNullOrEmpty(tableDescription))
                return string.Empty;

            return FormatStatement(
                TableDescriptionTemplate,
                GetFullTableName(schemaName, tableName),
                tableDescription.Replace("'", "''"));
        }

        /// <inheritdoc />
        protected override string GenerateColumnDescription(
            string descriptionName, string schemaName, string tableName, string columnName, string columnDescription)
        {
            if (string.IsNullOrEmpty(columnDescription))
                return string.Empty;

            return FormatStatement(
                ColumnDescriptionTemplate,
                GetFullTableName(schemaName, tableName),
                Quoter?.QuoteColumnName(columnName) ?? columnName,
                columnDescription.Replace("'", "''"));
        }
    }
}
