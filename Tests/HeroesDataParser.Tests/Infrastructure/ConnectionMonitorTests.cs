namespace HeroesDataParser.Infrastructure.Tests;

[TestClass]
public class ConnectionMonitorTests
{
    [TestMethod]
    [DataRow(0, 0, false)] // nothing was requested
    [DataRow(1, 0, false)]
    [DataRow(0, 1, true)]
    [DataRow(0, 5, true)]
    [DataRow(1, 5, false)] // e.g. only one of the servers is down
    public void IsLostSince_RequestsAfterSnapshot_IsLostOnlyWithFailuresAndNoResponse(int responses, int failedRequests, bool expected)
    {
        // arrange
        ConnectionMonitor connectionMonitor = new();

        // from before the snapshot, so they don't count
        connectionMonitor.AddResponse();
        connectionMonitor.AddFailedRequest();

        ConnectionSnapshot snapshot = connectionMonitor.GetSnapshot();

        for (int i = 0; i < responses; i++)
            connectionMonitor.AddResponse();

        for (int i = 0; i < failedRequests; i++)
            connectionMonitor.AddFailedRequest();

        // act
        bool result = connectionMonitor.IsLostSince(snapshot);

        // assert
        result.Should().Be(expected);
    }
}
