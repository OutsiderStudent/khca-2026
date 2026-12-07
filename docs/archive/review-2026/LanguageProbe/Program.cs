using System.Diagnostics;
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var cases = new List<(double Volume, double? Speed)>();
foreach (var line in File.ReadLines(args[0]).Skip(1))
{
    var fields = line.Split(',');
    if (fields[1] != "1") continue;
    var volume = (double.Parse(fields[11]) + double.Parse(fields[12])) / double.Parse(fields[13]);
    double? speed = double.TryParse(fields[14], out var measured) ? measured : null;
    var (density, grade) = Evaluate(volume, speed);
    if (Math.Abs(density.GetValueOrDefault() - double.Parse(fields[15])) >= 1e-8 || 'A' + grade != fields[16][0])
        throw new InvalidOperationException(fields[0]);
    cases.Add((volume, speed));
}
if (cases.Count != 33 || Evaluate(660d / .22, 40).Grade != 4)
    throw new InvalidOperationException("Fixture or converted threshold");
var samples = cases.ToArray();
for (var run = 0; run < 7; run++)
{
    var start = Stopwatch.GetTimestamp();
    long checksum = 0;
    for (var repetition = 0; repetition < 300_000; repetition++)
    foreach (var (volume, speed) in samples)
        checksum += Evaluate(volume, speed).Grade;
    Console.WriteLine($"{Stopwatch.GetElapsedTime(start).TotalMilliseconds:F3} ms  checksum={checksum}");
}

static (double? Density, byte Grade) Evaluate(double volume, double? speed)
{
    const double tolerance = 1e-9;
    if (volume > 3000 + tolerance) return (null, 5);
    double? density = speed is { } measured ? volume / (2 * measured) : null;
    ReadOnlySpan<double> limits = density.HasValue
        ? [7.5, 12.5, 17.5, 25, 37.5]
        : [1000, 1500, 2000, 2500, 3000];
    var measure = density ?? volume;
    for (byte grade = 0; grade < limits.Length; grade++)
        if (measure <= limits[grade] + tolerance) return (density, grade);
    return (density, 5);
}
