namespace KT5_Graphs_Stepan;

internal class Program
{
    private const string MapFile = "map.json";
    private const string Start = "H";
    private const string Goal = "E1";

    [STAThread]
    private static void Main()
    {
        WeightedGraph graph;

        try
        {
            MapData map = MapFiles.Load(MapFile);
            graph = new WeightedGraph(map);

            if (graph.Vertices.Count == 0)
            {
                Console.WriteLine("В файле " + MapFile + " не найдено вершин и рёбер.");
                Console.ReadLine();
                return;
            }

            Console.WriteLine("Граф загружен: " + MapFile + " (" + graph.Vertices.Count + " вершин)");
        }
        catch (Exception error)
        {
            Console.WriteLine("Не удалось прочитать " + MapFile + ": " + error.Message);
            Console.ReadLine();
            return;
        }

        bool work = true;

        while (work)
        {
            PrintMenu();
            string choice = Console.ReadLine() ?? "";

            switch (choice)
            {
                case "1":
                    GraphDrawer.Show(graph, "Схема маршрута до колледжа");
                    break;
                case "2":
                    CaseShortestPath(graph);
                    break;
                case "3":
                    CaseClosedRoad(graph);
                    break;
                case "4":
                    CaseOwnRoute(graph);
                    break;
                case "5":
                    ShowDistances(graph);
                    break;
                case "6":
                    ShowEdges(graph);
                    break;
                case "0":
                    work = false;
                    break;
                default:
                    Console.WriteLine("Нет такого пункта.");
                    break;
            }
        }
    }

    private static void PrintMenu()
    {
        Console.WriteLine();
        Console.WriteLine("=== ДОРОГА ДО КОЛЛЕДЖА: АЛГОРИТМ ДЕЙКСТРЫ ===");
        Console.WriteLine("1 - схема графа");
        Console.WriteLine("2 - кратчайший путь H -> E1");
        Console.WriteLine("3 - что если: закрыть дорогу H -> BS");
        Console.WriteLine("4 - свой маршрут (старт и финиш)");
        Console.WriteLine("5 - время от H до всех вершин");
        Console.WriteLine("6 - список рёбер с весами");
        Console.WriteLine("0 - выход");
        Console.Write("Выбор: ");
    }

    private static void CaseShortestPath(WeightedGraph graph)
    {
        Console.WriteLine("Из " + Start + " (" + graph.Name(Start) + ") в " + Goal + " (" + graph.Name(Goal) + ")");
        Console.WriteLine();

        PathResult result = graph.FindPath(Start, Goal);
        PrintResult(graph, result);

        if (result.Path.Count > 0)
            GraphDrawer.Show(graph, "Кратчайший путь " + Start + " -> " + Goal, result.Path);
    }

    private static void CaseClosedRoad(WeightedGraph graph)
    {
        PathResult before = graph.FindPath(Start, Goal);

        Console.WriteLine("До ремонта:");
        PrintResult(graph, before);

        WeightedGraph broken = graph.Clone();
        broken.RemoveEdge("H", "BS");

        PathResult after = broken.FindPath(Start, Goal);

        Console.WriteLine();
        Console.WriteLine("После закрытия дороги H -> BS:");
        PrintResult(broken, after);

        if (before.Path.Count > 0 && after.Path.Count > 0)
        {
            int difference = after.Total - before.Total;

            Console.WriteLine();
            Console.WriteLine("Было: " + before.Total + " мин, стало: " + after.Total + " мин, разница: "
                + (difference >= 0 ? "+" : "") + difference + " мин");

            bool changed = string.Join(" ", before.Path) != string.Join(" ", after.Path);
            Console.WriteLine("Маршрут изменился: " + (changed ? "да" : "нет"));
        }

        GraphDrawer.Show(broken, "Дорога H -> BS закрыта на ремонт", after.Path, "H", "BS");
    }

    private static void CaseOwnRoute(WeightedGraph graph)
    {
        Console.Write("Откуда: ");
        string from = (Console.ReadLine() ?? "").Trim();
        Console.Write("Куда: ");
        string to = (Console.ReadLine() ?? "").Trim();

        if (!graph.Vertices.Contains(from) || !graph.Vertices.Contains(to))
        {
            Console.WriteLine("Такой вершины нет. Доступны: " + string.Join(", ", graph.Vertices));
            return;
        }

        PathResult result = graph.FindPath(from, to);
        PrintResult(graph, result);

        if (result.Path.Count > 0)
            GraphDrawer.Show(graph, "Кратчайший путь " + from + " -> " + to, result.Path);
    }

    private static void ShowDistances(WeightedGraph graph)
    {
        PathResult result = graph.FindPath(Start, Start);

        Console.WriteLine("Время в пути от " + Start + " с учётом задержек в вершинах:");
        Console.WriteLine();

        foreach (string vertex in graph.Vertices)
        {
            if (!result.Distances.TryGetValue(vertex, out int distance))
            {
                Console.WriteLine("  " + vertex + " — недостижима");
                continue;
            }

            Console.WriteLine("  " + vertex.PadRight(6) + distance + " мин   (" + graph.Name(vertex) + ")");
        }
    }

    private static void ShowEdges(WeightedGraph graph)
    {
        Console.WriteLine("Рёбра и веса:");

        foreach (string from in graph.Vertices)
        {
            foreach (var edge in graph.Neighbours(from))
                Console.WriteLine("  " + from.PadRight(6) + "->  " + edge.Key.PadRight(6) + edge.Value + " мин");
        }

        Console.WriteLine();
        Console.WriteLine("Задержки в вершинах:");

        foreach (string vertex in graph.Vertices)
        {
            int delay = graph.Delay(vertex);

            if (delay > 0)
                Console.WriteLine("  " + vertex.PadRight(6) + "+" + delay + " мин   (" + graph.Name(vertex) + ")");
        }
    }

    private static void PrintResult(WeightedGraph graph, PathResult result)
    {
        if (result.Path.Count == 0)
        {
            Console.WriteLine("Маршрута нет: цель недостижима.");
            return;
        }

        Console.WriteLine("Маршрут: " + string.Join(" -> ", result.Path));
        Console.WriteLine();

        int total = 0;
        int delays = 0;

        for (int i = 0; i < result.Path.Count; i++)
        {
            string vertex = result.Path[i];

            if (i == 0)
            {
                Console.WriteLine("  " + vertex + " — старт (" + graph.Name(vertex) + ")");
                continue;
            }

            string previous = result.Path[i - 1];
            int weight = graph.Weight(previous, vertex);
            int delay = graph.Delay(vertex);

            total += weight + delay;
            delays += delay;

            string delayText = delay > 0 ? "  + задержка " + delay + " мин" : "";
            Console.WriteLine("  " + previous.PadRight(6) + "->  " + vertex.PadRight(6) + weight + " мин" + delayText);
        }

        Console.WriteLine();
        Console.WriteLine("Итого: " + total + " мин");

        if (delays > 0)
            Console.WriteLine("Из них задержки в вершинах: " + delays + " мин");
    }
}
