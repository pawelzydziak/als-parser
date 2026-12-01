using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using AlsParser.Enums;
using AlsParser.Models;

namespace AlsParser;

public class AbletonSetParser
{
    public async Task<AbletonSetInfo> ParseSetAsync(string fileName, CancellationToken cancellationToken = default)
    {
        await using var file = new FileStream(
            fileName, FileMode.Open, FileAccess.Read, FileShare.Read);

        return await ParseSetAsync(file, Path.GetFileName(fileName), cancellationToken);
    }
    
    // ableton set is just zipped xml file
    public async Task<AbletonSetInfo> ParseSetAsync(Stream alsStream, string fileName, CancellationToken ct = default)
    {
        await using var unzipped = new GZipStream(alsStream, CompressionMode.Decompress);
        var doc = await XDocument.LoadAsync(unzipped, LoadOptions.None, ct);

        var liveSet = doc.Root?.Element("LiveSet")
                      ?? throw new InvalidDataException($"{fileName}: no <LiveSet> element");

        var bpm = ParseBpm(liveSet);
        var key = ParseKey(liveSet);
        var tracks = ParseTracks(liveSet);

        return new AbletonSetInfo(fileName, bpm, key, tracks);
    }

    private double ParseBpm(XElement liveSet) //  LiveSet/MainTrack/devicechain/mixer/tempo
    {
        var raw = ValueOf(liveSet, "MainTrack", "DeviceChain", "Mixer", "Tempo", "Manual");
        return double.Parse(raw ?? throw new InvalidDataException("no tempo found"), CultureInfo.InvariantCulture);
    }

    private string? ParseKey(XElement liveSet)
    {
        if (ValueOf(liveSet, "InKey") != "true")
            return null;

        var rawKey = ValueOf(liveSet, "ScaleInformation", "Root");
        var rawScale = ValueOf(liveSet, "ScaleInformation", "Name");

        return (AbletonMusicalKey)int.Parse(rawKey ?? "") + " " + (AbletonMusicalScale)int.Parse(rawScale ?? "");
    }

    private IReadOnlyList<AbletonTrack> ParseTracks(XElement liveSet)
    {
        var tracksElement = liveSet.Element("Tracks");
        if (tracksElement is null)
            return [];

        var result = new List<AbletonTrack>();
        foreach (var trackElement in tracksElement.Elements())
        {
            AbletonTrackType? type = trackElement.Name.LocalName switch
            {
                "AudioTrack" => AbletonTrackType.Audio,
                "MidiTrack" => AbletonTrackType.Midi,
                "ReturnTrack" => AbletonTrackType.Return,
                "GroupTrack" => AbletonTrackType.Group,
                _ => null
            };
            
            if (type is null)
                continue; // if unknown just skip

            if (!int.TryParse((string?)trackElement.Attribute("Id"), out var id)) // in id attr
                continue;

            var name = ValueOf(trackElement, "Name", "EffectiveName") ?? "NONAME";

            int? parentGroupId = int.TryParse(ValueOf(trackElement, "TrackGroupId"), out var groupId) && groupId >= 0
                ? groupId
                : null;

            result.Add(new AbletonTrack(id, name, type.Value, parentGroupId));
        }

        return result;
    }

    private static string? ValueOf(XElement? element, params string[] path) // most of time its just 'value' attribute (always for our fields of interest)
    {
        foreach (var name in path)
        {
            element = element?.Element(name);
        }

        return element?.Attribute("Value")?.Value;
    }
}