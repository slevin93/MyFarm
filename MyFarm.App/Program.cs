using System.Numerics;
using MyFarm.App.Core;
using Raylib_cs;

internal static class Program
{
    // STAThread is required if you deploy using NativeAOT on Windows
    // See https://github.com/raylib-cs/raylib-cs/issues/301
    [System.STAThread]
    public static void Main()
    {
        Raylib.SetConfigFlags(ConfigFlags.ResizableWindow);
        Raylib.InitWindow(800, 480, "Hello, World");

        Raylib.SetTargetFPS(60);
        SoundSystem.Instance.LoadAssets(Path.Combine(AppContext.BaseDirectory, "Assets", "Sounds"));

        // Create base player for testing
        var idleTexture = Raylib.LoadTexture(
            Path.Combine(AppContext.BaseDirectory, "Assets", "Characters", "Human", "IDLE", "base_idle_strip9.png"));
        var idleAnimation = new Animation("Idle", idleTexture, Vector2.Zero, 96, 64, 9, 9);
        var player = new Entity("Player", new Vector2(100, 100), new Vector2(96, 64))
        {
            Material = { Color = Color.White },
            CurrentAnimation = idleAnimation
        };
        player.Animations.Add(idleAnimation);
        EntitySystem.Instance.AddEntity(player);

        CameraSystem.Instance.Follow(player);

        while (!Raylib.WindowShouldClose())
        {
            var deltaTime = Raylib.GetFrameTime();

            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.White);

            EntitySystem.Instance.CommitChanges();
            EntitySystem.Instance.Update(deltaTime);

            CameraSystem.Instance.Update();
            CameraSystem.Instance.BeginMode2D();

            EntitySystem.Instance.Draw();
            
            CameraSystem.Instance.EndMode2D();

            Raylib.DrawText("Hello, world!", 12, 12, 20, Color.Black);

            Raylib.EndDrawing();
        }

        Raylib.UnloadTexture(idleTexture);
        SoundSystem.Instance.UnloadAssets();
        Raylib.CloseWindow();
    }
}