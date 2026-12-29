using System.Globalization;
using System.Numerics;
using System.Xml.Serialization;
using Raylib_cs;

namespace MyFarm.App.Core;

// Note: This is all AI-generated code and may not be fully functional or optimized. It is intended to provide a starting point for implementing a world system in a game using Raylib and Tiled maps.

public sealed class World : IDisposable
{
    private readonly List<TileSet> _tileSets = [];
    private readonly List<TileLayer> _layers = [];
    private readonly List<Rectangle> _collisionAreas = [];
    private readonly HashSet<uint> _collidableTileGids = [];
    private bool _disposed;

    public string Name { get; }
    public string MapPath { get; }
    public int Width { get; }
    public int Height { get; }
    public int TileWidth { get; }
    public int TileHeight { get; }

    public World(string name, string mapPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(mapPath);

        Name = name;
        MapPath = Path.GetFullPath(mapPath);

        var map = DeserializeXml<TiledMapData>(MapPath);
        if (map.Orientation != "orthogonal" || map.Infinite == "1")
        {
            throw new NotSupportedException("Only finite orthogonal Tiled maps are supported.");
        }

        Width = ReadPositiveInt(map.Width, "width");
        Height = ReadPositiveInt(map.Height, "height");
        TileWidth = ReadPositiveInt(map.TileWidth, "tilewidth");
        TileHeight = ReadPositiveInt(map.TileHeight, "tileheight");

        try
        {
            LoadTileSets(map);
            LoadLayers(map);
            LoadCollisionAreas(map);
        }
        catch
        {
            UnloadTileSets();
            throw;
        }
    }

