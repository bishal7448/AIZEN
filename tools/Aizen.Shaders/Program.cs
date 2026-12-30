using Aizen.Spatial;
using Vortice.D3DCompiler;

// Keep the same entry points, profiles and optimization level as the Direct3D renderer.
var source = File.ReadAllText(args[0]);
using var buffer = new MemoryStream();
using var writer = new BinaryWriter(buffer);
void Compile(string entry, string profile)
{
    ReadOnlyMemory<byte> code = Compiler.Compile(source, entry, "Fx.hlsl", profile, ShaderFlags.OptimizationLevel3);
    writer.Write(entry);
    writer.Write(code.Length);
    writer.Write(code.Span);
}

Compile("vs", "vs_5_0");
Compile("vs_full", "vs_5_0");
foreach (var name in Enum.GetNames<Fx>()) Compile("ps_" + name.ToLowerInvariant(), "ps_5_0");
foreach (var pass in new[] { "ps_bright", "ps_down", "ps_up", "ps_final" }) Compile(pass, "ps_5_0");
File.WriteAllBytes(args[1], buffer.ToArray());
