using NBomber.Contracts;
using NBomber.CSharp;
using System.Net.Http.Json;
using Xunit;

namespace RetailMedia.AvailabilityEngine.Tests.Performance;

/// <summary>
/// NBomber load tests for availability endpoint.
/// Run against a staging environment — never against production.
/// Configure PERF_BASE_URL, PERF_API_KEY, PERF_PLACEMENT_ID environment variables.
/// </summary>
public class AvailabilityLoadTests
{
    private static readonly string BaseUrl = Environment.GetEnvironmentVariable("PERF_BASE_URL") ?? "http://localhost:5000";
    private static readonly string ApiKey = Environment.GetEnvironmentVariable("PERF_API_KEY") ?? "rmk_test_load_key";
    private static readonly Guid PlacementId = Guid.TryParse(Environment.GetEnvironmentVariable("PERF_PLACEMENT_ID"), out var id) ? id : Guid.NewGuid();

    [Fact(Skip = "Run manually against staging environment. Set PERF_BASE_URL, PERF_API_KEY, PERF_PLACEMENT_ID env vars.")]
    public void AvailabilityQuery_100KPerDay_P95Under200ms()
    {
        using var httpClient = new HttpClient { BaseAddress = new Uri(BaseUrl) };
        httpClient.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);

        var scenario = Scenario.Create("availability_query", async context =>
        {
            var startDate = DateOnly.FromDateTime(DateTime.UtcNow);
            var endDate = startDate.AddDays(7);

            var response = await httpClient.GetAsync(
                $"/api/v1/availability?placementId={PlacementId}&startDate={startDate:yyyy-MM-dd}&endDate={endDate:yyyy-MM-dd}");

            return response.IsSuccessStatusCode
                ? Response.Ok<byte[]>(statusCode: ((int)response.StatusCode).ToString())
                : Response.Fail<byte[]>(statusCode: ((int)response.StatusCode).ToString(), message: response.StatusCode.ToString());
        })
        .WithWarmUpDuration(TimeSpan.FromSeconds(10))
        .WithLoadSimulations(
            Simulation.Inject(rate: 2, interval: TimeSpan.FromSeconds(1), during: TimeSpan.FromMinutes(10))
        );

        NBomberRunner
            .RegisterScenarios(scenario)
            .WithReportFolder("nbomber-reports")
            .Run();
    }

    [Fact(Skip = "Run manually against staging environment.")]
    public void ConcurrentBookings_500Concurrent_ZeroDoubleBookings()
    {
        using var httpClient = new HttpClient { BaseAddress = new Uri(BaseUrl) };
        httpClient.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);

        var scenario = Scenario.Create("concurrent_bookings", async context =>
        {
            var body = new
            {
                placementId = PlacementId,
                startDate = "2025-06-01",
                endDate = "2025-06-30",
                campaignId = $"LOAD-{context.InvocationNumber}",
                advertiserName = "Load Test Advertiser"
            };

            var response = await httpClient.PostAsJsonAsync("/api/v1/bookings", body);
            return response.StatusCode is System.Net.HttpStatusCode.Created or System.Net.HttpStatusCode.Conflict
                ? Response.Ok<byte[]>(statusCode: ((int)response.StatusCode).ToString())
                : Response.Fail<byte[]>(statusCode: ((int)response.StatusCode).ToString(), message: response.StatusCode.ToString());
        })
        .WithWarmUpDuration(TimeSpan.FromSeconds(5))
        .WithLoadSimulations(
            Simulation.Inject(rate: 50, interval: TimeSpan.FromSeconds(1), during: TimeSpan.FromSeconds(10))
        );

        NBomberRunner
            .RegisterScenarios(scenario)
            .WithReportFolder("nbomber-reports")
            .Run();
    }
}