    public void Draw()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        foreach (var layer in _layers)
        {
            if (!layer.Visible)
                continue;

            for (var y = 0; y < layer.Height; y++)
            {
                for (var x = 0; x < layer.Width; x++)
                {
                    var gid = layer.Gids[y * layer.Width + x];
                    if (gid == 0)
                        continue;

                    var tileSet = FindTileSet(gid);
                    var localId = gid - tileSet.FirstGid;
                    var source = tileSet.GetSourceRectangle(localId);
                    var destination = new Rectangle(
                        (layer.X + x) * TileWidth + layer.OffsetX,
                        (layer.Y + y) * TileHeight + layer.OffsetY,
                        TileWidth,
                        TileHeight);

                    Raylib.DrawTexturePro(
                        tileSet.Texture,
                        source,
                        destination,
                        Vector2.Zero,
                        0,
                        Color.White);
                }
            }
        }
    }

    public bool CanOccupy(Rectangle bounds)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!float.IsFinite(bounds.X) || !float.IsFinite(bounds.Y) ||
            !float.IsFinite(bounds.Width) || !float.IsFinite(bounds.Height) ||
            bounds.Width <= 0 || bounds.Height <= 0 ||
            bounds.X < 0 || bounds.Y < 0 ||
            bounds.X + bounds.Width > Width * TileWidth ||
            bounds.Y + bounds.Height > Height * TileHeight)
        {
            return false;
        }

        foreach (var area in _collisionAreas)
        {
            if (Raylib.CheckCollisionRecs(bounds, area))
                return false;
        }

        for (var layerIndex = 0; layerIndex < _layers.Count; layerIndex++)
        {
            var layer = _layers[layerIndex];
            var minX = Math.Max(0, (int)Math.Floor((bounds.X - layer.OffsetX) / TileWidth) - layer.X);
            var minY = Math.Max(0, (int)Math.Floor((bounds.Y - layer.OffsetY) / TileHeight) - layer.Y);
            var maxX = Math.Min(layer.Width - 1,
                (int)Math.Ceiling((bounds.X + bounds.Width - layer.OffsetX) / TileWidth) - 1 - layer.X);
            var maxY = Math.Min(layer.Height - 1,
                (int)Math.Ceiling((bounds.Y + bounds.Height - layer.OffsetY) / TileHeight) - 1 - layer.Y);

            for (var y = minY; y <= maxY; y++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var gid = layer.Gids[y * layer.Width + x];
                    if (gid == 0)
                        continue;
                    if (_collidableTileGids.Contains(gid))
                        return false;
                    if (layer.Collidable && !HasTileAbove(layerIndex, x, y))
                        return false;
                }
            }
        }

        return true;
    }

    public IReadOnlyList<Vector2>? FindPath(
        Vector2 startPosition,
        Vector2 destination,
        Vector2 collisionSize,
        Vector2 collisionOffset = default) =>
        FindPath(startPosition, destination, collisionSize, collisionOffset, null);

    internal IReadOnlyList<Vector2>? FindPath(
        Vector2 startPosition,
        Vector2 destination,
        Vector2 collisionSize,
        Vector2 collisionOffset,
        Func<Rectangle, bool>? canOccupyAdditional)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!IsFinite(startPosition) || !IsFinite(destination))
            throw new ArgumentOutOfRangeException(nameof(startPosition), "Path positions must be finite.");
        if (!IsFinite(collisionSize) || collisionSize.X <= 0 || collisionSize.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(collisionSize), "Collision size must be finite and positive.");
        if (!IsFinite(collisionOffset))
            throw new ArgumentOutOfRangeException(nameof(collisionOffset));

        var start = ToGridPoint(startPosition, collisionSize, collisionOffset);
        var goal = ToGridPoint(destination, collisionSize, collisionOffset);
        if (!IsInBounds(start) || !IsInBounds(goal))
            return null;

        var walkability = new Dictionary<GridPoint, bool>();
        bool IsWalkable(GridPoint point)
        {
            if (walkability.TryGetValue(point, out var cached))
                return cached;

            var position = ToWorldPosition(point, collisionSize, collisionOffset);
            var bounds = new Rectangle(
                position.X + collisionOffset.X,
                position.Y + collisionOffset.Y,
                collisionSize.X,
                collisionSize.Y);
            var canOccupy = CanOccupy(bounds) &&
                (canOccupyAdditional is null || canOccupyAdditional(bounds));
            walkability.Add(point, canOccupy);
            return canOccupy;
        }

        if (!IsWalkable(start) || !IsWalkable(goal))
            return null;
        if (start == goal)
            return Array.Empty<Vector2>();

        var openSet = new PriorityQueue<GridPoint, (float Score, int Y, int X)>();
        var cameFrom = new Dictionary<GridPoint, GridPoint>();
        var costs = new Dictionary<GridPoint, float> { [start] = 0 };
        var closedSet = new HashSet<GridPoint>();
        openSet.Enqueue(start, (Heuristic(start, goal), start.Y, start.X));

        while (openSet.TryDequeue(out var current, out _))
        {
            if (!closedSet.Add(current))
                continue;
            if (current == goal)
                return ReconstructPath(cameFrom, start, goal, collisionSize, collisionOffset);

            for (var yOffset = -1; yOffset <= 1; yOffset++)
            {
                for (var xOffset = -1; xOffset <= 1; xOffset++)
                {
                    if (xOffset == 0 && yOffset == 0)
                        continue;

                    var neighbor = new GridPoint(current.X + xOffset, current.Y + yOffset);
                    if (!IsInBounds(neighbor) || closedSet.Contains(neighbor) || !IsWalkable(neighbor))
                        continue;

                    var isDiagonal = xOffset != 0 && yOffset != 0;
                    if (isDiagonal &&
                        (!IsWalkable(new GridPoint(current.X + xOffset, current.Y)) ||
                         !IsWalkable(new GridPoint(current.X, current.Y + yOffset))))
                    {
                        continue;
                    }

                    var stepCost = isDiagonal
                        ? MathF.Sqrt(TileWidth * TileWidth + TileHeight * TileHeight)
                        : xOffset != 0 ? TileWidth : TileHeight;
                    var newCost = costs[current] + stepCost;
                    if (costs.TryGetValue(neighbor, out var previousCost) && newCost >= previousCost)
                        continue;

                    cameFrom[neighbor] = current;
                    costs[neighbor] = newCost;
                    openSet.Enqueue(
                        neighbor,
                        (newCost + Heuristic(neighbor, goal), neighbor.Y, neighbor.X));
                }
            }
        }

        return null;
    }

    private List<Vector2> ReconstructPath(
        Dictionary<GridPoint, GridPoint> cameFrom,
        GridPoint start,
        GridPoint goal,
        Vector2 collisionSize,
        Vector2 collisionOffset)
    {
        var points = new List<GridPoint> { goal };
        while (points[^1] != start)
        {
            if (!cameFrom.TryGetValue(points[^1], out var previous))
                throw new InvalidOperationException("The path search produced an incomplete route.");
            points.Add(previous);
        }

        points.Reverse();
        var path = new List<Vector2>(points.Count - 1);
        for (var i = 1; i < points.Count; i++)
            path.Add(ToWorldPosition(points[i], collisionSize, collisionOffset));

        return path;
    }

    private GridPoint ToGridPoint(Vector2 position, Vector2 collisionSize, Vector2 collisionOffset)
    {
        var centerX = position.X + collisionOffset.X + collisionSize.X / 2;
        var centerY = position.Y + collisionOffset.Y + collisionSize.Y / 2;
        return new GridPoint((int)MathF.Floor(centerX / TileWidth), (int)MathF.Floor(centerY / TileHeight));
    }

    private Vector2 ToWorldPosition(GridPoint point, Vector2 collisionSize, Vector2 collisionOffset) => new(
        point.X * TileWidth + TileWidth / 2f - collisionOffset.X - collisionSize.X / 2,
        point.Y * TileHeight + TileHeight / 2f - collisionOffset.Y - collisionSize.Y / 2);

    private bool IsInBounds(GridPoint point) =>
        point.X >= 0 && point.X < Width && point.Y >= 0 && point.Y < Height;

    private float Heuristic(GridPoint from, GridPoint to)
    {
        var deltaX = Math.Abs(from.X - to.X);
        var deltaY = Math.Abs(from.Y - to.Y);
        var diagonalSteps = Math.Min(deltaX, deltaY);
        return diagonalSteps * MathF.Sqrt(TileWidth * TileWidth + TileHeight * TileHeight) +
            (deltaX - diagonalSteps) * TileWidth +
            (deltaY - diagonalSteps) * TileHeight;
    }

    private static bool IsFinite(Vector2 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y);

    private bool HasTileAbove(int layerIndex, int tileX, int tileY)
    {
        var layer = _layers[layerIndex];
        var worldX = (layer.X + tileX) * TileWidth + layer.OffsetX + TileWidth / 2f;
        var worldY = (layer.Y + tileY) * TileHeight + layer.OffsetY + TileHeight / 2f;

        for (var aboveIndex = layerIndex + 1; aboveIndex < _layers.Count; aboveIndex++)
        {
            var above = _layers[aboveIndex];
            var x = (int)Math.Floor((worldX - above.OffsetX) / TileWidth) - above.X;
            var y = (int)Math.Floor((worldY - above.OffsetY) / TileHeight) - above.Y;
            if (x >= 0 && x < above.Width && y >= 0 && y < above.Height &&
                above.Gids[y * above.Width + x] != 0)
            {
                return true;
            }
        }

        return false;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        UnloadTileSets();
        _disposed = true;
    }

    private void LoadTileSets(TiledMapData map)
    {
        foreach (var element in map.TileSets)
        {
            var firstGid = ReadPositiveUInt(element.FirstGid, "firstgid");
            var tilesetPath = element.Source;
            var tilesetDocument = tilesetPath is null
                ? element
                : DeserializeXml<TiledTilesetData>(Path.GetFullPath(Path.Combine(
                    Path.GetDirectoryName(MapPath)!,
                    tilesetPath)));
            var basePath = tilesetPath is null
                ? Path.GetDirectoryName(MapPath)!
                : Path.GetDirectoryName(Path.GetFullPath(Path.Combine(
                    Path.GetDirectoryName(MapPath)!,
                    tilesetPath)))!;

            var imageSource = tilesetDocument.Image?.Source
                ?? throw new NotSupportedException("Tilesets must use a single atlas image.");
            var imagePath = Path.GetFullPath(Path.Combine(basePath, imageSource));
            var tileWidth = ReadPositiveInt(tilesetDocument.TileWidth, "tilewidth");
            var tileHeight = ReadPositiveInt(tilesetDocument.TileHeight, "tileheight");
            var columns = ReadNonNegativeInt(tilesetDocument.Columns, "columns");
            var margin = ReadNonNegativeInt(tilesetDocument.Margin, "margin");
            var spacing = ReadNonNegativeInt(tilesetDocument.Spacing, "spacing");
            var texture = Raylib.LoadTexture(imagePath);
            if (texture.Width <= 0 || texture.Height <= 0)
                throw new IOException($"Failed to load tileset image '{imagePath}'.");

            var availableColumns = GetAtlasTileCount(texture.Width, tileWidth, margin, spacing);
            var availableRows = GetAtlasTileCount(texture.Height, tileHeight, margin, spacing);
            if (columns == 0)
                columns = availableColumns;
            if (columns <= 0 || columns > availableColumns)
            {
                Raylib.UnloadTexture(texture);
                throw new InvalidDataException($"The tileset '{imagePath}' has an invalid column count.");
            }

            var tileCount = ReadNonNegativeInt(tilesetDocument.TileCount, "tilecount");
            if (tileCount == 0)
                tileCount = columns * availableRows;

            _tileSets.Add(new TileSet(
                firstGid,
                tileCount,
                columns,
                tileWidth,
                tileHeight,
                margin,
                spacing,
                texture));

            foreach (var tile in tilesetDocument.Tiles)
            {
                if (HasTrueProperty(tile.Properties, "collidable"))
                    _collidableTileGids.Add(firstGid + ReadNonNegativeUInt(tile.Id, "tile id"));
            }
        }

        if (_tileSets.Count == 0)
            throw new InvalidDataException($"The map '{MapPath}' does not define any tilesets.");

        _tileSets.Sort((left, right) => left.FirstGid.CompareTo(right.FirstGid));
        for (var i = 1; i < _tileSets.Count; i++)
        {
            if (_tileSets[i - 1].FirstGid == _tileSets[i].FirstGid)
                throw new InvalidDataException("Tileset firstgid values must be unique.");
        }
    }

    private void LoadLayers(TiledMapData map)
    {
        foreach (var element in map.Layers)
        {
            var width = ReadPositiveInt(element.Width, "width", Width);
            var height = ReadPositiveInt(element.Height, "height", Height);
            var data = element.Data
                ?? throw new InvalidDataException("A tile layer is missing its data element.");
            if (data.Encoding != "csv" || data.Compression is not null)
            {
                throw new NotSupportedException("Tile layers must use uncompressed CSV encoding.");
            }

            var values = (data.Value ?? string.Empty).Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (values.Length != width * height)
                throw new InvalidDataException("A tile layer's data does not match its dimensions.");

            var gids = new uint[values.Length];
            for (var i = 0; i < values.Length; i++)
            {
                if (!uint.TryParse(values[i], NumberStyles.None, CultureInfo.InvariantCulture, out gids[i]))
                    throw new InvalidDataException($"Invalid tile ID '{values[i]}' in the map.");

                if (GidHasFlipFlags(gids[i]))
                    throw new NotSupportedException("Flipped Tiled tiles are not supported.");

                if (gids[i] != 0)
                    _ = FindTileSet(gids[i]);
            }

            _layers.Add(new TileLayer(
                gids,
                width,
                height,
                ReadNonNegativeInt(element.X, "x"),
                ReadNonNegativeInt(element.Y, "y"),
                ReadFloat(element.OffsetX, "offsetx"),
                ReadFloat(element.OffsetY, "offsety"),
                element.Visible != "0",
                HasTrueProperty(element.Properties, "collidable")));
        }
    }

    private void LoadCollisionAreas(TiledMapData map)
    {
        foreach (var objectGroup in map.ObjectGroups)
        {
            var groupIsCollision = string.Equals(
                    objectGroup.Name, "collision", StringComparison.OrdinalIgnoreCase) ||
                HasTrueProperty(objectGroup.Properties, "collidable");
            if (!groupIsCollision)
                continue;

            var groupX = ReadFloat(objectGroup.OffsetX, "offsetx");
            var groupY = ReadFloat(objectGroup.OffsetY, "offsety");
            foreach (var item in objectGroup.Objects)
            {
                if (item.Ellipse is not null || item.Polygon is not null || item.Polyline is not null ||
                    item.Point is not null || item.Text is not null)
                {
                    throw new NotSupportedException("Collision objects must be rectangles.");
                }

                var x = ReadFloat(item.X, "object x") + groupX;
                var y = ReadFloat(item.Y, "object y") + groupY;
                var width = ReadFloat(item.Width, "object width");
                var height = ReadFloat(item.Height, "object height");
                if (width <= 0 || height <= 0)
                    throw new InvalidDataException("Collision rectangles must have positive dimensions.");

                _collisionAreas.Add(new Rectangle(x, y, width, height));
            }
        }
    }

    private TileSet FindTileSet(uint gid)
    {
        for (var i = _tileSets.Count - 1; i >= 0; i--)
        {
            var tileSet = _tileSets[i];
            if (gid < tileSet.FirstGid)
                continue;

            var localId = gid - tileSet.FirstGid;
            if (localId >= tileSet.TileCount)
                break;

            _ = tileSet.GetSourceRectangle(localId);
            return tileSet;
        }

        throw new InvalidDataException($"Tile ID {gid} does not belong to a loaded tileset.");
    }

    private void UnloadTileSets()
    {
        foreach (var tileSet in _tileSets)
            Raylib.UnloadTexture(tileSet.Texture);

        _tileSets.Clear();
    }

    private static bool GidHasFlipFlags(uint gid) => (gid & 0xF0000000) != 0;

    private static int GetAtlasTileCount(int imageSize, int tileSize, int margin, int spacing) =>
        (imageSize - margin * 2 + spacing) / (tileSize + spacing);

    private static int ReadPositiveInt(string? value, string attribute, int? defaultValue = null)
    {
        var parsedValue = ReadInt(value, attribute, defaultValue);
        if (parsedValue <= 0)
            throw new InvalidDataException($"The '{attribute}' value must be positive.");

        return parsedValue;
    }

    private static int ReadNonNegativeInt(string? value, string attribute, int defaultValue = 0)
    {
        var parsedValue = ReadInt(value, attribute, defaultValue);
        if (parsedValue < 0)
            throw new InvalidDataException($"The '{attribute}' value cannot be negative.");

        return parsedValue;
    }

    private static uint ReadNonNegativeUInt(string? value, string attribute)
    {
        if (uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedValue))
            return parsedValue;

        throw new InvalidDataException($"The '{attribute}' value is missing or invalid.");
    }

    private static bool HasTrueProperty(TiledPropertiesData? properties, string name)
    {
        var property = properties?.Items.FirstOrDefault(item =>
            string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
        if (property is null)
            return false;

        var valueText = property.Value ?? property.Text;
        if (bool.TryParse(valueText, out var value))
            return value;

        throw new InvalidDataException($"The Tiled property '{name}' must be true or false.");
    }

    private static int ReadInt(string? value, string attribute, int? defaultValue = null)
    {
        if (value is null && defaultValue.HasValue)
            return defaultValue.Value;
        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
            return result;

        throw new InvalidDataException($"The '{attribute}' value is missing or invalid.");
    }

    private static uint ReadPositiveUInt(string? value, string attribute)
    {
        if (uint.TryParse(
                value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var parsedValue) &&
            parsedValue > 0)
        {
            return parsedValue;
        }

        throw new InvalidDataException($"The '{attribute}' value is missing or invalid.");
    }

    private static float ReadFloat(string? value, string attribute)
    {
        if (value is null)
            return 0;
        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) &&
            float.IsFinite(result))
        {
            return result;
        }

        throw new InvalidDataException($"The '{attribute}' value is invalid.");
    }

    private static T DeserializeXml<T>(string path) where T : class
    {
        using var stream = File.OpenRead(path);
        return (T?)new XmlSerializer(typeof(T)).Deserialize(stream)
            ?? throw new InvalidDataException($"The file '{path}' has no document content.");
    }

    [XmlRoot("map")]
    public sealed class TiledMapData
    {
        [XmlAttribute("orientation")]
        public string? Orientation { get; set; }

        [XmlAttribute("infinite")]
        public string? Infinite { get; set; }

        [XmlAttribute("width")]
        public string? Width { get; set; }

        [XmlAttribute("height")]
        public string? Height { get; set; }

        [XmlAttribute("tilewidth")]
        public string? TileWidth { get; set; }

        [XmlAttribute("tileheight")]
        public string? TileHeight { get; set; }

        [XmlElement("tileset")]
        public List<TiledTilesetData> TileSets { get; set; } = [];

        [XmlElement("layer")]
        public List<TiledLayerData> Layers { get; set; } = [];

        [XmlElement("objectgroup")]
        public List<TiledObjectGroupData> ObjectGroups { get; set; } = [];
    }

    [XmlRoot("tileset")]
    public sealed class TiledTilesetData
    {
        [XmlAttribute("firstgid")]
        public string? FirstGid { get; set; }

        [XmlAttribute("source")]
        public string? Source { get; set; }

        [XmlAttribute("tilewidth")]
        public string? TileWidth { get; set; }

        [XmlAttribute("tileheight")]
        public string? TileHeight { get; set; }

        [XmlAttribute("tilecount")]
        public string? TileCount { get; set; }

        [XmlAttribute("columns")]
        public string? Columns { get; set; }

        [XmlAttribute("margin")]
        public string? Margin { get; set; }

        [XmlAttribute("spacing")]
        public string? Spacing { get; set; }

        [XmlElement("image")]
        public TiledImageData? Image { get; set; }

        [XmlElement("tile")]
        public List<TiledTileData> Tiles { get; set; } = [];
    }

    public sealed class TiledImageData
    {
        [XmlAttribute("source")]
        public string? Source { get; set; }
    }

    public sealed class TiledLayerData
    {
        [XmlAttribute("width")]
        public string? Width { get; set; }

        [XmlAttribute("height")]
        public string? Height { get; set; }

        [XmlAttribute("x")]
        public string? X { get; set; }

        [XmlAttribute("y")]
        public string? Y { get; set; }

        [XmlAttribute("offsetx")]
        public string? OffsetX { get; set; }

        [XmlAttribute("offsety")]
        public string? OffsetY { get; set; }

        [XmlAttribute("visible")]
        public string? Visible { get; set; }

        [XmlElement("properties")]
        public TiledPropertiesData? Properties { get; set; }

        [XmlElement("data")]
        public TiledLayerContent? Data { get; set; }
    }

    public sealed class TiledTileData
    {
        [XmlAttribute("id")]
        public string? Id { get; set; }

        [XmlElement("properties")]
        public TiledPropertiesData? Properties { get; set; }
    }

    public sealed class TiledPropertiesData
    {
        [XmlElement("property")]
        public List<TiledPropertyData> Items { get; set; } = [];
    }

    public sealed class TiledPropertyData
    {
        [XmlAttribute("name")]
        public string? Name { get; set; }

        [XmlAttribute("value")]
        public string? Value { get; set; }

        [XmlText]
        public string? Text { get; set; }
    }

    public sealed class TiledObjectGroupData
    {
        [XmlAttribute("name")]
        public string? Name { get; set; }

        [XmlAttribute("offsetx")]
        public string? OffsetX { get; set; }

        [XmlAttribute("offsety")]
        public string? OffsetY { get; set; }

        [XmlElement("properties")]
        public TiledPropertiesData? Properties { get; set; }

        [XmlElement("object")]
        public List<TiledObjectData> Objects { get; set; } = [];
    }

    public sealed class TiledObjectData
    {
        [XmlAttribute("x")]
        public string? X { get; set; }

        [XmlAttribute("y")]
        public string? Y { get; set; }

        [XmlAttribute("width")]
        public string? Width { get; set; }

        [XmlAttribute("height")]
        public string? Height { get; set; }

        [XmlElement("ellipse")]
        public object? Ellipse { get; set; }

        [XmlElement("polygon")]
        public object? Polygon { get; set; }

        [XmlElement("polyline")]
        public object? Polyline { get; set; }

        [XmlElement("point")]
        public object? Point { get; set; }

        [XmlElement("text")]
        public object? Text { get; set; }
    }

    public sealed class TiledLayerContent
    {
        [XmlAttribute("encoding")]
        public string? Encoding { get; set; }

        [XmlAttribute("compression")]
        public string? Compression { get; set; }

        [XmlText]
        public string? Value { get; set; }
    }

    private sealed record TileLayer(
        uint[] Gids,
        int Width,
        int Height,
        int X,
        int Y,
        float OffsetX,
        float OffsetY,
        bool Visible,
        bool Collidable);

    private readonly record struct GridPoint(int X, int Y);

    private sealed class TileSet
    {
        private readonly int _columns;
        private readonly int _tileWidth;
        private readonly int _tileHeight;
        private readonly int _margin;
        private readonly int _spacing;

        public uint FirstGid { get; }
        public int TileCount { get; }
        public Texture2D Texture { get; }

        public TileSet(
            uint firstGid,
            int tileCount,
            int columns,
            int tileWidth,
            int tileHeight,
            int margin,
            int spacing,
            Texture2D texture)
        {
            FirstGid = firstGid;
            TileCount = tileCount;
            Texture = texture;
            _columns = columns;
            _tileWidth = tileWidth;
            _tileHeight = tileHeight;
            _margin = margin;
            _spacing = spacing;
        }

        public Rectangle GetSourceRectangle(uint localId)
        {
            if (localId >= TileCount)
                throw new InvalidDataException($"Tile ID {FirstGid + localId} is outside its tileset.");

            var x = _margin + (int)(localId % (uint)_columns) * (_tileWidth + _spacing);
            var y = _margin + (int)(localId / (uint)_columns) * (_tileHeight + _spacing);
            if (x + _tileWidth > Texture.Width || y + _tileHeight > Texture.Height)
                throw new InvalidDataException($"Tile ID {FirstGid + localId} is outside its tileset image.");

            return new Rectangle(x, y, _tileWidth, _tileHeight);
        }
    }
}

