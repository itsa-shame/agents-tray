using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsTray.Domain.Launch;
using AgentsTray.Linux.Codegen;
using AgentsTray.Protocol.Json;
using AgentsTray.Protocol.Models;

// codegen <models.py> <api.py> <fixtures.json>: the Linux client's protocol models, its methods and the JSON of the
// protocol's samples (each with the codec its value is read with), all from the C# types.
if (args.Length != 3)
{
    Console.Error.WriteLine("usage: codegen <models.py> <api.py> <fixtures.json>");
    return 2;
}

var catalog = new WireCatalog();
var areas = ApiCatalog.Areas(catalog);
// What is not a method's parameter or result: the hello, the welcome and the notifications.
foreach (var root in new[] { typeof(BackendHello), typeof(BackendWelcome), typeof(PublishedState), typeof(ScriptFailure) })
    catalog.Of(root, null);

var fixtures = Fixtures(catalog);
var utf8 = new UTF8Encoding(false);
File.WriteAllText(args[0], PythonEmitter.Models(catalog), utf8);
File.WriteAllText(args[1], PythonEmitter.Api(areas, catalog), utf8);
File.WriteAllText(args[2], fixtures.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n", utf8);
Console.WriteLine($"{catalog.Enums.Count} enums, {catalog.Objects.Count} objects, {catalog.Unions.Count} hierarchies, " +
                  $"{areas.Sum(area => area.Methods.Count)} methods, {fixtures.Count} fixtures");
return 0;

// Every sample of AgentsTray.Protocol.Tests' Samples: {"name": {"codec": "<expression>", "value": <JSON>}}.
static JsonObject Fixtures(WireCatalog catalog)
{
    var samples = typeof(AgentsTray.Protocol.Tests.Json.ProtocolJsonTests).Assembly
                      .GetType("AgentsTray.Protocol.Tests.Json.Samples")
                  ?? throw new InvalidOperationException("Samples not found");
    var nullability = new NullabilityInfoContext();
    var fixtures = new JsonObject();
    foreach (var property in samples.GetProperties(BindingFlags.Public | BindingFlags.Static))
    {
        var wire = catalog.Of(property.PropertyType, nullability.Create(property));
        var value = JsonSerializer.SerializeToNode(property.GetValue(null), property.PropertyType, ProtocolJson.Options);
        fixtures[Naming.Snake(property.Name)] = new JsonObject { ["codec"] = wire.Codec, ["value"] = value };
    }

    return fixtures;
}
