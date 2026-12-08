using ibsCompiler.Configuration;

namespace ibsCompiler
{
    /// <summary>One <c>table_locations</c> entry, <c>-&gt;table location [trailing text]</c>; the only parser of that file.
    /// A location ending in <c>.</c> is exact (used as written); otherwise <c>..</c> is added.</summary>
    public sealed class TableLocation
    {
        public string Table { get; }
        /// <summary>The location with its options resolved.</summary>
        public string Location { get; }
        /// <summary>Written location ends in <c>.</c>: table name is appended as is.</summary>
        public bool IsExact { get; }
        /// <summary>The <c>&amp;db-table&amp;</c> value; also <c>physical_db</c>.</summary>
        public string Database { get; }
        /// <summary>Exact location naming a server, a database and an owner.</summary>
        public bool IsRemote { get; }
        /// <summary>Option name for an option location (<c>&amp;dbarc&amp;</c> gives <c>dbarc</c>), else blank.</summary>
        public string LogicalDb { get; }

        public string PhysicalDb => Database;
        /// <summary>Exact location of one part (<c>sbnarc.</c>): a schema on POSTGRES, an owner elsewhere.</summary>
        public bool IsOnePart => IsExact && Location.Count(c => c == '.') == 1;

        /// <summary>Whether a row goes to <c>ibs..table_locations</c>: procedures run <c>use physical_db</c>,
        /// so remote locations and (except on POSTGRES) owner-only locations get none.</summary>
        public bool WritesRow(SQLServerTypes serverType) =>
            !IsRemote && !(IsOnePart && serverType != SQLServerTypes.POSTGRES);
        /// <summary>The <c>db_table</c> column value.</summary>
        public string DbTable => IsExact ? Location + Table : Database + ".." + Table;

        private TableLocation(string table, string written, string resolved)
        {
            Table = table;
            Location = resolved;
            IsExact = written.EndsWith('.');
            if (IsExact)
                (Database, IsRemote) = SplitExact(resolved);
            else
                Database = resolved;
            LogicalDb = !IsExact && written.Length > 1 && written[0] == '&' && written[^1] == '&'
                ? written.Replace("&", "") : "";
        }

        public static bool IsEntry(string line) => line.StartsWith("->", StringComparison.Ordinal);

        /// <summary>Parses an entry line; throws <see cref="FormatException"/> naming the line when it has no location
        /// or text joined to an option.</summary>
        public static TableLocation Parse(string line, Func<string, string> resolve, int lineNo = 0)
        {
            if (!IsEntry(line))
                throw new FormatException($"table_locations line {lineNo} is not an entry: {line}");
            var fields = line.Substring(2).Split((char[]?)null, 3, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length < 2 || fields[1].StartsWith('#'))
                throw new FormatException($"table_locations line {lineNo} has no location: {line}");
            if (fields[1].Contains('&') && !fields[1].EndsWith('&') && !fields[1].EndsWith('.'))
                throw new FormatException($"table_locations line {lineNo} has text joined to its location: {line}");
            return new TableLocation(fields[0], fields[1], resolve(fields[1]));
        }

        /// <summary>The <c>&amp;table&amp;</c> value for <paramref name="serverType"/>.</summary>
        public string QualifiedName(SQLServerTypes serverType)
        {
            if (serverType != SQLServerTypes.POSTGRES) return DbTable;
            return IsExact
                ? Location + ibs_compiler_common.PgQuoteIdentifierIfNeeded(Table)
                : ibs_compiler_common.PgQualifiedName(Database, Table);
        }

        /// <summary>Database and table of a resolved name (<c>db..t</c>, <c>db.dbo.t</c>, <c>srv.db.dbo.t</c>);
        /// database is null when the name carries none.</summary>
        public static (string? Database, string Table, bool IsRemote) SplitQualified(string name)
        {
            name = name.Trim();
            if (name.Count(c => c == '.') < 2) return (null, name, false);
            var last = name.LastIndexOf('.');
            var (db, remote) = SplitExact(name.Substring(0, last + 1));
            return (db, name.Substring(last + 1), remote);
        }

        // An exact location less its owner part: "db.." and "db.dbo." give db, "srv.db.dbo." gives srv.db.
        private static (string Database, bool IsRemote) SplitExact(string location)
        {
            var parts = location.Substring(0, location.Length - 1).Split('.');
            var db = parts.Length >= 2 ? string.Join(".", parts, 0, parts.Length - 1) : parts[0];
            return (db, parts.Length >= 3);
        }
    }
}
