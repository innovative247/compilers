using ibsCompiler;
using ibsCompiler.Configuration;

namespace LiveCompile.Tests;

/// <summary>table_locations entries in option, hard-coded and exact form.</summary>
public sealed class TableLocationParseTests
{
    private static string Resolve(string s) => s.Replace("&dbarc&", "sbnarc");
    private static TableLocation P(string line) => TableLocation.Parse(line, Resolve);

    [Theory]
    [InlineData("->ma_alarmlog_arc\t\t&dbarc& # 07.02.7179")]
    [InlineData("->ma_alarmlog_arc   &dbarc&   07.02.7179")]
    public void OptionForm(string line)
    {
        var l = P(line);
        Assert.Equal("ma_alarmlog_arc", l.Table);
        Assert.Equal("sbnarc..ma_alarmlog_arc", l.QualifiedName(SQLServerTypes.MSSQL));
        Assert.Equal("sbnarc", l.Database);
        Assert.Equal(("dbarc", "sbnarc", "sbnarc..ma_alarmlog_arc"), (l.LogicalDb, l.PhysicalDb, l.DbTable));
        Assert.True(l.WritesRow(SQLServerTypes.MSSQL));
    }

    [Theory]
    [InlineData("->t1   sbnarc", "sbnarc..t1", "sbnarc", false)]
    [InlineData("->t2   sbnarc..", "sbnarc..t2", "sbnarc", false)]
    [InlineData("->t3   sbnarc.dbo.", "sbnarc.dbo.t3", "sbnarc", false)]
    [InlineData("->t4   sbnarc_db.sbnarc.dbo.", "sbnarc_db.sbnarc.dbo.t4", "sbnarc_db.sbnarc", true)]
    [InlineData("->t5   &dbarc&..", "sbnarc..t5", "sbnarc", false)]
    [InlineData("-> t6   &dbarc&", "sbnarc..t6", "sbnarc", false)]
    public void Forms(string line, string qualified, string db, bool remote)
    {
        var l = P(line);
        Assert.Equal(qualified, l.QualifiedName(SQLServerTypes.MSSQL));
        Assert.Equal(qualified, l.QualifiedName(SQLServerTypes.SYBASE));
        Assert.Equal(db, l.Database);
        Assert.Equal(remote, l.IsRemote);
        Assert.Equal(!remote, l.WritesRow(SQLServerTypes.MSSQL));
        Assert.Equal(!remote, l.WritesRow(SQLServerTypes.POSTGRES));
        if (!remote) Assert.Equal((db, qualified), (l.PhysicalDb, l.DbTable));
    }

    [Theory]
    [InlineData("->t1   sbnarc")]
    [InlineData("->t2   sbnarc..")]
    [InlineData("->t3   sbnarc.dbo.")]
    public void HardCodedAndExact_LogicalDbBlank(string line) => Assert.Equal("", P(line).LogicalDb);

    [Fact]
    public void Postgres_OptionAndHardCoded_UsePgQualifiedName()
    {
        Assert.Equal("sbnarc.ma_alarmlog_arc",
            P("->ma_alarmlog_arc\t&dbarc& # 07.02.7179").QualifiedName(SQLServerTypes.POSTGRES));
        Assert.Equal("sbnarc.t1", P("->t1   sbnarc").QualifiedName(SQLServerTypes.POSTGRES));
        Assert.Equal("sbnarc.\"w#t9\"", P("->w#t9   sbnarc").QualifiedName(SQLServerTypes.POSTGRES));
    }

