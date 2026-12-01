using AlsParser.Enums;

namespace AlsParser.Models;

public record AbletonTrack(int Id, string Name, AbletonTrackType Type, int? Parent); //parent for grouping