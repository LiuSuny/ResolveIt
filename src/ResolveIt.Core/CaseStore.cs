using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ResolveIt.Core;

/// <summary>Everything stays in one folder on the device: data.json plus evidence files.</summary>
public sealed class CaseStore
{
    public const long MaxFileBytes = 15 * 1024 * 1024;

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    readonly SemaphoreSlim _gate = new(1, 1);
    readonly string _root;
    string DataPath => Path.Combine(_root, "data.json");
    string EvidenceRoot => Path.Combine(_root, "evidence");

    public AppData Data { get; private set; } = new();
    public bool RecoveredFromDamage { get; private set; }

    public CaseStore(string root)
    {
        _root = root;
        Directory.CreateDirectory(EvidenceRoot);
        Load();
    }

    void Load()
    {
        if (!File.Exists(DataPath)) return;
        try
        {
            Data = JsonSerializer.Deserialize<AppData>(File.ReadAllText(DataPath), Json) ?? new();
        }
        catch (JsonException)
        {
            // Never overwrite an unreadable file: keep it aside.
            File.Move(DataPath, Path.Combine(_root, $"data.damaged.{DateTime.UtcNow:yyyyMMddHHmmss}.json"), true);
            RecoveredFromDamage = true;
        }
    }

    public async Task SaveAsync()
    {
        await _gate.WaitAsync();
        try
        {
            var temp = DataPath + ".tmp";
            await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(Data, Json));
            File.Move(temp, DataPath, true);
        }
        finally { _gate.Release(); }
    }

    public Case? Find(Guid id) => Data.Cases.FirstOrDefault(c => c.Id == id);

    public string PathOf(Case c, Evidence e) => Path.Combine(EvidenceRoot, c.Id.ToString("N"), e.StoredName);

    public async Task<Evidence> AddEvidenceAsync(Case c, string fileName, Stream content, DateOnly today)
    {
        var name = Path.GetFileName(fileName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(name)) name = "file";
        var e = new Evidence { FileName = name, Added = today };
        var extension = Path.GetExtension(name);
        e.StoredName = e.Id.ToString("N") + (extension.Length <= 8 ? extension.ToLowerInvariant() : "");
        var path = PathOf(c, e);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var target = File.Create(path))
            {
                var buffer = new byte[81920];
                int read;
                while ((read = await content.ReadAsync(buffer)) > 0)
                {
                    e.Size += read;
                    if (e.Size > MaxFileBytes) throw new InvalidDataException("File is larger than 15 MB.");
                    hash.AppendData(buffer, 0, read);
                    await target.WriteAsync(buffer.AsMemory(0, read));
                }
            }
            e.Sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
        }
        catch
        {
            File.Delete(path);
            throw;
        }
        c.Files.Add(e);
        await SaveAsync();
        return e;
    }

    public async Task RemoveEvidenceAsync(Case c, Evidence e)
    {
        File.Delete(PathOf(c, e));
        c.Files.Remove(e);
        await SaveAsync();
    }

    public async Task DeleteCaseAsync(Case c)
    {
        var folder = Path.Combine(EvidenceRoot, c.Id.ToString("N"));
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Data.Cases.Remove(c);
        await SaveAsync();
    }

    public async Task DeleteEverythingAsync()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
        Directory.CreateDirectory(EvidenceRoot);
        Data = new AppData { Profile = new Profile { French = Data.Profile.French } };
        await SaveAsync();
    }

    /// <summary>Zip of one case (letters, timeline, evidence) to send to a mediator or adviser.</summary>
    public string ExportCase(Case c, string folder, DateOnly today)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"ResolveIt-case-{c.Id.ToString("N")[..8]}.zip");
        File.Delete(path);
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        void Text(string name, string body)
        {
            using var w = new StreamWriter(zip.CreateEntry(name).Open());
            w.Write(body);
        }
        Text("summary.txt", Letters.Build(c, Data.Profile, LetterKind.Escalation, today));
        Text("timeline.txt", string.Join(Environment.NewLine,
            c.Events.OrderBy(e => e.Date).Select(e => $"{e.Date:yyyy-MM-dd}  {e.Kind}  {e.Note}")));
        var n = 0;
        foreach (var e in c.Files)
            if (File.Exists(PathOf(c, e)))
                zip.CreateEntryFromFile(PathOf(c, e), $"evidence/{++n:00}-{e.FileName}");
        return path;
    }
}
