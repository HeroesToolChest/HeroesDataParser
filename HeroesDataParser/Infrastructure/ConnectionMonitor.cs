namespace HeroesDataParser.Infrastructure;

// counts the answered and failed requests to Blizzard's servers, to tell a lost connection from a file or a server with a problem.
// TACTLib only reports that a file could not be downloaded, not why
public class ConnectionMonitor
{
    private int _responses;
    private int _failedRequests;

    // any response is a connection, whatever its status code
    public void AddResponse() => Interlocked.Increment(ref _responses);

    // a request that got no response, after all of its tries
    public void AddFailedRequest() => Interlocked.Increment(ref _failedRequests);

    public ConnectionSnapshot GetSnapshot() => new(Volatile.Read(ref _responses), Volatile.Read(ref _failedRequests));

    // whether requests failed since the snapshot was taken, without a single response to any other request
    public bool IsLostSince(ConnectionSnapshot snapshot)
    {
        ConnectionSnapshot current = GetSnapshot();

        return current.FailedRequests != snapshot.FailedRequests && current.Responses == snapshot.Responses;
    }
}
