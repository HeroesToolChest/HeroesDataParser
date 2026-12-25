namespace HeroesDataParser.Infrastructure;

// the counts of a ConnectionMonitor at some point
public readonly record struct ConnectionSnapshot(int Responses, int FailedRequests);
