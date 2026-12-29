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
        Raylib.InitWindow(800, 480, "MyFarm");

        try
        {
            using var resources = new ResourceSystem();
            var sounds = resources.Register(SoundSystem.Instance);
            var worldSystem = resources.Register(WorldSystem.Instance);
            var entities = resources.Register(EntitySystem.Instance);

            Raylib.SetTargetFPS(60);
            sounds.LoadAssets(Path.Combine(AppContext.BaseDirectory, "Assets", "Sounds"));

            worldSystem.LoadWorld(
                "Farm",
                Path.Combine(AppContext.BaseDirectory, "Editor", "farm.tmx"));
            worldSystem.SelectWorld("Farm");

            var player = new Player(new Vector2(100, 100));
            entities.AddEntity(player);
            CameraSystem.Instance.Follow(player);

            var goblin = new Goblin("Goblin", new Vector2(100, 200));
            entities.AddEntity(goblin);

            while (!Raylib.WindowShouldClose())
            {
                var deltaTime = Raylib.GetFrameTime();

                Raylib.BeginDrawing();
                Raylib.ClearBackground(Color.White);

                entities.CommitChanges();
                entities.Update(deltaTime);

                CameraSystem.Instance.Update();

                if (Raylib.IsMouseButtonPressed(MouseButton.Left) &&
                    CameraSystem.Instance.TryGetWorldPosition(Raylib.GetMousePosition(), out var target))
                {
                    goblin.MoveTo(target);
                }

                CameraSystem.Instance.BeginMode2D();

                worldSystem.Draw();
                entities.Draw();

                CameraSystem.Instance.EndMode2D();

                Raylib.DrawText("MyFarm", 12, 12, 20, Color.Black);

                Raylib.EndDrawing();
            }
        }
        finally
        {
            Raylib.CloseWindow();
        }

    }
}