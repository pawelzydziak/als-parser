using AlsParser.Models;

namespace AlsParser;

public enum ExitCode
{
    Success = 0,
    NotProperFile
}

public class Program
{
    private const string UsageString = """
                                           Provide a path to .als file or path to directory. 
                                           When directory is provided all .als files in the directory will be parsed recursively. You can provide multiple arguments.

                                           Example: ./AlsParser path/to/file.als another/path/to/file.als /path/to/dir/with/projects/
                                           """;

    
    public static async Task<int> Main(string[] args)
    {
        var alsFilesPaths = ParseArguments(args);
        if(alsFilesPaths.Count == 0)
        {
            return (int)ExitCode.NotProperFile;
        }
        
        var parser = new AbletonSetParser();

        var parseTasks = alsFilesPaths.Select(file =>
            parser.ParseSetAsync(file));

        var results = await Task.WhenAll(parseTasks);

        foreach (var result in results)
        {
            PrintResult(result);
        }
        
        return (int)ExitCode.Success;
    }

    private static List<string> ParseArguments(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine(UsageString);
            return new List<string>();
        }

        var alsFilesPaths = new List<string>();
        foreach (var arg in args)
        {
            if(File.Exists(arg) && string.Equals(Path.GetExtension(arg), ".als", StringComparison.OrdinalIgnoreCase))
            {
                alsFilesPaths.Add(arg);
            }
            else if (Directory.Exists(arg))
            {
                var files = Directory.EnumerateFiles(arg, "*.als", SearchOption.AllDirectories);
                alsFilesPaths.AddRange(files);
            }
            else
            {
                Console.Error.WriteLine($"Error: {arg} is not a valid .als file or dir");
            }
            
        }

        alsFilesPaths = [.. alsFilesPaths.Distinct()]; //alsFilesPaths.Distinct().ToList()
        
        if(alsFilesPaths.Count == 0)
        {
            Console.Error.WriteLine("Error: No valid .als files found.");
        }

        return alsFilesPaths;
    }
    
    private static void PrintResult(AbletonSetInfo setInfo)
    {
        Console.WriteLine($"File: {setInfo.FileName}");
        Console.WriteLine($"BPM: {setInfo.Bpm}");
        Console.WriteLine($"Key: {setInfo.Key ?? "unknown"}"); // pre ableton 12
        Console.WriteLine("Tracks:");

        foreach (var track in setInfo.Tracks)
        {
            Console.WriteLine($"  [{track.Type}] {track.Id} {track.Name} {track.Parent}");
        }

        Console.WriteLine();
    }
}