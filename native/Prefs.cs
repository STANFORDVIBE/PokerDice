// Настройки и место кубика: %APPDATA%\DesktopDice\prefs.json
using System.Text.Json;

namespace DesktopDice;

sealed class Prefs
{
    public double Scale { get; set; } = 1;
    public string Style { get; set; } = "classic";
    public string Die { get; set; } = DieKind.Default.Id;
    public int Hotkey { get; set; }
    public static readonly string[] Hotkeys = ["PgUp", "Ctrl+Shift+D", "F8", "Выкл."];
    public bool OnTop { get; set; }
    public int? Cx { get; set; }              // центр кубика на экране
    public int? Cy { get; set; }

    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopDice");
    static string File => Path.Combine(Dir, "prefs.json");

    public static Prefs Load()
    {
        if (ReadOnly) return new();
        Prefs p;
        try
        {
            var path = System.IO.File.Exists(File) ? File
                : Path.Combine(Path.GetDirectoryName(Dir)!, "PokerDice", "prefs.json");
            p = JsonSerializer.Deserialize<Prefs>(System.IO.File.ReadAllText(path)) ?? new();
        }
        catch (IOException e) when (e is FileNotFoundException or DirectoryNotFoundException) { p = new(); }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось прочитать настройки. До перезапуска изменения не сохранятся. " + ex.Message,
                "DesktopDice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            p = new() { skipSave = true };
        }
        if (p.Cx == null) try
        {
            // место из старой версии на Electron
            var old = Path.Combine(Path.GetDirectoryName(Dir)!, "poker-dice", "position.json");
            using var doc = JsonDocument.Parse(System.IO.File.ReadAllText(old));
            p.Cx = (int)doc.RootElement.GetProperty("cx").GetDouble();
            p.Cy = (int)doc.RootElement.GetProperty("cy").GetDouble();
        }
        catch { }
        p.Scale = Math.Round(Math.Clamp(p.Scale, 0.5, 2.5), 1);
        if (DieRenderer.Styles.All(s => s.Id != p.Style)) p.Style = "classic";
        if (DieKind.All.All(k => k.Id != p.Die)) p.Die = DieKind.Default.Id;
        if ((uint)p.Hotkey >= Hotkeys.Length) p.Hotkey = 0;
        return p;
    }

    public static bool ReadOnly;              // режим проверки (--shot) не трогает настоящие настройки

    bool warned, skipSave;

    internal void WriteTo(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        System.IO.File.WriteAllText(tmp, JsonSerializer.Serialize(this));
        System.IO.File.Move(tmp, path, true);
    }

    public void Save()
    {
        if (ReadOnly || skipSave) return;
        try { WriteTo(File); warned = false; }
        catch (Exception ex)
        {
            if (warned) return;
            warned = true;
            MessageBox.Show("Не удалось сохранить настройки. " + ex.Message,
                "DesktopDice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
