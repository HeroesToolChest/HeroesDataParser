using Polly.CircuitBreaker;
using System.Net;

namespace HeroesDataParser.Extensions.Tests;

[TestClass]
public class ServiceCollectionExtensionsTests
{
    private const int RequestCount = 10;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(typeof(HttpRequestException))] // no connection
    [DataRow(typeof(TaskCanceledException))] // timed out
    public async Task AddCoreServices_MissingFilesHttpClientWithFailingConnections_StopsSendingRequests(Type exceptionType)
    {
        // arrange
        using TestHttpMessageHandler handler = new(() => throw (Exception)Activator.CreateInstance(exceptionType)!);
        await using ServiceProvider serviceProvider = CreateServiceProvider(handler);
        using HttpClient httpClient = CreateMissingFilesHttpClient(serviceProvider);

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
        using TestHttpMessageHandler handler = new(() => new HttpResponseMessage(HttpStatusCode.NotFound));
        await using ServiceProvider serviceProvider = CreateServiceProvider(handler);
        using HttpClient httpClient = CreateMissingFilesHttpClient(serviceProvider);

        // act
        for (int i = 0; i < RequestCount; i++)
        {
            await SendRequest(httpClient);
        }

        // assert
        handler.SentRequests.Should().Be(RequestCount);
    }

    private static ServiceProvider CreateServiceProvider(TestHttpMessageHandler handler)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddCoreServices();
        services
            .AddHttpClient(Constants.HttpClientBlizzardMissingFiles)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        return services.BuildServiceProvider();
    }

    private static HttpClient CreateMissingFilesHttpClient(ServiceProvider serviceProvider) =>
        serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(Constants.HttpClientBlizzardMissingFiles);

    private async Task SendRequest(HttpClient httpClient)
    {
        using HttpResponseMessage response = await httpClient.GetAsync(new Uri("http://localhost/file"), TestContext.CancellationToken);
    }

    private sealed class TestHttpMessageHandler(Func<HttpResponseMessage> getResponse) : HttpMessageHandler
    {
        private int _sentRequests;

        public int SentRequests => Volatile.Read(ref _sentRequests);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _sentRequests);

            return Task.FromResult(getResponse());
        }
    }
}
