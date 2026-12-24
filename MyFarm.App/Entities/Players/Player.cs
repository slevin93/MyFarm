using System.Numerics;
using MyFarm.App.Core;
using Raylib_cs;

namespace MyFarm.App.Entities.Players;

public class Player : Entity, IDisposable
{
    const float speed = 100;
    private readonly Texture2D _idleTexture;
    private readonly Texture2D _walkingTexture;
    private readonly Animation _idleAnimation;
    private readonly Animation _walkingAnimation;
    private bool _lastMovementWasLeft;

    public Player(Vector2 position) : base("Player", position, new Vector2(96, 96))
    {
        // Load player animations
        _idleTexture = Raylib.LoadTexture(
            Path.Combine(AppContext.BaseDirectory, "Assets", "Characters", "Human", "IDLE", "base_idle_strip9.png"));
        _walkingTexture = Raylib.LoadTexture(
            Path.Combine(AppContext.BaseDirectory, "Assets", "Characters", "Human", "WALKING", "base_walk_strip8.png"));
        _idleAnimation = new Animation("Idle", _idleTexture, Vector2.Zero, 96, 64, 9, 9);
        _walkingAnimation = new Animation("Walking", _walkingTexture, Vector2.Zero, 96, 64, 8, 8);
        Animations.Add(_idleAnimation);
        Animations.Add(_walkingAnimation);
        CurrentAnimation = _idleAnimation;
        Material.Color = Color.White;
    }

    public void Dispose()
    {
        Raylib.UnloadTexture(_idleTexture);
        Raylib.UnloadTexture(_walkingTexture);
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
        if (movement.X != 0)
            _lastMovementWasLeft = movement.X < 0;

        _walkingAnimation.FlipHorizontally = movement.X < 0;
        _idleAnimation.FlipHorizontally = _lastMovementWasLeft;
        CurrentAnimation = isMoving ? _walkingAnimation : _idleAnimation;

        Position += movement * deltaTime * speed;

        base.Update(deltaTime);
    }
}
