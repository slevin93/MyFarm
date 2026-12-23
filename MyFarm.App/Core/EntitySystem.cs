using System.Numerics;
using Raylib_cs;

namespace MyFarm.App.Core;

public class EntitySystem
{
    private static EntitySystem? _instance = null;
    private List<Entity> _entitiesToAdd { get; set; } = new List<Entity>();
    private List<Entity> _entitiesToDelete { get; set; } = new List<Entity>();

    private EntitySystem() { }

    public static EntitySystem Instance
    {
        get
        {
            _instance ??= new EntitySystem();

            return _instance;
        }
    }

    public List<Entity> Entities { get; private set; } = new List<Entity>();

    public void AddEntity(Entity entity)
    {
        _entitiesToAdd.Add(entity);
    }

    public void RemoveEntity(Entity entity)
    {
        _entitiesToDelete.Add(entity);
    }

    public void CommitChanges()
    {
        foreach (var toRemove in _entitiesToDelete)
        {
            Entities.Remove(toRemove);
        }

        foreach (var toAdd in _entitiesToAdd)
        {
            Entities.Add(toAdd);
        }

        _entitiesToAdd.Clear();
        _entitiesToDelete.Clear();
    }

    public void Update(float deltaTime)
    {
        foreach (var entity in Entities)
        {
            entity.Update(deltaTime);
        }
    }

    public void Draw()
    {
        foreach (var entity in Entities)
        {
            entity.Draw();
        }
    }

    public void PrintEntities()
    {
        foreach (var entity in Entities)
        {
            Console.WriteLine(entity.Name);
        }
    }
}

public class Material
{
    public Color Color { get; set; } = Color.Black;
}

public class Entity
{
    public string Name { get; set; }
    public Vector2 Position { get; set; }
    public Vector2 Size { get; set; }

    public Material Material { get; set; } = new Material();
    public Animation? CurrentAnimation { get; set; } = null;
    public List<Animation> Animations { get; set; } = [];

    public Entity(string name, Vector2 position, Vector2 size)
    {
        Name = name;
        Position = position;
        Size = size;
    }

    public virtual void Update(float deltaTime)
    {
        CurrentAnimation?.Update(deltaTime);

        if (Raylib.IsKeyDown(KeyboardKey.W) && Name == "Player")
            Position += new Vector2(1, 0) * deltaTime * 300f;
    }

    public virtual void Draw()
    {
        if (CurrentAnimation != null)
        {
            CurrentAnimation.Draw(Position, Material.Color);
        }
        else
        {
            // We don't have textures yet so just draw the colour for now
            Raylib.DrawRectangle((int)Position.X, (int)Position.Y, (int)Size.X, (int)Size.Y, Material.Color);
        }

#if DEBUG
        Raylib.DrawRectangleLines((int)Position.X, (int)Position.Y, (int)Size.X, (int)Size.Y, Color.Red);
#endif
    }
}
