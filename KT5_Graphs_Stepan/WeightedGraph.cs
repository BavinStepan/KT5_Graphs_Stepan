namespace KT5_Graphs_Stepan;

public class PathResult
{
    public List<string> Path { get; set; } = new();
    public int Total { get; set; }
    public Dictionary<string, int> Distances { get; set; } = new();
}

public class WeightedGraph
{
    private readonly List<string> vertices = new();
    private readonly Dictionary<string, string> names = new();
    private readonly Dictionary<string, int> delays = new();
    private readonly Dictionary<string, Dictionary<string, int>> edges = new();

    public WeightedGraph(MapData map)
    {
        foreach (VertexInfo vertex in map.Vertices)
        {
            if (vertex.Id != "")
                AddVertex(vertex.Id, vertex.Name, vertex.Delay);
        }

        foreach (EdgeInfo edge in map.Edges)
        {
            AddVertex(edge.From, edge.From, 0);
            AddVertex(edge.To, edge.To, 0);
            AddEdge(edge.From, edge.To, edge.Weight);
        }
    }

    public IReadOnlyList<string> Vertices => vertices;

    public void AddVertex(string id, string name, int delay)
    {
        if (vertices.Contains(id))
            return;

        vertices.Add(id);
        names[id] = name == "" ? id : name;
        delays[id] = delay;
        edges[id] = new Dictionary<string, int>();
    }

    public void AddEdge(string from, string to, int weight)
    {
        if (!edges.ContainsKey(from) || !edges.ContainsKey(to))
            return;

        edges[from][to] = weight;
    }

    public void RemoveEdge(string from, string to)
    {
        if (edges.ContainsKey(from))
            edges[from].Remove(to);
    }

    public string Name(string id) => names.TryGetValue(id, out string? name) ? name : id;

    public int Delay(string id) => delays.TryGetValue(id, out int delay) ? delay : 0;

    public Dictionary<string, int> Neighbours(string id)
    {
        if (edges.TryGetValue(id, out Dictionary<string, int>? list))
            return list;

        return new Dictionary<string, int>();
    }

    public int Weight(string from, string to)
    {
        if (edges.TryGetValue(from, out Dictionary<string, int>? list) && list.TryGetValue(to, out int weight))
            return weight;

        return 0;
    }

    public bool HasEdge(string from, string to)
    {
        return edges.TryGetValue(from, out Dictionary<string, int>? list) && list.ContainsKey(to);
    }

    public WeightedGraph Clone()
    {
        WeightedGraph copy = new WeightedGraph(new MapData());

        foreach (string id in vertices)
            copy.AddVertex(id, Name(id), Delay(id));

        foreach (var pair in edges)
        {
            foreach (var inner in pair.Value)
                copy.AddEdge(pair.Key, inner.Key, inner.Value);
        }

        return copy;
    }

    public PathResult FindPath(string start, string target)
    {
        PathResult result = new();

        if (!vertices.Contains(start) || !vertices.Contains(target))
            return result;

        Dictionary<string, int> distance = new();
        Dictionary<string, string?> previous = new();
        HashSet<string> visited = new();

        foreach (string vertex in vertices)
        {
            distance[vertex] = int.MaxValue;
            previous[vertex] = null;
        }

        distance[start] = 0;

        while (true)
        {
            string? current = null;
            int best = int.MaxValue;

            foreach (string vertex in vertices)
            {
                if (visited.Contains(vertex))
                    continue;

                if (distance[vertex] < best)
                {
                    best = distance[vertex];
                    current = vertex;
                }
            }

            if (current == null)
                break;

            visited.Add(current);

            foreach (var edge in Neighbours(current))
            {
                if (visited.Contains(edge.Key))
                    continue;

                int candidate = distance[current] + edge.Value + Delay(edge.Key);

                if (candidate < distance[edge.Key])
                {
                    distance[edge.Key] = candidate;
                    previous[edge.Key] = current;
                }
            }
        }

        foreach (var pair in distance)
        {
            if (pair.Value < int.MaxValue)
                result.Distances[pair.Key] = pair.Value;
        }

        if (!result.Distances.ContainsKey(target))
            return result;

        List<string> path = new();
        string? step = target;

        while (step != null)
        {
            path.Add(step);
            step = previous[step];
        }

        path.Reverse();

        result.Path = path;
        result.Total = distance[target];

        return result;
    }
}
