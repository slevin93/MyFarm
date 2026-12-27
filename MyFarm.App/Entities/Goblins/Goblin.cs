using System.Numerics;
using MyFarm.App.Core;
using Raylib_cs;

namespace MyFarm.App.Entities.Goblins;

public class Goblin : Entity
{
    private readonly Texture2D _idleTexture;
    private bool _disposed;
    
    public Goblin(string name, Vector2 position) : base(name, position, new Vector2(96, 96))
    {
        // Load player animations
        _idleTexture = Raylib.LoadTexture(
            Path.Combine(AppContext.BaseDirectory, "Assets", "Characters", "Goblin", "PNG", "spr_idle_strip9.png"));
        var idleAnimation = new Animation("Idle", _idleTexture, Vector2.Zero, 96, 64, 8, 9);
        Animator.AddAnimation(idleAnimation);
        Animator.Play("Idle");
        Material.Color = Color.White;
    }

    public override void Dispose()
    {
        if (_disposed)
            return;

        Raylib.UnloadTexture(_idleTexture);
        _disposed = true;
    }
}
