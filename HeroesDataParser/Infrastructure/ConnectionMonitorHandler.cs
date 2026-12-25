using Polly.Timeout;

namespace HeroesDataParser.Infrastructure;

// reports the outcome of each request to the ConnectionMonitor. It has to be outside of the retries, so a request is only reported after its last try
public class ConnectionMonitorHandler : DelegatingHandler
{
    private readonly ConnectionMonitor _connectionMonitor;

    public ConnectionMonitorHandler(ConnectionMonitor connectionMonitor)
    {
        _connectionMonitor = connectionMonitor;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;

        try
        {
            response = await base.SendAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TimeoutRejectedException)
        {
            _connectionMonitor.AddFailedRequest();
            throw;
        }

        _connectionMonitor.AddResponse();

        return response;
    }
}