public sealed class WorldSystem : IDisposable
{
    private static WorldSystem? _instance;
    private readonly Dictionary<string, World> _worlds = new(StringComparer.Ordinal);

    private WorldSystem() { }

    public static WorldSystem Instance => _instance ??= new WorldSystem();

    public World? CurrentWorld { get; private set; }

    public World LoadWorld(string name, string mapPath)
    {
        if (_worlds.ContainsKey(name))
            throw new ArgumentException($"A world named '{name}' is already loaded.", nameof(name));

        var world = new World(name, mapPath);
        _worlds.Add(name, world);
        return world;
    }

    public void SelectWorld(string name)
    {
        if (!_worlds.TryGetValue(name, out var world))
            throw new KeyNotFoundException($"No world named '{name}' is loaded.");

        CurrentWorld = world;
    }

    public void Draw()
    {
        if (CurrentWorld is null)
            throw new InvalidOperationException("No world has been selected.");

        CurrentWorld.Draw();
    }

    public void UnloadWorld(string name)
    {
        if (!_worlds.Remove(name, out var world))
            return;

        if (ReferenceEquals(CurrentWorld, world))
            CurrentWorld = null;
        world.Dispose();
    }

    public void Dispose()
    {
        List<Exception>? errors = null;
        foreach (var world in _worlds.Values)
        {
            try
            {
                world.Dispose();
            }
            catch (Exception exception)
            {
                errors ??= [];
                errors.Add(exception);
            }
        }

        _worlds.Clear();
        CurrentWorld = null;

        if (errors is not null)
        {
            throw new AggregateException("One or more worlds failed to unload.", errors);
        }
    }
}
