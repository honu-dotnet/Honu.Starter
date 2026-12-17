using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.OData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Honu.Starter.Api.Tests;

/// <summary>
/// The OData endpoints of the api over the sample data (Data/DatabaseInitializer.cs): query options, navigation,
/// derived types of the abstract Job, writes and $ref links. These are the requests the mobile app makes; when an
/// update of Honu.OData, EF Core or the generated model breaks one of them, this fails.
/// When you replace the sample model, rewrite these tests for your entities.
/// </summary>
public sealed class ApiTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public ApiTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _client.BaseAddress = new Uri(_client.BaseAddress!, ApiFactory.ServiceRoot);
    }

    [Fact]
    public async Task Metadata_lists_every_entity_set()
    {
        string metadata = await _client.GetStringAsync("$metadata", TestContext.Current.CancellationToken);

        foreach (var set in new[] { "Machines", "Locations", "Jobs", "PreventiveJobs", "CorrectiveJobs", "ServiceRequests", "Parts" })
        {
            Assert.Contains($"EntitySet Name=\"{set}\"", metadata);
        }
    }

    [Fact]
    public async Task Query_options_and_navigation_work()
    {
        var machines = await GetValuesAsync("Machines?$filter=ParentMachineId eq null&$orderby=Code&$select=Code&$expand=Location($select=Code),Components($select=Code)&$count=true");
        Assert.Equal(["M-001", "M-002", "M-003"], machines.Select(m => m.GetProperty("Code").GetString()));
        Assert.Equal("HALL-A", machines[0].GetProperty("Location").GetProperty("Code").GetString());
        Assert.Equal("M-001-SP", machines[0].GetProperty("Components")[0].GetProperty("Code").GetString());

        int lathe = await IdOfAsync("Machines", "Code eq 'M-001'");
        var components = await GetValuesAsync($"Machines({lathe})/Components");
        Assert.Single(components);

        var lowStock = await GetValuesAsync("Parts?$filter=InStock le ReorderLevel");
        Assert.Equal("P-SEAL-80", Assert.Single(lowStock).GetProperty("Code").GetString());
    }

    [Fact]
    public async Task Jobs_come_as_their_derived_types()
    {
        var jobs = await GetValuesAsync("Jobs?$orderby=Number&$select=Number");
        Assert.Contains(jobs, j => j.GetProperty("@odata.type").GetString() == "#app.PreventiveJob");
        Assert.Contains(jobs, j => j.GetProperty("@odata.type").GetString() == "#app.CorrectiveJob");

        var corrective = await GetValuesAsync("CorrectiveJobs?$expand=FaultCode($select=Code),PartUsages($expand=Part($select=Code))");
        var job = Assert.Single(corrective);
        Assert.Equal("MECH-LEAK", job.GetProperty("FaultCode").GetProperty("Code").GetString());
        Assert.Equal(2, job.GetProperty("PartUsages").GetArrayLength());
    }

    [Fact]
    public async Task Entities_can_be_created_updated_and_deleted()
    {
        int press = await IdOfAsync("Machines", "Code eq 'M-002'");

        // a derived type posted to the set of its abstract base, with a reference bound by @odata.bind
        var created = await SendAsync(HttpMethod.Post, "Jobs", new Dictionary<string, object?>
        {
            ["@odata.type"] = "#app.CorrectiveJob",
            ["Number"] = "JOB-TEST-1",
            ["Subject"] = "Created by a test",
            ["State"] = "Planned",
            ["Urgency"] = "Low",
            ["PlannedStart"] = "2026-12-20T07:00:00Z",
            ["CreatedAt"] = "2026-12-17T07:00:00Z",
            ["CausedDowntime"] = false,
            ["Machine@odata.bind"] = $"Machines({press})",
        }, HttpStatusCode.Created);
        int id = created.GetProperty("Id").GetInt32();
        Assert.Equal(press, created.GetProperty("MachineId").GetInt32());

        await SendAsync(HttpMethod.Patch, $"Jobs({id})", new Dictionary<string, object?>
        {
            ["@odata.type"] = "#app.CorrectiveJob",
            ["State"] = "Released",
        }, HttpStatusCode.NoContent);
        Assert.Equal("Released", (await GetAsync($"Jobs({id})")).GetProperty("State").GetString());

        await SendAsync(HttpMethod.Delete, $"Jobs({id})", null, HttpStatusCode.NoContent);
        var response = await _client.GetAsync($"Jobs({id})", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>
    /// A date read and written back must stay the same day, wherever the service runs. Without UTC in Program.cs a
    /// server in Prague sends 2019-05-01 as 2019-05-01T00:00:00+02:00, the app reads it as 30 April and saves that.
    /// </summary>
    [Fact]
    public async Task Dates_do_not_depend_on_the_time_zone_of_the_server()
    {
        // checked directly too: on a server in UTC (CI) the requests below pass even without the setting
        Assert.Equal(TimeZoneInfo.Utc, _factory.Services.GetRequiredService<IOptions<ODataOptions>>().Value.TimeZone);

        int lathe = await IdOfAsync("Machines", "Code eq 'M-001'");
        string? installedOn = (await GetAsync($"Machines({lathe})")).GetProperty("InstalledOn").GetString();
        Assert.Equal("2019-05-01T00:00:00Z", installedOn);

        await SendAsync(HttpMethod.Patch, $"Machines({lathe})", new Dictionary<string, object?> { ["InstalledOn"] = installedOn }, HttpStatusCode.NoContent);
        Assert.Equal(installedOn, (await GetAsync($"Machines({lathe})")).GetProperty("InstalledOn").GetString());
    }

    [Fact]
    public async Task References_can_be_linked()
    {
        int job = await IdOfAsync("Jobs", "Number eq 'JOB-0001'");
        int technician = await IdOfAsync("Technicians", "FullName eq 'Jan Novák'");
        string url = $"Jobs({job})/Technicians/$ref";

        // a relative @odata.id needs @odata.context (OData JSON), without it the request is invalid
        await SendAsync(HttpMethod.Post, url, new Dictionary<string, object?> { ["@odata.id"] = $"Technicians({technician})" }, HttpStatusCode.BadRequest);

        await SendAsync(HttpMethod.Post, url, new Dictionary<string, object?>
        {
            ["@odata.context"] = new Uri(_client.BaseAddress!, "$metadata#$ref").ToString(),
            ["@odata.id"] = $"Technicians({technician})",
        }, HttpStatusCode.NoContent);
        Assert.Contains(await GetValuesAsync($"Jobs({job})/Technicians"), t => t.GetProperty("Id").GetInt32() == technician);

        await SendAsync(HttpMethod.Delete, $"Jobs({job})/Technicians({technician})/$ref", null, HttpStatusCode.NoContent);
        Assert.DoesNotContain(await GetValuesAsync($"Jobs({job})/Technicians"), t => t.GetProperty("Id").GetInt32() == technician);
    }

    private async Task<JsonElement> GetAsync(string url)
    {
        var response = await _client.GetAsync(url, TestContext.Current.CancellationToken);
        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode, $"GET {url}: {(int)response.StatusCode} {body}");
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    private async Task<JsonElement[]> GetValuesAsync(string url) => [.. (await GetAsync(url)).GetProperty("value").EnumerateArray()];

    private async Task<int> IdOfAsync(string set, string filter)
        => Assert.Single(await GetValuesAsync($"{set}?$filter={filter}&$select=Id")).GetProperty("Id").GetInt32();

    private async Task<JsonElement> SendAsync(HttpMethod method, string url, object? body, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(method, url) { Content = body == null ? null : JsonContent.Create(body) };
        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);
        string text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == expected, $"{method} {url}: expected {(int)expected}, got {(int)response.StatusCode} {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
    }
}
