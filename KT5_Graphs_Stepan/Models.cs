using System.Globalization;
using System.Text.Json;

namespace KT5_Graphs_Stepan;

public class VertexInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Delay { get; set; }
}

public class EdgeInfo
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public int Weight { get; set; }
}

public class MapData
{
    public List<VertexInfo> Vertices { get; set; } = new();
    public List<EdgeInfo> Edges { get; set; } = new();
}

public static class MapFiles
{
    public static string Normalize(string text)
    {
        return text.ToLowerInvariant().Replace("_", "").Replace(" ", "").Replace("-", "");
    }

    public static MapData Load(string fileName)
    {
        MapData map = new();
        string path = Find(fileName);
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

        JsonElement root = document.RootElement;

        foreach (JsonElement item in Elements(root, "vertices", "вершины", "nodes", "узлы"))
        {
            VertexInfo vertex = new();
            vertex.Id = Text(item, "id", "vertex", "code", "код");
            vertex.Name = Text(item, "name", "title", "название");
            vertex.Delay = (int)Number(item, "delay", "wait", "penalty", "задержка");

            if (vertex.Id != "")
                map.Vertices.Add(vertex);
        }

        foreach (JsonElement item in Elements(root, "edges", "ребра", "links", "connections", "связи"))
        {
            EdgeInfo edge = new();
            edge.From = Text(item, "from", "source", "start", "из", "откуда");
            edge.To = Text(item, "to", "target", "end", "в", "куда");
            edge.Weight = (int)Number(item, "weight", "minutes", "time", "cost", "вес");

            if (edge.From != "" && edge.To != "")
                map.Edges.Add(edge);
        }

        return map;
    }

    public static bool Exists(string fileName) => File.Exists(Find(fileName));

    private static IEnumerable<JsonElement> Elements(JsonElement root, params string[] names)
    {
        if (root.ValueKind != JsonValueKind.Object)
            return Array.Empty<JsonElement>();

        foreach (JsonProperty property in root.EnumerateObject())
        {
            string key = Normalize(property.Name);

            foreach (string name in names)
            {
                if (key == name && property.Value.ValueKind == JsonValueKind.Array)
                    return property.Value.EnumerateArray().ToList();
            }
        }

        return Array.Empty<JsonElement>();
    }

    private static bool TryFind(JsonElement item, string[] names, out JsonElement value)
    {
        value = default;

        if (item.ValueKind != JsonValueKind.Object)
            return false;

        foreach (JsonProperty property in item.EnumerateObject())
        {
            string key = Normalize(property.Name);

            foreach (string name in names)
            {
                if (key == name)
                {
                    value = property.Value;
                    return true;
                }
            }
        }

        return false;
    }

    private static string Text(JsonElement item, params string[] names)
    {
        if (!TryFind(item, names, out JsonElement value))
            return "";

        if (value.ValueKind == JsonValueKind.String)
            return value.GetString() ?? "";

        return value.ToString();
    }

    private static double Number(JsonElement item, params string[] names)
    {
        if (!TryFind(item, names, out JsonElement value))
            return 0;

        if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double number))
            return number;

        if (value.ValueKind == JsonValueKind.String)
        {
            string? text = value.GetString()?.Replace(',', '.');

            if (double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out double parsed))
                return parsed;
        }

        return 0;
    }

    private static string Find(string fileName)
    {
        if (File.Exists(fileName))
            return fileName;

        return Path.Combine(AppContext.BaseDirectory, fileName);
    }
}
