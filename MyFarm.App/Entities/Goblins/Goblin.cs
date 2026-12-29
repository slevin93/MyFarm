using System.Numerics;
using MyFarm.App.Core;
using Raylib_cs;

namespace MyFarm.App.Entities.Goblins;

public class Goblin : Entity
{
    private const float MovementSpeed = 80;
    private readonly Texture2D _idleTexture;
    private IReadOnlyList<Vector2>? _path;
    private int _nextWaypoint;
    private bool _disposed;
    
    public Goblin(string name, Vector2 position) : base(name, position, new Vector2(16, 16))
    {
        CollisionSize = new Vector2(16, 16);
        SpriteOffset = new Vector2(-40, -23);
        BlocksMovement = true;

        // Load player animations
        _idleTexture = Raylib.LoadTexture(
            Path.Combine(AppContext.BaseDirectory, "Assets", "Characters", "Goblin", "PNG", "spr_idle_strip9.png"));
        var idleAnimation = new Animation("Idle", _idleTexture, Vector2.Zero, 96, 64, 8, 9);
        Animator.AddAnimation(idleAnimation);
        Animator.Play("Idle");
        Material.Color = Color.White;
    }

    public void MoveTo(Vector2 destination)
    {
        _path = EntitySystem.Instance.FindPath(this, destination);
        _nextWaypoint = 0;
    }

    public override void Update(float deltaTime)
    {
        if (_path is not null && _nextWaypoint < _path.Count)
        {
            var displacement = _path[_nextWaypoint] - Position;
            var distance = displacement.Length();
            if (distance <= 1f)
            {
                _nextWaypoint++;
            }
            else
            {
                var travelDistance = Math.Min(MovementSpeed * deltaTime, distance);
                EntitySystem.Instance.Move(this, displacement / distance * travelDistance);
            }
        }

        base.Update(deltaTime);
    }

    public override void Dispose()
    {
        if (_disposed)
            return;

        Raylib.UnloadTexture(_idleTexture);
        _disposed = true;
    }
}
