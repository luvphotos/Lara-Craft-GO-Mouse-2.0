using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Mouse-move installer for Lara Croft GO (Steam).
//
//   lcgo-mouse-move install   [path to the game's Managed folder]
//   lcgo-mouse-move uninstall [path to the game's Managed folder]
//   lcgo-mouse-move locate
//
// install   backs up the game's Assembly-CSharp.dll to Assembly-CSharp.dll.original (once),
//           writes a copy that calls LaraMouse.Tick each frame, and adds LaraMouse.dll.
// uninstall puts the original file back and removes LaraMouse.dll.
// Only your own copy of the game is changed. Nothing is downloaded or sent anywhere.

const string Version = "1.0.2";
const string GameName = "Lara Croft GO";
const string GameDll = "Assembly-CSharp.dll";
const string BackupDll = "Assembly-CSharp.dll.original";
const string AddonDll = "LaraMouse.dll";

string command = args.Length > 0 ? args[0] : "";
if (command != "install" && command != "uninstall" && command != "locate")
{
    Console.WriteLine($"Mouse-move for {GameName} v{Version}");
    Console.WriteLine("Usage: lcgo-mouse-move install|uninstall|locate [path to the game's Managed folder]");
    return 2;
}

try
{
    string managed = args.Length > 1 ? args[1] : FindManaged();
    if (managed == null || !File.Exists(Path.Combine(managed, GameDll)))
    {
        Fail(args.Length > 1
            ? $"Couldn't find {GameName}'s game files in:\n  {args[1]}"
            : $"{GameName} isn't installed. It wasn't found in your Steam library.\n" +
              $"Install it from Steam, then run this again.");
        return 1;
    }
    if (command == "locate") { Console.WriteLine(managed); return 0; }

    Console.WriteLine($"Mouse-move for {GameName} v{Version}");
    Console.WriteLine($"Game found: {managed}");
    Console.WriteLine();

    if (GameIsRunning())
    {
        Fail($"{GameName} is running. Quit the game, then run this again.");
        return 1;
    }

    string game = Path.Combine(managed, GameDll);
    string backup = Path.Combine(managed, BackupDll);
    string addon = Path.Combine(managed, AddonDll);

    if (command == "uninstall")
    {
        if (!File.Exists(backup) && !File.Exists(addon))
        {
            Console.WriteLine("Mouse-move isn't installed. Nothing to remove.");
            return 0;
        }
        if (File.Exists(backup))
        {
            File.Copy(backup, game, overwrite: true);
            File.Delete(backup);
        }
        if (File.Exists(addon)) File.Delete(addon);
        Console.WriteLine("Done. Mouse-move was removed and the game's original file was restored.");
        return 0;
    }

    // ---- install ----
    if (!File.Exists(backup))
    {
        if (IsPatched(game, managed))
        {
            Fail("The game file was already changed, and the backup is missing.\n" +
                 "In Steam, right-click the game > Properties > Installed Files > Verify integrity of game files.\n" +
                 "Then run this again.");
            return 1;
        }
        File.Copy(game, backup);
        Console.WriteLine("Backed up the game's original file.");
    }

    WriteAddon(addon);

    var resolver = new DefaultAssemblyResolver();
    resolver.AddSearchDirectory(managed);
    var rp = new ReaderParameters { AssemblyResolver = resolver };
    string temp = game + ".tmp";
    using (var original = AssemblyDefinition.ReadAssembly(backup, rp))
    using (var addonAsm = AssemblyDefinition.ReadAssembly(addon, rp))
    {
        var inputManager = original.MainModule.GetType("InputManager");
        var update = inputManager?.Methods.FirstOrDefault(m => m.Name == "Update" && !m.HasParameters);
        bool hasMove = inputManager?.Methods.Any(m => m.Name == "PlayerMoveController") == true;
        if (update == null || !hasMove)
        {
            File.Delete(addon);
            Fail("This version of the game isn't supported. Nothing was changed.");
            return 1;
        }
        var tick = addonAsm.MainModule.GetType("LaraMouse").Methods.Single(m => m.Name == "Tick");
        var il = update.Body.GetILProcessor();
        var first = update.Body.Instructions[0];
        il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(first, il.Create(OpCodes.Call, original.MainModule.ImportReference(tick)));
        original.Write(temp);
    }
    File.Copy(temp, game, overwrite: true);
    File.Delete(temp);

    Console.WriteLine("Done. Mouse-move is installed.");
    Console.WriteLine();
    Console.WriteLine("In a level, move the mouse or slide on the trackpad to move Lara.");
    Console.WriteLine("Press M (or click) to get the normal pointer back. Press M to return to mouse-move.");
    return 0;
}
catch (UnauthorizedAccessException)
{
    Fail("Couldn't change the game's files (permission denied).");
    return 1;
}
catch (Exception e)
{
    Fail("Something went wrong: " + e.Message);
    return 1;
}

