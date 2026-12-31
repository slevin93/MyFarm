using System.Numerics;
using Raylib_cs;

namespace MyFarm.App.Core;

public sealed class CameraSystem
{
    private const float MinimumZoom = 1f;
    private const float MaximumZoom = 8f;
    private const float ScrollZoomSpeed = 0.5f;

    private static CameraSystem? _instance;
    private Camera2D _camera;
    private Entity? _followTarget;
    private float _zoom = 4;
    private Rectangle _viewport;

    private CameraSystem()
    {
        _viewport = new Rectangle(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
        _camera = new Camera2D
        {
            Rotation = 0,
            Zoom = _zoom
        };
    }

    public static CameraSystem Instance => _instance ??= new CameraSystem();

    public float Zoom
    {
        get => _zoom;
        set
        {
            if (!float.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _zoom = Math.Clamp(value, MinimumZoom, MaximumZoom);
        }
    }

    public void Follow(Entity target)
    {
        ArgumentNullException.ThrowIfNull(target);
        _followTarget = target;
    }

    public void Update()
    {
        Zoom += Raylib.GetMouseWheelMove() * ScrollZoomSpeed;

        var screenWidth = Raylib.GetScreenWidth();
        var screenHeight = Raylib.GetScreenHeight();
        if (screenWidth > 0 && screenHeight > 0)
        {
            _viewport = new Rectangle(0, 0, screenWidth, screenHeight);

            _camera.Offset = new Vector2(screenWidth / 2f, screenHeight / 2f);
            _camera.Zoom = _zoom;

            var world = WorldSystem.Instance.CurrentWorld;
            if (world is not null)
            {
                var worldWidth = world.Width * (float)world.TileWidth;
                var worldHeight = world.Height * (float)world.TileHeight;
                _camera.Zoom = Math.Max(
                    _camera.Zoom,
                    Math.Max(screenWidth / worldWidth, screenHeight / worldHeight));
            }

            if (_followTarget is not null)
                _camera.Target = _followTarget.Position + _followTarget.Size / 2;

            if (world is not null)
            {
                var halfViewWidth = screenWidth / (2f * _camera.Zoom);
                var halfViewHeight = screenHeight / (2f * _camera.Zoom);
                _camera.Target = new Vector2(
                    ClampTarget(_camera.Target.X, halfViewWidth, world.Width * world.TileWidth),
                    ClampTarget(_camera.Target.Y, halfViewHeight, world.Height * world.TileHeight));
            }
        }
    }

    private static float ClampTarget(float target, float halfViewSize, float worldSize) =>
        worldSize <= halfViewSize * 2
            ? worldSize / 2f
            : Math.Clamp(target, halfViewSize, worldSize - halfViewSize);

    public void BeginMode2D()
    {
        Raylib.BeginScissorMode(
            (int)_viewport.X,
            (int)_viewport.Y,
            (int)_viewport.Width,
            (int)_viewport.Height);
        Raylib.BeginMode2D(_camera);
    }

    public void EndMode2D()
    {
        Raylib.EndMode2D();
        Raylib.EndScissorMode();
    }

    public bool TryGetWorldPosition(Vector2 screenPosition, out Vector2 worldPosition)
    {
        if (!Raylib.CheckCollisionPointRec(screenPosition, _viewport))
        {
            worldPosition = Vector2.Zero;
            return false;
        }

        worldPosition = Raylib.GetScreenToWorld2D(screenPosition, _camera);
        return true;
    }
}