    [Theory]
    [InlineData("->t10   sbnarc.")]
    [InlineData("->t10   dbo.")]
    public void OnePartExact_NoRowExceptPostgres(string line)
    {
        var l = P(line);
        var part = line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1];
        Assert.Equal(part + "t10", l.QualifiedName(SQLServerTypes.MSSQL));
        Assert.Equal(part.TrimEnd('.'), l.Database);
        Assert.False(l.IsRemote);
        Assert.False(l.WritesRow(SQLServerTypes.MSSQL));
        Assert.False(l.WritesRow(SQLServerTypes.SYBASE));
        Assert.True(l.WritesRow(SQLServerTypes.POSTGRES));
    }

    [Theory]
    [InlineData("->t11   &dbarc&07.02.1")]
    [InlineData("->t11   x&dbarc&y")]
    public void TextJoinedToOption_Throws_NamingLine(string line)
    {
        var ex = Assert.Throws<FormatException>(() => TableLocation.Parse(line, Resolve, 4));
        Assert.Contains("line 4", ex.Message);
        Assert.Contains(line, ex.Message);
    }

    [Fact]
    public void Postgres_Exact_WrittenTextPlusQuotedTable()
    {
        var l = P("->w#t7   sbnarc.");
        Assert.Equal("sbnarc.\"w#t7\"", l.QualifiedName(SQLServerTypes.POSTGRES));
        Assert.Equal("sbnarc", l.Database);
    }

    [Fact]
    public void UnresolvedOption_FlowsThrough()
    {
        var l = P("->t9   &dbnone&");
        Assert.Equal("&dbnone&..t9", l.QualifiedName(SQLServerTypes.MSSQL));
        Assert.Equal("&dbnone&", l.Database);
        Assert.Equal("dbnone", l.LogicalDb);
    }

    [Theory]
    [InlineData("->t8")]
    [InlineData("->t8   # 07.02.1")]
    [InlineData("->")]
    public void NoLocation_Throws_NamingLine(string line)
    {
        var ex = Assert.Throws<FormatException>(() => TableLocation.Parse(line, Resolve, 7));
        Assert.Contains("line 7", ex.Message);
        Assert.Contains(line, ex.Message);
    }

    [Theory]
    [InlineData("->ma_alarmlog_arc\t&dbarc& # 07.02.7179", "sbnarc", "ma_alarmlog_arc")]
    [InlineData("->t2   sbnarc..", "sbnarc", "t2")]
    [InlineData("->t3   sbnarc.dbo.", "sbnarc", "t3")]
    public void SplitQualified_Local(string line, string db, string table)
    {
        var (d, t, remote) = TableLocation.SplitQualified(P(line).QualifiedName(SQLServerTypes.MSSQL));
        Assert.Equal((db, table, false), (d, t, remote));
    }

    [Fact]
    public void SplitQualified_Remote()
    {
        var (d, t, remote) = TableLocation.SplitQualified(P("->t4   sbnarc_db.sbnarc.dbo.").QualifiedName(SQLServerTypes.MSSQL));
        Assert.True(remote);
        Assert.Equal(("sbnarc_db.sbnarc", "t4"), (d, t));
    }

    [Theory]
    [InlineData("plain")]
    [InlineData("sbnarc.ma_alarmlog_arc")]
    [InlineData("sbnarc.\"w#t7\"")]
    public void SplitQualified_NoDatabase_LeavesNameWhole(string name) =>
        Assert.Equal(((string?)null, name, false), TableLocation.SplitQualified(name));
}

