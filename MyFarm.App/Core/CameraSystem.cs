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
    private readonly float _initialAspectRatio;
    private Rectangle _viewport;

    private CameraSystem()
    {
        _initialAspectRatio = Raylib.GetScreenWidth() / (float)Raylib.GetScreenHeight();
        _viewport = new Rectangle(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
        _camera = new Camera2D
        {
            Rotation = 0,
            Zoom = 4
        };
    }

    public static CameraSystem Instance => _instance ??= new CameraSystem();

    public float Zoom
    {
        get => _camera.Zoom;
        set
        {
            if (!float.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _camera.Zoom = Math.Clamp(value, MinimumZoom, MaximumZoom);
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
            var screenAspectRatio = screenWidth / (float)screenHeight;
            if (screenAspectRatio > _initialAspectRatio)
            {
                var viewportWidth = screenHeight * _initialAspectRatio;
                _viewport = new Rectangle(
                    (screenWidth - viewportWidth) / 2f,
                    0,
                    viewportWidth,
                    screenHeight);
            }
            else
            {
                var viewportHeight = screenWidth / _initialAspectRatio;
                _viewport = new Rectangle(
                    0,
                    (screenHeight - viewportHeight) / 2f,
                    screenWidth,
                    viewportHeight);
            }

            _camera.Offset = new Vector2(
                _viewport.X + _viewport.Width / 2f,
                _viewport.Y + _viewport.Height / 2f);
        }

        if (_followTarget is not null)
        {
            _camera.Target = _followTarget.Position + _followTarget.Size / 2;
        }
    }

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
