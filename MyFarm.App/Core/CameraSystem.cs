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

    private CameraSystem()
    {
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
        _camera.Offset = new Vector2(Raylib.GetScreenWidth() / 2f, Raylib.GetScreenHeight() / 2f);

        if (_followTarget is not null)
        {
            _camera.Target = _followTarget.Position + _followTarget.Size / 2;
        }
    }

    public void BeginMode2D()
    {
        Raylib.BeginMode2D(_camera);
    }

    public void EndMode2D()
    {
        Raylib.EndMode2D();
    }
}
