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

        while (!Raylib.WindowShouldClose())
        {
            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.White);

            Raylib.DrawText("Hello, world!", 12, 12, 20, Color.Black);

            EntitySystem.Instance.CommitChanges();
            EntitySystem.Instance.Update();
            EntitySystem.Instance.Draw();

            EntitySystem.Instance.PrintEntities();

            Raylib.EndDrawing();
        }

        Raylib.CloseWindow();
    }
}