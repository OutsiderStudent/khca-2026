#!/usr/bin/env python3
"""Exercise built-in project files written by the original beta engines."""

import argparse
import io
from pathlib import Path
import subprocess
import tarfile
import tempfile
from xml.sax.saxutils import escape


ROOT = Path(__file__).resolve().parents[1]
ENGINE = Path("dotnet/Edition2026")
TOOLS = {
    "Signal": "SignalExamples.ManualIntersection()",
    "Unsignalized": "UnsignalizedExamples.Load(2)",
    "Roundabout": "RoundaboutExamples.Load(1)",
    "Highway": "HighwayExamples.Load(2)",
    "Connector": "ConnectorExamples.Load(5)",
    "Weaving": "WeavingExamples.Load(2)",
    "Corridor": "CorridorExamples.Load(1)",
    "Multilane": "MultilaneExamples.Load(1)",
    "TwoLane": "TwoLaneExamples.Load(2)",
    "Arterial": "ArterialExamples.Load(1)",
    "Diamond": "DiamondExamples.Load(1)",
    "Transit": "TransitExamples.Load()",
    "Pedestrian": "PedestrianExamples.Load(1)",
    "Bicycle": "BicycleExamples.Load(1)",
}
HARNESS = """using Khcm.Edition2026;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var (mode, root, tag) = (args[0], args[1], args[2]);
var extension = args[3] != "auto" ? args[3]
    : HighwayFiles.IsProjectPath("합성.khca26") ? ".khca26" : ".khcm26";
var settings = new JsonSerializerOptions { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };
var failed = false;

/* tools */
return failed ? 1 : 0;

void Check<TInput, TResult>(string tool, Func<TInput> sample, Action<string, TInput> write,
    Func<string, TInput> read, Func<TInput, TResult> calculate)
{
    var oldProject = Path.Combine(root, tool + " 합성 ~ 예제.khcm26");
    var newProject = Path.Combine(root, tool + " 합성 ~ 재저장" + extension);
    var inputSnapshot = Path.Combine(root, tool + "-input.json");
    var resultSnapshot = Path.Combine(root, tool + "-result.json");
    try
    {
        if (mode == "write")
        {
            write(oldProject, sample());
            var oldInput = read(oldProject);
            File.WriteAllText(inputSnapshot, JsonSerializer.Serialize(oldInput, settings));
            File.WriteAllText(resultSnapshot, JsonSerializer.Serialize(calculate(oldInput), settings));
            return;
        }
        var input = read(oldProject);
        var result = calculate(input);
        write(newProject, input);
        var reopened = read(newProject);
        var inputJson = JsonSerializer.Serialize(input, settings);
        var resultJson = JsonSerializer.Serialize(result, settings);
        var oldInputMatches = Same(File.ReadAllText(inputSnapshot), inputJson);
        var oldResult = JsonNode.Parse(File.ReadAllText(resultSnapshot));
        var newResult = JsonNode.Parse(resultJson);
        var oldResultMatches = PreservesFields(oldResult, newResult);
        var fullResultMatches = JsonNode.DeepEquals(oldResult, newResult);
        var newInputMatches = Same(inputJson, JsonSerializer.Serialize(reopened, settings));
        var newResultMatches = Same(resultJson, JsonSerializer.Serialize(calculate(reopened), settings));
        if (!oldInputMatches) File.WriteAllText(Path.Combine(root, tool + "-candidate-input.json"), inputJson);
        if (!fullResultMatches) File.WriteAllText(Path.Combine(root, tool + "-candidate-result.json"), resultJson);
        failed |= !oldInputMatches || !oldResultMatches || !newInputMatches || !newResultMatches;
        Console.WriteLine($"{tag}\t{tool}\t{extension}\t{oldInputMatches}\t{oldResultMatches}\t{fullResultMatches}\t{newInputMatches}\t{newResultMatches}");
    }
    catch (Exception ex)
    {
        failed = true;
        Console.Error.WriteLine($"{tag} {tool}: {ex.GetType().Name} {ex.Message}");
    }
}

static bool Same(string expected, string actual) =>
    JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual));

// A newer engine can expose additional report values without changing old results.
static bool PreservesFields(JsonNode? expected, JsonNode? actual) => (expected, actual) switch
{
    (JsonObject oldObject, JsonObject newObject) =>
        oldObject.All(field => newObject.TryGetPropertyValue(field.Key, out var value) && PreservesFields(field.Value, value)),
    (JsonArray oldArray, JsonArray newArray) => oldArray.Count == newArray.Count &&
        oldArray.Zip(newArray).All(pair => PreservesFields(pair.First, pair.Second)),
    _ => JsonNode.DeepEquals(expected, actual),
};
"""


def build(dotnet, engine_dir, build_dir):
    build_dir.mkdir()
    calls = "\n".join(
        f'Check("{tool}", () => {sample}, {tool}Files.Write, {tool}Files.Read, {tool}Analysis.Calculate);'
        for tool, sample in TOOLS.items()
    )
    (build_dir / "Program.cs").write_text(HARNESS.replace("/* tools */", calls), encoding="utf-8")
    project = build_dir / "LegacyProjectCheck.csproj"
    engine = escape(str(engine_dir / "Edition2026.csproj"))
    project.write_text(
        '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework>'
        '<OutputType>Exe</OutputType><ImplicitUsings>enable</ImplicitUsings></PropertyGroup>'
        f'<ItemGroup><ProjectReference Include="{engine}"/></ItemGroup></Project>\n',
        encoding="utf-8",
    )
    command = [dotnet, "build", str(project), "-c", "Release", "--nologo", "--verbosity", "quiet"]
    result = subprocess.run(command, check=False, capture_output=True, text=True)
    if result.returncode:
        raise RuntimeError(result.stdout + result.stderr)
    return build_dir / "bin/Release/net8.0/LegacyProjectCheck.dll"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dotnet", default="dotnet", help="Path to the .NET 8 CLI.")
    parser.add_argument("--candidate", default=ROOT, type=Path, help="Checkout used to open and resave projects.")
    parser.add_argument("--new-extension", default="auto", choices=("auto", ".khca26", ".khcm26"))
    parser.add_argument("tags", nargs="*", default=[f"v0.1.0-beta.{version}" for version in range(56, 60)])
    args = parser.parse_args()
    scratch = Path(tempfile.mkdtemp(prefix="khca-legacy-projects-"))
    print(f"Local test files: {scratch}", flush=True)
    candidate = build(args.dotnet, args.candidate.resolve() / ENGINE, scratch / "candidate")
    print("tag\ttool\tsaved extension\tlegacy input\tlegacy result fields\tfull result match\tsaved input\tsaved result", flush=True)
    failed = False
    for index, tag in enumerate(args.tags):
        test = scratch / str(index)
        test.mkdir()
        sources = subprocess.check_output(["git", "archive", tag, str(ENGINE)], cwd=ROOT)
        with tarfile.open(fileobj=io.BytesIO(sources)) as archive:
            archive.extractall(test, filter="data")
        original = build(args.dotnet, test / ENGINE, test / "writer")
        written = subprocess.run([args.dotnet, original, "write", test, tag, args.new_extension], check=False)
        if written.returncode:
            failed = True
            continue
        checked = subprocess.run([args.dotnet, candidate, "check", test, tag, args.new_extension], check=False)
        failed |= checked.returncode != 0
    return int(failed)


if __name__ == "__main__":
    raise SystemExit(main())
