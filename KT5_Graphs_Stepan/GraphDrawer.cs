using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KT5_Graphs_Stepan;

public static class GraphDrawer
{
    private const int CanvasWidth = 1500;
    private const int CanvasHeight = 820;
    private const float Radius = 30f;

    private static readonly Color NodeColor = Color.FromArgb(41, 98, 170);
    private static readonly Color PathColor = Color.FromArgb(39, 174, 96);
    private static readonly Color EdgeColor = Color.FromArgb(165, 165, 165);
    private static readonly Color ClosedColor = Color.FromArgb(200, 60, 60);

    public static void Show(WeightedGraph graph, string title, List<string>? path = null,
        string? closedFrom = null, string? closedTo = null)
    {
        Bitmap bitmap = new Bitmap(CanvasWidth, CanvasHeight);
        Draw(bitmap, graph, title, path, closedFrom, closedTo);

        Form form = new Form
        {
            Text = title,
            ClientSize = new Size(CanvasWidth, CanvasHeight),
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = Color.White
        };

        PictureBox picture = new PictureBox
        {
            Dock = DockStyle.Fill,
            Image = bitmap
        };

        form.Controls.Add(picture);
        form.ShowDialog();

        form.Dispose();
        bitmap.Dispose();
    }

    private static void Draw(Bitmap bitmap, WeightedGraph graph, string title, List<string>? path,
        string? closedFrom, string? closedTo)
    {
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.White);

