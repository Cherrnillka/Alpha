namespace AlphaBot.Configuration;

public sealed record LegacySourceEntry(
    string Group,
    string Key,
    string FilePath,
    int LineNumber,
    int MatchIndex,
    string Fingerprint);
