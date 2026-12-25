using Polly.CircuitBreaker;
using Polly.Timeout;
using System.Net;

namespace HeroesDataParser.Extensions.Tests;

[TestClass]
public class ServiceCollectionExtensionsTests
{
    private const int RequestCount = 10;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task AddCoreServices_BlizzardHttpClientTryTimesOut_IsTriedAgain()
    {
        // arrange
        int tries = 0;
        using TestHttpMessageHandler handler = new(async cancellationToken =>
        {
            // only the first try gets no response
            if (Interlocked.Increment(ref tries) == 1)
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        await using ServiceProvider serviceProvider = CreateServiceProvider(handler, timeoutSeconds: 1);
        using HttpClient httpClient = CreateHttpClient(serviceProvider, Constants.HttpClientBlizzard);

        // act
        await SendRequest(httpClient);

        // assert
        handler.SentRequests.Should().Be(2);

        // the try that timed out is not a failed request, as the request got a response in the end
        serviceProvider.GetRequiredService<ConnectionMonitor>().GetSnapshot().Should().Be(new ConnectionSnapshot(1, 0));
    }

    [TestMethod]
    [DataRow(Constants.HttpClientBlizzard)]
    [DataRow(Constants.HttpClientBlizzardMissingFiles)]
    public async Task AddCoreServices_NoTimeout_HttpClientHasInfiniteTimeout(string httpClientName)
    {
        // arrange
        using TestHttpMessageHandler handler = new(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
        await using ServiceProvider serviceProvider = CreateServiceProvider(handler, timeoutSeconds: 0);

        // act
        using HttpClient httpClient = CreateHttpClient(serviceProvider, httpClientName);
        await SendRequest(httpClient);

        // assert
        httpClient.Timeout.Should().Be(Timeout.InfiniteTimeSpan);
        handler.SentRequests.Should().Be(1);
    }

    [TestMethod]
    [DataRow(Constants.HttpClientBlizzard)]
    [DataRow(Constants.HttpClientBlizzardMissingFiles)]
    public async Task AddCoreServices_LargestTimeout_SendsRequest(string httpClientName)
    {
        // arrange
        using TestHttpMessageHandler handler = new(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
        await using ServiceProvider serviceProvider = CreateServiceProvider(handler, timeoutSeconds: int.MaxValue);

        // act
        using HttpClient httpClient = CreateHttpClient(serviceProvider, httpClientName);
        await SendRequest(httpClient);

        // assert
        handler.SentRequests.Should().Be(1);
    }

    [TestMethod]
    public async Task AddCoreServices_MissingFilesHttpClientTryTimesOut_IsNotTriedAgain()
    {
        // arrange
        using TestHttpMessageHandler handler = new(async cancellationToken =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        await using ServiceProvider serviceProvider = CreateServiceProvider(handler, timeoutSeconds: 1);
        using HttpClient httpClient = CreateHttpClient(serviceProvider, Constants.HttpClientBlizzardMissingFiles);

        // act
        Func<Task> act = () => SendRequest(httpClient);

        // assert
        await act.Should().ThrowAsync<TimeoutRejectedException>();
        handler.SentRequests.Should().Be(1);
    }

    [TestMethod]
    [DataRow(typeof(HttpRequestException))] // no connection
    [DataRow(typeof(TimeoutRejectedException))] // timed out
    public async Task AddCoreServices_MissingFilesHttpClientWithFailingConnections_StopsSendingRequests(Type exceptionType)
    {
        // arrange
        using TestHttpMessageHandler handler = new(_ => throw (Exception)Activator.CreateInstance(exceptionType)!);
        await using ServiceProvider serviceProvider = CreateServiceProvider(handler);
        using HttpClient httpClient = CreateHttpClient(serviceProvider, Constants.HttpClientBlizzardMissingFiles);

        await Task.WhenAll(Enumerable.Range(0, RequestCount).Select(async _ =>
        {
            Func<Task> act = () => SendRequest(httpClient);
            await act.Should().ThrowAsync<Exception>();
        }));

        int sentRequests = handler.SentRequests;

        // act
        Func<Task> act = () => SendRequest(httpClient);

        // assert
        await act.Should().ThrowAsync<BrokenCircuitException>();
        handler.SentRequests.Should().Be(sentRequests);
    }

    [TestMethod]
    public async Task AddCoreServices_MissingFilesHttpClientWithNotFoundResponses_KeepsSendingRequests()
    {
        // arrange
        using TestHttpMessageHandler handler = new(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        await using ServiceProvider serviceProvider = CreateServiceProvider(handler);
        using HttpClient httpClient = CreateHttpClient(serviceProvider, Constants.HttpClientBlizzardMissingFiles);

        // act
        for (int i = 0; i < RequestCount; i++)
        {
            await SendRequest(httpClient);
        }

        // assert
        handler.SentRequests.Should().Be(RequestCount);
    }

    private static ServiceProvider CreateServiceProvider(TestHttpMessageHandler handler, int timeoutSeconds = Constants.HttpClientTimeoutSeconds)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddCoreServices();
        services.Configure<HttpClientOptions>(options => options.TimeoutSeconds = timeoutSeconds);
        services.ConfigureHttpClientDefaults(builder => builder.ConfigurePrimaryHttpMessageHandler(() => handler));

        return services.BuildServiceProvider();
    }

    private static HttpClient CreateHttpClient(ServiceProvider serviceProvider, string httpClientName) =>
        serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(httpClientName);

    private async Task SendRequest(HttpClient httpClient)
    {
        using HttpResponseMessage response = await httpClient.GetAsync(new Uri("http://localhost/file"), TestContext.CancellationToken);
    }

    private sealed class TestHttpMessageHandler(Func<CancellationToken, Task<HttpResponseMessage>> getResponse) : HttpMessageHandler
    {
        private int _sentRequests;

        public int SentRequests => Volatile.Read(ref _sentRequests);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _sentRequests);

            return getResponse(cancellationToken);
        }
    }
}