[Collection("ConsoleError")]
public sealed class TableLocationMergeTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "tableloc-" + Guid.NewGuid().ToString("N"));
    private readonly string _setup;
    private readonly CommandVariables _cmd = new() { OutFile = "", Server = "nosuchserver" };

    public TableLocationMergeTests()
    {
        _setup = Path.Combine(_root, "css", "setup");
        Directory.CreateDirectory(_setup);
        File.WriteAllLines(Path.Combine(_setup, "options.101"), new[]
        {
            "v:dbpro <<sbnpro>> pro database",
            "v:dbarc <<sbnarc>> archive database",
            "v:dbwrk <<sbnwork>> work database",
            "v:dbsta <<sbnsta>> static database",
            "v:dbmst <<sbnmaster>> master database",
        });
    }

    private ResolvedProfile Profile(SQLServerTypes d) => new()
    {
        ProfileName = "tableloc" + Path.GetFileName(_root), IsProfile = true, Company = "101",
        ServerType = d, IRPath = _root,
    };

    public void Dispose()
    {
        foreach (var d in new[] { SQLServerTypes.MSSQL, SQLServerTypes.POSTGRES })
            try { File.Delete(ibs_compiler_common.GetPath_ResolvedOptions(_cmd, Profile(d))); } catch { }
        try { Directory.Delete(_root, true); } catch { }
    }

    private Options Merge(SQLServerTypes d, params string[] lines)
    {
        File.WriteAllLines(Path.Combine(_setup, "table_locations"), lines);
        var o = new Options(_cmd, Profile(d), true);
        Assert.True(o.GenerateOptionFiles());
        return o;
    }

    [Theory]
    [InlineData("->t1   sbnarc", "t1", "sbnarc..t1", "sbnarc")]
    [InlineData("->t2   sbnarc..", "t2", "sbnarc..t2", "sbnarc")]
    [InlineData("->t3   sbnarc.dbo.", "t3", "sbnarc.dbo.t3", "sbnarc")]
    [InlineData("->t4   sbnarc_db.sbnarc.dbo.", "t4", "sbnarc_db.sbnarc.dbo.t4", "sbnarc_db.sbnarc")]
    public void Merge_NewForms(string line, string table, string qualified, string db)
    {
        var o = Merge(SQLServerTypes.MSSQL, line);
        Assert.Equal(qualified, o.ReplaceWord($"&{table}&"));
        Assert.Equal(db, o.ReplaceWord($"&db-{table}&"));
    }

    [Fact]
    public void Merge_AllForms_InOneSet()
    {
        var o = Merge(SQLServerTypes.MSSQL, "# header prose", "",
            "->ma_alarmlog_arc\t\t&dbarc& # 07.02.7179", "->t1   sbnarc", "->t2   sbnarc..", "->t4   sbnarc_db.sbnarc.dbo.");
        Assert.Equal("sbnarc..ma_alarmlog_arc", o.ReplaceWord("&ma_alarmlog_arc&"));
        Assert.Equal("sbnarc", o.ReplaceWord("&db-ma_alarmlog_arc&"));
        Assert.Equal("sbnarc..t1", o.ReplaceWord("&t1&"));
        Assert.Equal("sbnarc", o.ReplaceWord("&db-t1&"));
        Assert.Equal("sbnarc..t2", o.ReplaceWord("&t2&"));
        Assert.Equal("sbnarc", o.ReplaceWord("&db-t2&"));
        Assert.Equal("sbnarc_db.sbnarc.dbo.t4", o.ReplaceWord("&t4&"));
        Assert.Equal("sbnarc_db.sbnarc", o.ReplaceWord("&db-t4&"));
    }

    [Fact]
    public void Merge_Postgres()
    {
        var o = Merge(SQLServerTypes.POSTGRES, "->ma_alarmlog_arc\t&dbarc& # 07.02.7179", "->t1   sbnarc", "->w#t7   sbnarc.");
        Assert.Equal("sbnarc.ma_alarmlog_arc", o.ReplaceWord("&ma_alarmlog_arc&"));
        Assert.Equal("sbnarc.t1", o.ReplaceWord("&t1&"));
        Assert.Equal("sbnarc.\"w#t7\"", o.ReplaceWord("&w#t7&"));
    }

    [Fact]
    public void Merge_NoLocation_FailsNamingLine()
    {
        File.WriteAllLines(Path.Combine(_setup, "table_locations"), new[] { "# header", "->t1   sbnarc", "->t8" });
        var o = new Options(_cmd, Profile(SQLServerTypes.MSSQL), true);
        var ex = Assert.Throws<FormatException>(() => o.GenerateOptionFiles());
        Assert.Contains("line 3", ex.Message);
        Assert.Contains("->t8", ex.Message);
    }

    private List<string> CompileRows(string[] lines, SQLServerTypes type = SQLServerTypes.MSSQL)
    {
        File.WriteAllLines(Path.Combine(_setup, "table_locations"), lines);
        var rows = new List<string>();
        var db = new RecordingDb();
        db.OnBulkCopy = (t, f) => { if (t == "ibs..table_locations") rows.AddRange(File.ReadAllLines(f)); };
        Assert.True(compile_table_locations_main.Run(_cmd, Profile(type), db).Returncode);
        Assert.Contains("ibs..table_locations", db.BulkCopies);
        return rows;
    }

    [Fact]
    public void Compile_Rows_PerForm_NoRowForRemote()
    {
        var rows = CompileRows(new[] { "# header", "->ma_alarmlog_arc\t\t&dbarc& # 07.02.7179",
            "->t1   sbnarc", "->t2   sbnarc..", "->t3   sbnarc.dbo.", "->t4   sbnarc_db.sbnarc.dbo." });
        Assert.Equal(new[]
        {
            "ma_alarmlog_arc\tdbarc\tsbnarc\tsbnarc..ma_alarmlog_arc",
            "t1\t\tsbnarc\tsbnarc..t1",
            "t2\t\tsbnarc\tsbnarc..t2",
            "t3\t\tsbnarc\tsbnarc.dbo.t3",
        }, rows);
    }

    [Fact]
    public void Compile_OnePartExact_RowOnPostgresOnly()
    {
        var lines = new[] { "->t1   sbnarc", "->t10   sbnarc." };
        Assert.Equal(new[] { "t1		sbnarc	sbnarc..t1" }, CompileRows(lines, SQLServerTypes.MSSQL));
        Assert.Equal(new[] { "t1		sbnarc	sbnarc..t1" }, CompileRows(lines, SQLServerTypes.SYBASE));
        Assert.Equal(new[] { "t1		sbnarc	sbnarc..t1", "t10		sbnarc	sbnarc.t10" },
            CompileRows(lines, SQLServerTypes.POSTGRES));
    }

    // Option-form shapes of the shipped file; output must match the algorithm this type replaced, byte for byte.
    private static readonly string[] Fixture =
    {
        "# table_locations header prose",
        "   indented prose line",
        "",
        "->sys_globals\t\t&dbsta&\t07.02.3490",
        "->sys_globals_dtl   &dbsta&   07.02.3490",
        "->ma_alarmlog_arc\t&dbarc&\t07.02.7179 07.02.7201",
        "->ma_alarmlog_arc2\t&dbarc&   # 07.02.7179",
        "->w#export_inv79_1\t&dbwrk&",
        "->w#export_inv79_2 &dbwrk& 07.02.1",
        "->w#options\t\t\t&dbwrk&\t\t07.02.1\t07.02.2",
        "-> ma_spaced   &dbpro&",
        "->\tma_tabbed\t&dbpro&",
        "->options\t&dbmst&",
        "->ma_ins_services\t&dbmst&\t07.02.10",
        "->ma_acct\t&dbpro&\t07.02.11 07.02.12",
        "->ma_acct_dtl\t\t&dbpro&\t\t07.02.11",
        "->ma_zone   &dbpro&   07.02.13   07.02.14",
        "->w#ma_tmp\t&dbwrk&\t# work table",
        "->sbn_hist\t&dbarc&",
        "->sbn_hist_dtl\t&dbarc&\t07.02.15",
        "->ma_dealer\t&dbpro&\t07.02.16",
        "->ma_dealer_dtl &dbpro& 07.02.16",
        "->w#ma_report\t&dbwrk&\t07.02.17 07.02.18",
        "->ma_unknown\t&dbnone&\t07.02.19",
    };

    private static List<string> OldTokens(string[] lines, Func<string, string> replaceWord, SQLServerTypes type)
    {
        var tokens = new List<string>();
        foreach (var line in lines)
        {
            if (line.Trim().Length > 0 && line.Substring(0, 2).Trim() == "->")
            {
                var dbName = line.Substring(2, line.IndexOf("&") - 2).Trim();
                int i = line.IndexOf("&", 0);
                int j = line.IndexOf("&", i + 1);
                var dbLocation = replaceWord(line.Substring(i, j - i + 1));
                if (type == SQLServerTypes.POSTGRES)
                    tokens.Add(("&" + dbName + "&").PadRight(40) + ibs_compiler_common.PgQualifiedName(dbLocation, dbName));
                else
                    tokens.Add(("&" + dbName + "&").PadRight(40) + dbLocation + ".." + dbName);
                tokens.Add(("&db-" + dbName + "&").PadRight(40) + dbLocation);
            }
        }
        return tokens;
    }

    private static List<string> OldRows(string[] lines, Func<string, string> replaceWord)
    {
        var rows = new List<string>();
        foreach (var line in lines)
        {
            if (line.Length > 2 && line.Substring(0, 2) == "->")
            {
                var tblName = line.Substring(2, line.IndexOf("&") - 2).Replace('\t', ' ').Trim();
                int i = line.IndexOf("&", 0);
                int j = line.IndexOf("&", i + 1);
                var optName = line.Substring(i, j - i + 1);
                var dbName = replaceWord(optName);
                rows.Add($"{tblName}\t{optName.Replace("&", "")}\t{dbName}\t{dbName}..{tblName}");
            }
        }
        return rows;
    }

    [Theory]
    [InlineData(SQLServerTypes.MSSQL)]
    [InlineData(SQLServerTypes.SYBASE)]
    [InlineData(SQLServerTypes.POSTGRES)]
    public void NoRegression_Tokens(SQLServerTypes type)
    {
        Assert.True(Fixture.Count(TableLocation.IsEntry) >= 20);
        var o = Merge(type, Fixture);
        var expected = OldTokens(Fixture, o.ReplaceWord, type);
        var cache = File.ReadAllLines(ibs_compiler_common.GetPath_ResolvedOptions(_cmd, Profile(type)));
        Assert.Equal(expected, cache.TakeLast(expected.Count));
    }

    [Fact]
    public void NoRegression_Rows()
    {
        var rows = CompileRows(Fixture);
        var o = new Options(_cmd, Profile(SQLServerTypes.MSSQL), true);
        Assert.True(o.GenerateOptionFiles());
        Assert.Equal(OldRows(Fixture, o.ReplaceWord), rows);
    }
}
