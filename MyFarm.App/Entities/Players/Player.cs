using System.Numerics;
using MyFarm.App.Core;
using Raylib_cs;

namespace MyFarm.App.Entities.Players;

public class Player : Entity
{
    const float speed = 100;
    private readonly Texture2D _idleTexture;
    private readonly Texture2D _walkingTexture;
    private bool _disposed;

    public Player(Vector2 position) : base("Player", position, new Vector2(16, 16))
    {
        CollisionSize = new Vector2(16, 16);
        SpriteOffset = new Vector2(-40, -23);

        // Load player animations
        _idleTexture = Raylib.LoadTexture(
            Path.Combine(AppContext.BaseDirectory, "Assets", "Characters", "Human", "IDLE", "base_idle_strip9.png"));
        _walkingTexture = Raylib.LoadTexture(
            Path.Combine(AppContext.BaseDirectory, "Assets", "Characters", "Human", "WALKING", "base_walk_strip8.png"));
        Animator.AddAnimation(new Animation("Idle", _idleTexture, Vector2.Zero, 96, 64, 9, 9));
        Animator.AddAnimation(new Animation("Walking", _walkingTexture, Vector2.Zero, 96, 64, 8, 8));
        Animator.Play("Idle");
        Material.Color = Color.White;
    }

    public override void Dispose()
    {
        if (_disposed)
            return;

        Raylib.UnloadTexture(_idleTexture);
        Raylib.UnloadTexture(_walkingTexture);
        _disposed = true;
    }

    public override void Update(float deltaTime)
    {
        Vector2 movement = Vector2.Zero;

        if (Raylib.IsKeyDown(KeyboardKey.D))
            movement += new Vector2(1, 0);

        if (Raylib.IsKeyDown(KeyboardKey.A))
            movement += new Vector2(-1, 0);

        if (Raylib.IsKeyDown(KeyboardKey.W))
            movement += new Vector2(0, -1);
        
        if (Raylib.IsKeyDown(KeyboardKey.S))
            movement += new Vector2(0, 1);

        if (movement.LengthSquared() > 1f)
            movement = Vector2.Normalize(movement);
        
        var isMoving = movement != Vector2.Zero;
        Animator.SetHorizontalDirection(movement.X);
        Animator.Play(isMoving ? "Walking" : "Idle");

        EntitySystem.Instance.Move(this, movement * deltaTime * speed);

        base.Update(deltaTime);
    }
}
