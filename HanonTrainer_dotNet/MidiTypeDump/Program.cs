using System.Reflection;

static IEnumerable<string> DumpCandidates(Assembly asm)
{
    foreach (var t in asm.GetExportedTypes())
    {
        var full = t.FullName ?? t.Name;
        if (full.Contains("Input", StringComparison.OrdinalIgnoreCase)
            || full.Contains("Note", StringComparison.OrdinalIgnoreCase)
            || full.Contains("Device", StringComparison.OrdinalIgnoreCase))
            yield return full;
    }
}

var dllPath = @"C:\Users\LCXY\.nuget\packages\midi-dot-net2\2.0.1\lib\netstandard2.0\Midi.dll";
var asm = Assembly.LoadFrom(dllPath);

var exported = asm.GetExportedTypes();
Console.WriteLine($"Loaded: {dllPath}");
Console.WriteLine($"Using assembly: {asm.GetName().Name}, exported types: {exported.Length}");

var candidates = DumpCandidates(asm).Distinct().OrderBy(s => s).ToList();
Console.WriteLine($"Candidates (Input/Note/Device): {candidates.Count}");
foreach (var c in candidates.Take(200))
    Console.WriteLine(c);

var inputDeviceType = asm.GetExportedTypes().FirstOrDefault(t => t.FullName == "Midi.Devices.InputDevice");
if (inputDeviceType is null)
{
    Console.WriteLine("Cannot find Midi.Devices.InputDevice");
    return;
}

Console.WriteLine($"--- Public members of {inputDeviceType.FullName} ---");
foreach (var p in inputDeviceType.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
    Console.WriteLine($"StaticProperty: {p.PropertyType.Name} {p.Name}");
foreach (var m in inputDeviceType.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
    Console.WriteLine($"StaticMethod: {m.ReturnType.Name} {m.Name}()");

foreach (var p in inputDeviceType.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
    if (p.CanRead)
        Console.WriteLine($"InstanceProperty: {p.PropertyType.Name} {p.Name}");

var deviceManagerType = asm.GetExportedTypes().FirstOrDefault(t => t.FullName == "Midi.Devices.DeviceManager");
if (deviceManagerType is null)
{
    Console.WriteLine("Cannot find Midi.Devices.DeviceManager");
    return;
}

Console.WriteLine($"--- Public members of {deviceManagerType.FullName} ---");
foreach (var p in deviceManagerType.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
{
    var genArgs = p.PropertyType.IsGenericType ? p.PropertyType.GetGenericArguments() : Array.Empty<Type>();
    var elem = genArgs.Length == 1 ? genArgs[0].FullName : "(no-generic)";
    Console.WriteLine($"StaticProperty: {p.PropertyType.Name} {p.Name} -> {elem}");
}
foreach (var m in deviceManagerType.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
    Console.WriteLine($"StaticMethod: {m.ReturnType.Name} {m.Name}({string.Join(",", m.GetParameters().Select(x => x.ParameterType.Name))})");

foreach (var p in deviceManagerType.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
    if (p.CanRead)
        Console.WriteLine($"InstanceProperty: {p.PropertyType.Name} {p.Name}");
