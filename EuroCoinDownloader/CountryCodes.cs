namespace EuroCoinDownloader;

/// <summary>
/// Provides a mapping between country names listed on the European Commission euro coins portal
/// and their corresponding lowercase ISO 3166-1 alpha-3 codes.
/// </summary>
public static class CountryCodes
{
    /// <summary>
    /// Gets a case-insensitive dictionary mapping country names to lowercase ISO 3166-1 alpha-3 codes.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Iso3Map { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["austria"] = "aut",
        ["belgium"] = "bel",
        ["bulgaria"] = "bgr",
        ["croatia"] = "hrv",
        ["cyprus"] = "cyp",
        ["estonia"] = "est",
        ["finland"] = "fin",
        ["france"] = "fra",
        ["germany"] = "deu",
        ["greece"] = "grc",
        ["ireland"] = "irl",
        ["italy"] = "ita",
        ["latvia"] = "lva",
        ["lithuania"] = "ltu",
        ["luxembourg"] = "lux",
        ["malta"] = "mlt",
        ["netherlands"] = "nld",
        ["portugal"] = "prt",
        ["slovakia"] = "svk",
        ["slovenia"] = "svn",
        ["spain"] = "esp",
        ["andorra"] = "and",
        ["monaco"] = "mco",
        ["san marino"] = "smr",
        ["vatican city"] = "vat"
    };
}
