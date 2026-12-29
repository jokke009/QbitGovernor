using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using QbitGovernor.Service;
using QbitGovernor.Shared.Hubs;
using QbitGovernor.Shared.Models;
using Xunit;
using Server = QbitGovernor.Shared.Hubs.HubConstants.Server;

namespace QbitGovernor.Tests;

public sealed class GovernorTests : IAsyncLifetime
{
    private const string Key = "qbt_ABCDEFGHIJKLMNOPQRSTUVWXYZ12";
    private readonly string _data = Directory.CreateTempSubdirectory("governor-").FullName;
    private readonly ConcurrentQueue<string> _priorities = new();
    private readonly ConcurrentQueue<(string Hashes, string DeleteFiles)> _removals = new();
    private readonly WebApplication _qb;
    private readonly WebApplicationFactory<Program> _factory;
    private HubConnection _hub = null!;
    private string Endpoint => _qb.Urls.Single();

    public GovernorTests()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _qb = builder.Build();
        _qb.MapPost("/api/v2/auth/login", async (HttpContext context) =>
        {
            var form = await context.Request.ReadFormAsync();
            if (form["password"] != "test-password") return "Fails.";
            context.Response.Cookies.Append("SID", "test-session");
            return "Ok.";
        });
        _qb.MapPost("/api/v2/auth/logout", () => "Ok.");
        _qb.MapGet("/api/v2/torrents/info", (HttpContext context) =>
        {
            if (context.Request.Headers.Authorization != $"Bearer {Key}" &&
                context.Request.Cookies["SID"] != "test-session")
                return Results.Unauthorized();
            return Results.Json(new[]
            {
                new { hash = "active", progress = 0.1, amount_left = 3_000_000_000L },
                new { hash = "paused", progress = 0.5, amount_left = 2_500_000_000L },
                new { hash = "complete", progress = 1.0, amount_left = 0L },
                new { hash = "seed", progress = 1.0, amount_left = 0L }
            });
        });
        _qb.MapGet("/api/v2/sync/maindata", (int rid) => rid switch
        {
            0 => Results.Json(new { rid = 1, full_update = true, server_state = new { free_space_on_disk = 750_000_000_000L } }),
            1 => Results.Json(new { rid = 2, full_update = false }),
            2 => Results.Json(new { rid = 3, server_state = new { free_space_on_disk = 0L } }),
            _ => Results.Json(new { rid = 4, full_update = true })
        });
        _qb.MapGet("/api/v2/transfer/info", () => new { dl_info_speed = 1000, up_info_speed = 2000 });
        _qb.MapGet("/api/v2/torrents/files", (string hash) => hash == "paused" ? [] : new[]
        {
            new { index = 0, name = "folder/notes.TXT", size = 2000000, priority = 1 },
            new { index = 1, name = "notes.txt.mp4", size = 2000000, priority = 1 },
            new { index = 2, name = "small.bin", size = 10, priority = 1 },
            new { index = 3, name = "ignored.txt", size = 10, priority = 0 }
        });
        _qb.MapPost("/api/v2/torrents/filePrio", async (HttpContext context) =>
        {
            var form = await context.Request.ReadFormAsync();
            _priorities.Enqueue($"{form["hash"]}:{form["id"]}:{form["priority"]}");
        });
        _qb.MapPost("/api/v2/torrents/delete", async (HttpContext context) =>
        {
            var form = await context.Request.ReadFormAsync();
            _removals.Enqueue((form["hashes"].ToString(), form["deleteFiles"].ToString()));
        });

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.ConfigureAppConfiguration(config => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["QBITGOVERNOR_DATA_DIR"] = _data })));
        _factory.UseKestrel(0);
    }

    public async Task InitializeAsync()
    {
        await _qb.StartAsync();
        using var client = _factory.CreateClient();
        var url = new Uri(client.BaseAddress!, HubConstants.HubPath);
        _hub = new HubConnectionBuilder().WithUrl(url).Build();
        await _hub.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _hub.DisposeAsync();
        await _factory.DisposeAsync();
        await _qb.StopAsync();
        await _qb.DisposeAsync();
        Directory.Delete(_data, recursive: true);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task ConnectionTestUsesSelectedCredentialsWithoutSaving(bool useKey, bool valid)
    {
        var request = new ConnectionTestRequest(Guid.NewGuid(), Endpoint, "user",
            valid ? "test-password" : "wrong", useKey, valid ? Key : "qbt_" + new string('A', 28));
        var result = await _hub.InvokeAsync<ConnectionTestResult>(Server.TestConnection, request);
        Assert.Equal(valid, result.Success);
        Assert.Empty(_priorities);
        Assert.Empty(_removals);
        Assert.Empty(Directory.GetFiles(_data));
    }

    [Fact]
    public async Task FreeSpaceTracksIncrementalUpdatesAndClearsOnFullRefresh()
    {
        using var api = new QbitService(Endpoint, NullLogger.Instance, Key);
        Assert.Equal(750_000_000_000L, await api.GetFreeSpaceAsync(default));
        Assert.Equal(750_000_000_000L, await api.GetFreeSpaceAsync(default));
        Assert.Equal(0L, await api.GetFreeSpaceAsync(default));
        Assert.Null(await api.GetFreeSpaceAsync(default));
    }

    [Fact]
    public async Task ManualActionsUseSavedFiltersAndKeepDownloadedFiles()
    {
        var instance = new SettingsDto
        {
            ServerBaseEndPoint = Endpoint, Enabled = true, UseApiKey = true, ApiKey = Key,
            ExtFilters = [".txt"], MinFileSizeFilter = 1, FilterFiles = false
        };
        var settings = new GovernorSettings { Instances = [instance] };
        var saved = await _hub.InvokeAsync<GovernorSettings>(Server.SaveSettings, settings);
        Assert.True(saved.Instances.Single().HasApiKey);
        Assert.Empty(saved.Instances.Single().ApiKey);
        await _hub.InvokeAsync<GovernorSettings>(Server.SaveSettings, saved);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        InstanceStatus row;
        do
        {
            await Task.Delay(100, timeout.Token);
            var status = await _hub.InvokeAsync<GovernorStatus>(Server.GetStatus, timeout.Token);
            row = Assert.Single(status.Instances);
        } while (row.State != ConnectionState.Connected);
        Assert.Equal(1000, row.DownloadSpeed);
        Assert.Equal(2000, row.UploadSpeed);
        Assert.Equal(2, row.CompletedCount);
        Assert.Equal(5_500_000_000L, row.RemainingBytes);
        Assert.Equal(750_000_000_000L, row.FreeSpaceBytes);
        Assert.Empty(_priorities);

        var skip = await _hub.InvokeAsync<TorrentActionResult>(
            Server.RunTorrentAction, row.Id, row.Endpoint, TorrentAction.SkipFiles);
        Assert.True(skip.Success, skip.Message);
        Assert.Equal("active:0|2:0", Assert.Single(_priorities));

        var remove = await _hub.InvokeAsync<TorrentActionResult>(
            Server.RunTorrentAction, row.Id, row.Endpoint, TorrentAction.RemoveCompleted);
        Assert.True(remove.Success, remove.Message);
        Assert.Equal(("complete|seed", "false"), Assert.Single(_removals));

        var stopped = await _hub.InvokeAsync<GovernorStatus>(Server.SetMonitoring, false);
        var stoppedRow = Assert.Single(stopped.Instances);
        Assert.Equal(ConnectionState.Stopped, stoppedRow.State);
        Assert.Null(stoppedRow.CompletedCount);
        Assert.Null(stoppedRow.RemainingBytes);
        Assert.Null(stoppedRow.FreeSpaceBytes);
        var blocked = await _hub.InvokeAsync<TorrentActionResult>(
            Server.RunTorrentAction, row.Id, row.Endpoint, TorrentAction.RemoveCompleted);
        Assert.False(blocked.Success);
        Assert.Single(_removals);
    }
}
