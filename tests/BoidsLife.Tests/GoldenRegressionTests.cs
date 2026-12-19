using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BoidsLife.Core.Config;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.Tests;

[TestFixture]
public sealed class GoldenRegressionTests
{
    [Test]
    public void Preset02_Seed42_MatchesGoldenSnapshots()
    {
        string goldenPath = FindFile(Path.Combine("tests", "BoidsLife.Tests", "Golden", "preset02_seed42.txt"));
        Dictionary<int, GoldenSnapshot> expected = ReadGoldenFile(goldenPath);
        Scenario scenario = ConfigLoader.LoadScenario(FindFile(Path.Combine("presets", "02_typical.json")));
        var engine = new SimulationEngine(WorldFactory.Build(scenario));

        foreach ((int tick, GoldenSnapshot snapshot) in expected.OrderBy(pair => pair.Key))
        {
            while (engine.World.Tick < tick)
            {
                engine.StepTick();
            }

            GoldenSnapshot actual = new(
                engine.World.Tick,
                engine.World.Count(AgentKind.Prey),
                engine.World.Count(AgentKind.Predator),
                PositionChecksum(engine.World));
            Assert.That(actual, Is.EqualTo(snapshot),
                "Golden changed. If the model intentionally changes, regenerate tests/BoidsLife.Tests/Golden/preset02_seed42.txt with the documented 20-tick checkpoints.");
        }
    }

    private static Dictionary<int, GoldenSnapshot> ReadGoldenFile(string path)
    {
        var snapshots = new Dictionary<int, GoldenSnapshot>();
        foreach (string line in File.ReadLines(path, Encoding.UTF8))
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#') || line.StartsWith("preset=") || line.StartsWith("seed=") || line.StartsWith("rounding=") || line.StartsWith("tick,"))
            {
                continue;
            }

            string[] columns = line.Split(',');
            if (columns.Length != 4)
            {
                throw new InvalidDataException($"Invalid golden snapshot line: {line}");
            }

            var snapshot = new GoldenSnapshot(
                int.Parse(columns[0], CultureInfo.InvariantCulture),
                int.Parse(columns[1], CultureInfo.InvariantCulture),
                int.Parse(columns[2], CultureInfo.InvariantCulture),
                columns[3]);
            snapshots.Add(snapshot.Tick, snapshot);
        }

        return snapshots;
    }

    private static string PositionChecksum(World world)
    {
        var builder = new StringBuilder();
        foreach (AutonomousAgent agent in world.Agents.OrderBy(agent => agent.Id))
        {
            builder.Append(agent.Id.ToString(CultureInfo.InvariantCulture)).Append('|')
                .Append(Math.Round(agent.Position.X, 6).ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                .Append(Math.Round(agent.Position.Y, 6).ToString("F6", CultureInfo.InvariantCulture)).Append(';');
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()))).ToLowerInvariant();
    }

    private static string FindFile(string relativePath)
    {
        DirectoryInfo? directory = new(TestContext.CurrentContext.TestDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find '{relativePath}' from the test directory.");
    }

    private sealed record GoldenSnapshot(int Tick, int Prey, int Predators, string Checksum);
}
