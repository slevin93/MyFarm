using System.Numerics;
using MyFarm.App.Core;
using MyFarm.App.Entities.Goblins;
using MyFarm.App.Entities.Players;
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

        var player = new Player(new Vector2(100, 100));
        EntitySystem.Instance.AddEntity(player);
        CameraSystem.Instance.Follow(player);

        var chicken = new Goblin("Goblin", new Vector2(100, 200));
        EntitySystem.Instance.AddEntity(chicken);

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

        player.Dispose();
        SoundSystem.Instance.UnloadAssets();
        Raylib.CloseWindow();
    }
}