using System.IO;
using System.Reflection;

namespace AceSync.Windows;

internal static class CodexSetup
{
    internal static string Home => Environment.GetEnvironmentVariable("CODEX_HOME") ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");

    internal static string Skill => Path.Combine(Home,"skills","acesync");
    internal static string Summary()
    {
        try
        {
            string config = Path.Combine(Home,"config.toml");
            bool known = File.Exists(config) && File.ReadLines(config).Any(line => line.Trim() == "[mcp_servers.mirract]");
            return $"MCP mirract · {(known ? "registro local encontrado" : "registro local não detectado")}\n" +
                $"iphone-testing · {(File.Exists(Path.Combine(Home,"skills","iphone-testing","SKILL.md")) ? "presente" : "não detectada")}\n" +
                $"acesync · {(File.Exists(Path.Combine(Skill,"SKILL.md")) ? "presente" : "não instalada")}";
        }
        catch { return "Não foi possível verificar a configuração local do Codex."; }
    }

    internal static void Install(string target)
    {
        // Atomic, create-only installation. No edits to existing skills, MCP servers or client settings.
        var parent = Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        string stage = Path.Combine(parent.FullName,".acesync-"+Guid.NewGuid().ToString("N"));
        var files = new[] {("AceSync.Skill", "SKILL.md"),("AceSync.Metadata",Path.Combine("agents","openai.yaml"))};
        try
        {
            Directory.CreateDirectory(Path.Combine(stage,"agents"));
            foreach (var (name,file) in files)
            {
                using var input = Assembly.GetExecutingAssembly().GetManifestResourceStream(name) ?? throw new IOException();
                using var output = File.Open(Path.Combine(stage,file),FileMode.CreateNew);
                input.CopyTo(output);
            }
            Directory.Move(stage,target);
        }
        finally
        {
            if (Directory.Exists(stage))
            {
                foreach (var (_,file) in files) File.Delete(Path.Combine(stage,file));
                Directory.Delete(Path.Combine(stage,"agents"));
                Directory.Delete(stage);
            }
        }
    }
}
