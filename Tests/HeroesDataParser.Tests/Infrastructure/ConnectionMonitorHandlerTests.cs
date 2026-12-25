using Polly.Timeout;
using System.Net;

namespace HeroesDataParser.Infrastructure.Tests;

[TestClass]
public class ConnectionMonitorHandlerTests
{
    private readonly ConnectionMonitor _connectionMonitor = new();

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(HttpStatusCode.OK)]
    [DataRow(HttpStatusCode.NotFound)]
    [DataRow(HttpStatusCode.InternalServerError)]
    public async Task SendAsync_Response_AddsResponse(HttpStatusCode statusCode)
    {
        // arrange
        using HttpClient httpClient = CreateHttpClient(() => new HttpResponseMessage(statusCode));

        // act
        using HttpResponseMessage response = await httpClient.GetAsync(new Uri("http://localhost/file"), TestContext.CancellationToken);

        // assert
        response.StatusCode.Should().Be(statusCode);
        _connectionMonitor.GetSnapshot().Should().Be(new ConnectionSnapshot(1, 0));
    }

    [TestMethod]
    [DataRow(typeof(HttpRequestException))]
    [DataRow(typeof(TimeoutRejectedException))]
    public async Task SendAsync_NoResponse_AddsFailedRequestAndThrows(Type exceptionType)
    {
        // arrange
        using HttpClient httpClient = CreateHttpClient(() => throw (Exception)Activator.CreateInstance(exceptionType)!);

        // act
        Func<Task> act = () => httpClient.GetAsync(new Uri("http://localhost/file"), TestContext.CancellationToken);

        // assert
        (await act.Should().ThrowAsync<Exception>()).Which.Should().BeOfType(exceptionType);
        _connectionMonitor.GetSnapshot().Should().Be(new ConnectionSnapshot(0, 1));
    }

    [TestMethod]
    public async Task SendAsync_Cancelled_AddsNothing()
    {
        // arrange
        using HttpClient httpClient = CreateHttpClient(() => throw new OperationCanceledException());

        // act
        Func<Task> act = () => httpClient.GetAsync(new Uri("http://localhost/file"), TestContext.CancellationToken);

        // assert
        await act.Should().ThrowAsync<OperationCanceledException>();
        _connectionMonitor.GetSnapshot().Should().Be(new ConnectionSnapshot(0, 0));
    }

    private HttpClient CreateHttpClient(Func<HttpResponseMessage> getResponse) =>
        new(new ConnectionMonitorHandler(_connectionMonitor) { InnerHandler = new TestHttpMessageHandler(getResponse) });

    private sealed class TestHttpMessageHandler(Func<HttpResponseMessage> getResponse) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(getResponse());
    }
}