        Font titleFont = new Font("Segoe UI", 14, FontStyle.Bold);
        Font nodeFont = new Font("Segoe UI", 11, FontStyle.Bold);
        Font smallFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);

        graphics.DrawString(title, titleFont, Brushes.Black, 20, 15);

        Dictionary<string, PointF> positions = MakePositions(graph, closedFrom, closedTo);
        HashSet<string> pathNodes = path == null ? new HashSet<string>() : new HashSet<string>(path);
        HashSet<string> pathEdges = new();

        if (path != null)
        {
            for (int i = 0; i < path.Count - 1; i++)
                pathEdges.Add(path[i] + "|" + path[i + 1]);
        }

        using Pen edgePen = new Pen(EdgeColor, 1.8f);
        using Pen pathPen = new Pen(PathColor, 4.5f);
        using Pen closedPen = new Pen(ClosedColor, 2f);
        closedPen.DashStyle = DashStyle.Dash;

        List<(string Text, PointF Point, Color Color)> labels = new();

        foreach (string from in graph.Vertices)
        {
            foreach (var edge in graph.Neighbours(from))
            {
                if (!positions.ContainsKey(from) || !positions.ContainsKey(edge.Key))
                    continue;

                bool onPath = pathEdges.Contains(from + "|" + edge.Key);

                DrawArrow(graphics, positions[from], positions[edge.Key], onPath ? pathPen : edgePen, onPath);

                labels.Add((edge.Value.ToString(), LabelPoint(positions[from], positions[edge.Key]),
                    onPath ? PathColor : Color.FromArgb(55, 55, 55)));
            }
        }

        if (closedFrom != null && closedTo != null
            && positions.ContainsKey(closedFrom) && positions.ContainsKey(closedTo))
        {
            DrawArrow(graphics, positions[closedFrom], positions[closedTo], closedPen, false);
            labels.Add(("закрыто", LabelPoint(positions[closedFrom], positions[closedTo]), ClosedColor));
        }

        foreach (string id in graph.Vertices)
        {
            PointF point = positions[id];
            bool onPath = pathNodes.Contains(id);

            using SolidBrush brush = new SolidBrush(onPath ? PathColor : NodeColor);
            RectangleF circle = new RectangleF(point.X - Radius, point.Y - Radius, Radius * 2, Radius * 2);
            graphics.FillEllipse(brush, circle);
            graphics.DrawEllipse(Pens.White, circle);

            SizeF text = graphics.MeasureString(id, nodeFont);
            graphics.DrawString(id, nodeFont, Brushes.White, point.X - text.Width / 2, point.Y - text.Height / 2);

            int delay = graph.Delay(id);

            if (delay > 0)
            {
                string delayText = "+" + delay + " мин";
                SizeF size = graphics.MeasureString(delayText, smallFont);
                DrawLabel(graphics, smallFont, delayText, new PointF(point.X, point.Y + Radius + 8), ClosedColor);
            }
        }

        DrawLegend(graphics, smallFont);

        foreach (var label in labels)
            DrawLabel(graphics, smallFont, label.Text, label.Point, label.Color);

        titleFont.Dispose();
        nodeFont.Dispose();
        smallFont.Dispose();
    }

    private static Dictionary<string, PointF> MakePositions(WeightedGraph graph, string? closedFrom, string? closedTo)
    {
        Dictionary<string, int> levels = MakeLevels(graph, closedFrom, closedTo);
        Dictionary<string, PointF> positions = new();
        int maxLevel = 0;

        foreach (int level in levels.Values)
            maxLevel = Math.Max(maxLevel, level);

        float left = 130f;
        float right = CanvasWidth - 130f;
        float stepX = maxLevel == 0 ? 0 : (right - left) / maxLevel;

        for (int level = 0; level <= maxLevel; level++)
        {
            List<string> layer = graph.Vertices.Where(id => levels[id] == level).ToList();
            float stepY = 150f;
            float startY = CanvasHeight / 2f + 40f - (layer.Count - 1) * stepY / 2f;

            for (int i = 0; i < layer.Count; i++)
                positions[layer[i]] = new PointF(left + level * stepX, startY + i * stepY);
        }

        return positions;
    }

    private static Dictionary<string, int> MakeLevels(WeightedGraph graph, string? closedFrom, string? closedTo)
    {
        Dictionary<string, int> levels = new();

        foreach (string id in graph.Vertices)
            Level(id, graph, levels, new HashSet<string>(), closedFrom, closedTo);

        return levels;
    }

    private static int Level(string id, WeightedGraph graph, Dictionary<string, int> levels, HashSet<string> visiting,
        string? closedFrom, string? closedTo)
    {
        if (levels.TryGetValue(id, out int known))
            return known;

        if (!visiting.Add(id))
            return 0;

        int level = 0;

        foreach (string from in graph.Vertices)
        {
            if (from == id)
                continue;

            bool connected = graph.HasEdge(from, id) || (from == closedFrom && id == closedTo);

            if (!connected)
                continue;

            level = Math.Max(level, Level(from, graph, levels, visiting, closedFrom, closedTo) + 1);
        }

        levels[id] = level;
        return level;
    }

    private static void DrawArrow(Graphics graphics, PointF from, PointF to, Pen pen, bool thick)
    {
        float dx = to.X - from.X;
        float dy = to.Y - from.Y;
        float length = (float)Math.Sqrt(dx * dx + dy * dy);

        if (length < 1f)
            return;

        float ux = dx / length;
        float uy = dy / length;

        PointF start = new PointF(from.X + ux * (Radius + 2), from.Y + uy * (Radius + 2));
        PointF end = new PointF(to.X - ux * (Radius + 8), to.Y - uy * (Radius + 8));

        graphics.DrawLine(pen, start, end);

        float head = thick ? 15f : 12f;
        float half = thick ? 7f : 5.5f;

        PointF basePoint = new PointF(end.X - ux * head, end.Y - uy * head);
        PointF left = new PointF(basePoint.X - uy * half, basePoint.Y + ux * half);
        PointF right = new PointF(basePoint.X + uy * half, basePoint.Y - ux * half);

        using SolidBrush brush = new SolidBrush(pen.Color);
        graphics.FillPolygon(brush, new[] { end, left, right });
    }

    private static PointF LabelPoint(PointF from, PointF to)
    {
        float along = 0.38f;
        float pointX = from.X + (to.X - from.X) * along;
        float pointY = from.Y + (to.Y - from.Y) * along;
        float dx = to.X - from.X;
        float dy = to.Y - from.Y;
        float length = (float)Math.Sqrt(dx * dx + dy * dy);

        if (length < 1f)
            return new PointF(pointX, pointY);

        float ux = dx / length;
        float uy = dy / length;

        return new PointF(pointX - uy * 18f, pointY + ux * 18f);
    }

    private static void DrawLabel(Graphics graphics, Font font, string text, PointF point, Color color)
    {
        SizeF size = graphics.MeasureString(text, font);
        RectangleF box = new RectangleF(point.X - size.Width / 2 - 3, point.Y - size.Height / 2 - 1,
            size.Width + 6, size.Height + 2);

        using SolidBrush background = new SolidBrush(Color.White);
        graphics.FillRectangle(background, box);

        using SolidBrush brush = new SolidBrush(color);
        graphics.DrawString(text, font, brush, box.X + 3, box.Y + 1);
    }

    private static void DrawLegend(Graphics graphics, Font font)
    {
        float x = CanvasWidth - 330f;
        float y = 26f;

        using Pen pathPen = new Pen(PathColor, 4f);
        graphics.DrawLine(pathPen, x, y + 7, x + 26, y + 7);
        graphics.DrawString("маршрут", font, Brushes.Black, x + 32, y);

        using Pen closedPen = new Pen(ClosedColor, 2f);
        closedPen.DashStyle = DashStyle.Dash;
        graphics.DrawLine(closedPen, x + 110, y + 7, x + 136, y + 7);
        graphics.DrawString("закрыто", font, Brushes.Black, x + 142, y);
    }
}
