using System.Numerics;
using Raylib_cs;

namespace MyFarm.App.Core;

public class EntitySystem : IDisposable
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
        var removedEntities = new HashSet<Entity>(ReferenceEqualityComparer.Instance);
        foreach (var toRemove in _entitiesToDelete)
        {
            if (Entities.Remove(toRemove) || _entitiesToAdd.Remove(toRemove))
            {
                removedEntities.Add(toRemove);
            }
        }

        foreach (var toAdd in _entitiesToAdd)
        {
            if (!removedEntities.Contains(toAdd))
            {
                Entities.Add(toAdd);
            }
        }

        _entitiesToAdd.Clear();
        _entitiesToDelete.Clear();
        DisposeEntities(removedEntities);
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

    public void Dispose()
    {
        var allEntities = new HashSet<Entity>(Entities, ReferenceEqualityComparer.Instance);
        allEntities.UnionWith(_entitiesToAdd);
        Entities.Clear();
        _entitiesToAdd.Clear();
        _entitiesToDelete.Clear();

        DisposeEntities(allEntities);
    }

    private static void DisposeEntities(IEnumerable<Entity> entities)
    {
        List<Exception>? errors = null;
        foreach (var entity in entities)
        {
            try
            {
                entity.Dispose();
            }
            catch (Exception exception)
            {
                errors ??= [];
                errors.Add(exception);
            }
        }

        if (errors is not null)
        {
            throw new AggregateException("One or more entities failed to dispose.", errors);
        }
    }
}

public class Material
{
    public Color Color { get; set; } = Color.Black;
}

public class Entity : IDisposable
{
    public string Name { get; set; }
    public Vector2 Position { get; set; }
    public Vector2 Size { get; set; }

    public Material Material { get; set; } = new Material();
    public AnimationController Animator { get; } = new();

    public Entity(string name, Vector2 position, Vector2 size)
    {
        Name = name;
        Position = position;
        Size = size;
    }

    public virtual void Update(float deltaTime)
    {
        Animator.Update(deltaTime);
    }

    public virtual void Draw()
    {
        if (Animator.CurrentAnimation != null)
        {
            Animator.Draw(Position, Material.Color);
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

    public virtual void Dispose() { }
}
