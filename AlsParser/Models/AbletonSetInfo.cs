namespace AlsParser.Models;

public sealed record AbletonSetInfo(string FileName, double Bpm, string? Key, IReadOnlyList<AbletonTrack> Tracks);