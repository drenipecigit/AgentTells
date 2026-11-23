using AgentTells.Shop.Data;
using AgentTells.Shop.RequestLogging;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace AgentTells.Tests;

public class RequestLogDatabaseTests
{
    private static IConfiguration MakeConfiguration(Dictionary<string, string?> settings)
    {
        ConfigurationBuilder builder = new ConfigurationBuilder();
        builder.AddInMemoryCollection(settings);
        return builder.Build();
    }

    // One column as PRAGMA table_info describes it, written as "Name Type NotNull PrimaryKey".
    private static List<string> DescribeColumns(string connectionString)
    {
        List<string> columns = new List<string>();
        using SqliteConnection connection = new SqliteConnection(connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info(RequestLog)";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string name = reader.GetString(1);
            string type = reader.GetString(2);
            long notNull = reader.GetInt64(3);
            long primaryKey = reader.GetInt64(5);
            columns.Add(name + " " + type + " " + notNull + " " + primaryKey);
        }
        return columns;
    }

    private static RequestLogEntry MakeEntry(string path)
    {
        RequestLogEntry entry = new RequestLogEntry();
        entry.TimeUtc = "2026-11-23T10:00:00.000Z";
        entry.Method = "GET";
        entry.Path = path;
        entry.StatusCode = 200;
        entry.DurationMs = 1.5;
        return entry;
    }

    [Fact]
    public void GetDatabasePath_Throws_WhenSettingIsMissing()
    {
        IConfiguration configuration = MakeConfiguration(new Dictionary<string, string?>());

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => RequestLogDatabase.GetDatabasePath(configuration, "C:\\content"));

        Assert.Equal("RequestLog:DatabasePath is missing in configuration.", error.Message);
    }

    [Fact]
    public void GetDatabasePath_Throws_WhenSettingIsEmpty()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["RequestLog:DatabasePath"] = "  ";
        IConfiguration configuration = MakeConfiguration(settings);

        Assert.Throws<InvalidOperationException>(
            () => RequestLogDatabase.GetDatabasePath(configuration, "C:\\content"));
    }

    [Fact]
    public void GetDatabasePath_PutsRelativePathInContentRoot()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["RequestLog:DatabasePath"] = "requestlog.db";
        IConfiguration configuration = MakeConfiguration(settings);

        string path = RequestLogDatabase.GetDatabasePath(configuration, AppContext.BaseDirectory);

        Assert.Equal(Path.Combine(AppContext.BaseDirectory, "requestlog.db"), path);
    }

    [Fact]
    public void GetDatabasePath_KeepsAbsolutePath()
    {
        string absolutePath = Path.Combine(AppContext.BaseDirectory, "somewhere", "log.db");
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["RequestLog:DatabasePath"] = absolutePath;
        IConfiguration configuration = MakeConfiguration(settings);

        string path = RequestLogDatabase.GetDatabasePath(configuration, "C:\\content");

        Assert.Equal(absolutePath, path);
    }

    [Fact]
    public void GetDatabasePath_DoesNotReadTheShopSetting()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["Shop:DatabasePath"] = "shop.db";
        IConfiguration configuration = MakeConfiguration(settings);

        Assert.Throws<InvalidOperationException>(
            () => RequestLogDatabase.GetDatabasePath(configuration, "C:\\content"));
    }

    // This is the format contract: the sensor will read exactly these columns.
    [Fact]
    public void EnsureCreated_MakesTableWithExactlyTheFormatColumns()
    {
        using TestDatabase database = new TestDatabase("requestlog-test-");

        RequestLogDatabase.EnsureCreated(database.ConnectionString);

        List<string> expected = new List<string>();
        expected.Add("Id INTEGER 0 1");
        expected.Add("TimeUtc TEXT 1 0");
        expected.Add("Method TEXT 1 0");
        expected.Add("Path TEXT 1 0");
        expected.Add("StatusCode INTEGER 1 0");
        expected.Add("DurationMs REAL 1 0");
        expected.Add("ClientIp TEXT 0 0");
        expected.Add("UserAgent TEXT 0 0");
        expected.Add("Referer TEXT 0 0");
        expected.Add("AcceptLanguage TEXT 0 0");
        expected.Add("Accept TEXT 0 0");
        expected.Add("SecFetchMode TEXT 0 0");
        expected.Add("SecFetchDest TEXT 0 0");
        expected.Add("VisitorId TEXT 0 0");
        expected.Add("VisitorCookieSent INTEGER 0 0");
        expected.Add("UserId TEXT 0 0");
        Assert.Equal(expected, DescribeColumns(database.ConnectionString));
    }

    [Fact]
    public void EnsureCreated_Twice_KeepsExistingRows()
    {
        using TestDatabase database = new TestDatabase("requestlog-test-");
        RequestLogDatabase.EnsureCreated(database.ConnectionString);
        RequestLogWriter writer = new RequestLogWriter(database.ConnectionString);
        writer.Write(MakeEntry("/first"));

        RequestLogDatabase.EnsureCreated(database.ConnectionString);

        List<RequestLogEntry> rows = RequestLogReader.ReadAll(database.ConnectionString);
        Assert.Single(rows);
        Assert.Equal("/first", rows[0].Path);
    }

    [Fact]
    public void EnsureCreated_DoesNotTouchTheShopTables()
    {
        using TestDatabase database = new TestDatabase("requestlog-test-");

        RequestLogDatabase.EnsureCreated(database.ConnectionString);

        using SqliteConnection connection = new SqliteConnection(database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name";
        List<string> tables = new List<string>();
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            tables.Add(reader.GetString(0));
        }
        Assert.Equal(new List<string> { "RequestLog" }, tables);
    }

    [Fact]
    public void MakeConnectionString_FromShopDatabase_WorksForTheLogFile()
    {
        using TestDatabase database = new TestDatabase("requestlog-test-");
        string connectionString = ShopDatabase.MakeConnectionString(database.FilePath);

        RequestLogDatabase.EnsureCreated(connectionString);

        Assert.True(File.Exists(database.FilePath));
    }
}