static void Fail(string message)
{
    Console.WriteLine();
    Console.WriteLine("Not installed: " + message.Replace("\n", "\n  "));
}

static void WriteAddon(string target)
{
    using var res = Assembly.GetExecutingAssembly().GetManifestResourceStream(AddonDll);
    if (res != null)
    {
        using var f = File.Create(target);
        res.CopyTo(f);
        return;
    }
    string beside = Path.Combine(AppContext.BaseDirectory, AddonDll);
    if (!File.Exists(beside)) throw new FileNotFoundException(AddonDll + " is missing from this download.");
    File.Copy(beside, target, overwrite: true);
}

static bool GameIsRunning()
{
    foreach (var p in Process.GetProcesses())
    {
        try { if (p.ProcessName.StartsWith(GameName, StringComparison.OrdinalIgnoreCase)) return true; }
        catch { }
    }
    return false;
}

static bool IsPatched(string path, string managed)
{
    var resolver = new DefaultAssemblyResolver();
    resolver.AddSearchDirectory(managed);
    using var asm = AssemblyDefinition.ReadAssembly(path, new ReaderParameters { AssemblyResolver = resolver });
    var update = asm.MainModule.GetType("InputManager")?.Methods.FirstOrDefault(m => m.Name == "Update" && !m.HasParameters);
    return update != null && update.Body.Instructions.Any(i => i.Operand is MethodReference mr && mr.DeclaringType.Name == "LaraMouse");
}

static string FindManaged()
{
    foreach (var library in SteamLibraries())
    {
        string gameDir = Path.Combine(library, "steamapps", "common", GameName);
        if (!Directory.Exists(gameDir)) continue;
        // macOS: Lara Croft GO.app/Contents/Resources/Data/Managed   Windows: <name>_Data/Managed
        foreach (var dll in Directory.EnumerateFiles(gameDir, GameDll, SearchOption.AllDirectories))
            if (Path.GetFileName(Path.GetDirectoryName(dll)) == "Managed")
                return Path.GetDirectoryName(dll);
    }
    return null;
}

static IEnumerable<string> SteamLibraries()
{
    string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    var roots = new List<string>();
    if (OperatingSystem.IsMacOS())
        roots.Add(Path.Combine(home, "Library", "Application Support", "Steam"));
    else if (OperatingSystem.IsWindows())
    {
        roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
        roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"));
    }
    else
    {
        roots.Add(Path.Combine(home, ".local", "share", "Steam"));
        roots.Add(Path.Combine(home, ".steam", "steam"));
    }

    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach (var root in roots)
    {
        if (!Directory.Exists(root)) continue;
        if (seen.Add(root)) yield return root;
        // Extra Steam library folders (other drives) are listed in libraryfolders.vdf.
        string vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(vdf)) continue;
        foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
        {
            string lib = m.Groups[1].Value.Replace("\\\\", "\\");
            if (Directory.Exists(lib) && seen.Add(lib)) yield return lib;
        }
    }
}
