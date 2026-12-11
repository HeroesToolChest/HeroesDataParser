namespace HeroesDataParser.Infrastructure.XmlDataParsers;

/// <summary>
/// Parses the ability links, the <c>id</c> of each ability link by the index the game gives it while it loads the game data
/// (e.g. the <c>m_abilLink</c> of a replay's game events).
/// </summary>
public class AbilLinkParser : IAbilLinkParser
{
    private readonly ILogger<AbilLinkParser> _logger;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;

    public AbilLinkParser(ILogger<AbilLinkParser> logger, IHeroesStormLoaderService heroesStormLoaderService)
    {
        _logger = logger;
        _heroesStormLoaderService = heroesStormLoaderService;
    }

    public string DataObjectType => "AbilLink";

    /// <summary>
    /// Gets the <c>id</c>s of the ability links by their index, from the <c>id</c>s in index order.
    /// </summary>
    /// <param name="ids">The <c>id</c>s in index order, where an index with no <c>id</c> is an empty string.</param>
    /// <returns>The <c>id</c>s by their index, without the indexes that have no <c>id</c>.</returns>
    public static SortedDictionary<int, string> GetIdsByAbilLink(IReadOnlyList<string> ids)
    {
        SortedDictionary<int, string> idsByAbilLink = [];

        for (int i = 0; i < ids.Count; i++)
        {
            // an index with no id is the default element of an ability class, which no ability is
            if (string.IsNullOrEmpty(ids[i]))
                continue;

            idsByAbilLink.Add(i, ids[i]);
        }

        return idsByAbilLink;
    }

    public SortedDictionary<int, string> Parse()
    {
        // the custom stormmods (HDP's own) are left out, they have abilities that the game does not
        IReadOnlyList<string> ids = _heroesStormLoaderService.HeroesLoader.StormCatalog.GetAbilLinkIds(includeCustom: false);

        SortedDictionary<int, string> idsByAbilLink = GetIdsByAbilLink(ids);

        _logger.LogDebug("Found {Count} ability links with an id of {Total} indexes", idsByAbilLink.Count, ids.Count);

        return idsByAbilLink;
    }
}
