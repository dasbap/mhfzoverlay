using System.IO.Compression;
using System.Text.Json;

namespace RainOverlay.Core;

/// <summary>Indexed offline facts. Only a few equipment families are decompressed at a time.</summary>
public sealed class FeriasReferenceCatalog
{
    public const string SourceUrl = "https://xl3lackout.github.io/MHFZ-Ferias-English-Project/";
    private readonly Func<Stream> open;
    private readonly ReferenceIndex index;
    private readonly long payload;
    private readonly Dictionary<int, Dictionary<string, ReferenceEquipment>> cache = new();
    private readonly Queue<int> order = new();
    private readonly object gate = new();
    public string SourceCommit => index.SourceCommit;
    public static Lazy<FeriasReferenceCatalog> Shared { get; } = new(() => new(() =>
        typeof(FeriasReferenceCatalog).Assembly.GetManifestResourceStream("RainOverlay.FeriasReferences.bin")
        ?? throw new InvalidDataException("Catalogue Ferias absent.")));

    internal FeriasReferenceCatalog(Func<Stream> open)
    {
        this.open = open;
        using var stream = open();
        using var reader = new BinaryReader(stream);
        if (System.Text.Encoding.ASCII.GetString(reader.ReadBytes(8)) != "RFRC0001") throw new InvalidDataException("Format Ferias inconnu.");
        int length = reader.ReadInt32();
        if (length is <= 0 or > 4_000_000 || length > stream.Length - stream.Position) throw new InvalidDataException("Index Ferias invalide.");
        var bytes = reader.ReadBytes(length);
        index = Inflate<ReferenceIndex>(bytes) ?? throw new InvalidDataException("Index Ferias absent.");
        payload = stream.Position;
        if (index.Items.Count > 150_000 || index.Blocks.Length > 150_000) throw new InvalidDataException("Catalogue Ferias trop grand.");
        foreach (var block in index.Blocks)
            if (block.Offset < 0 || block.Length is <= 0 or > 8_000_000 || block.Offset > stream.Length - payload - block.Length)
                throw new InvalidDataException("Bloc Ferias invalide.");
        if (index.Items.Values.Any(i => i < 0 || i >= index.Blocks.Length)) throw new InvalidDataException("Référence Ferias invalide.");
    }

    public ReferenceEquipment? Find(string key)
    {
        lock (gate)
        {
            if (!index.Items.TryGetValue(key, out int group)) return null;
            if (!cache.TryGetValue(group, out var items))
            {
                using var stream = open();
                var block = index.Blocks[group]; stream.Position = payload + block.Offset;
                var bytes = new byte[block.Length]; stream.ReadExactly(bytes);
                var entries = Inflate<ReferenceEquipment[]>(bytes) ?? throw new InvalidDataException("Famille Ferias absente.");
                items = entries.ToDictionary(e => e.Key, StringComparer.Ordinal);
                cache[group] = items; order.Enqueue(group);
                while (order.Count > 8) cache.Remove(order.Dequeue());
            }
            return items.GetValueOrDefault(key);
        }
    }

    public ReferenceEquipment[] Family(string key)
    {
        var found = new Dictionary<string, ReferenceEquipment>();
        var queue = new Queue<string>(); queue.Enqueue(key);
        while (queue.TryDequeue(out var next))
        {
            if (found.ContainsKey(next)) continue;
            if (found.Count >= 4096) throw new InvalidDataException("Famille Ferias trop grande.");
            var item = Find(next); if (item == null) continue;
            found.Add(next, item);
            foreach (var parent in item.Parents) queue.Enqueue(parent.Key);
            foreach (var child in item.NextKeys) queue.Enqueue(child);
        }
        return found.Values.ToArray();
    }

    public ReferenceEquipment? Match(EquipmentPiece piece, int? type)
    {
        string? prefix = piece.Slot switch
        {
            "Tête" => "h", "Torse" => "b", "Bras" => "a", "Taille" => "w", "Jambes" => "l",
            "Arme" when type is >= 0 and <= 13 => type.Value.ToString("X"), _ => null
        };
        if (prefix == null) return null;
        var item = Find(prefix + piece.Id.ToString("X4"));
        // IDs alone cannot prove identity between different data sets. No fuzzy name matching.
        return item != null && Normalize(item.Name) == Normalize(piece.Name) ? item : null;
    }
    private static string Normalize(string name) => new(name.Replace("Anol Lance", "Anoru Lance", StringComparison.OrdinalIgnoreCase)
        .Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    private static T? Inflate<T>(byte[] bytes)
    {
        using var input = new MemoryStream(bytes); using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        var buffer = new byte[8192]; int count;
        while ((count = gzip.Read(buffer)) > 0)
        {
            if (output.Length + count > 32_000_000) throw new InvalidDataException("Données Ferias trop grandes.");
            output.Write(buffer, 0, count);
        }
        return JsonSerializer.Deserialize<T>(output.ToArray());
    }
}
