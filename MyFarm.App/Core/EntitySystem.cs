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

    public bool CanOccupy(Entity entity, Vector2 position)
    {
        ArgumentNullException.ThrowIfNull(entity);

        var bounds = entity.GetCollisionBounds(position);
        if (!float.IsFinite(bounds.X) || !float.IsFinite(bounds.Y) ||
            !float.IsFinite(bounds.Width) || !float.IsFinite(bounds.Height) ||
            bounds.Width <= 0 || bounds.Height <= 0)
        {
            return false;
        }

        if (WorldSystem.Instance.CurrentWorld is { } world && !world.CanOccupy(bounds))
            return false;

        return CanOtherEntitiesOccupy(entity, bounds);
    }

    public IReadOnlyList<Vector2>? FindPath(Entity entity, Vector2 destination)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var world = WorldSystem.Instance.CurrentWorld
            ?? throw new InvalidOperationException("No world has been selected.");

        return world.FindPath(
            entity.Position,
            destination,
            entity.CollisionSize,
            entity.CollisionOffset,
            bounds => CanOtherEntitiesOccupy(entity, bounds));
    }

    private bool CanOtherEntitiesOccupy(Entity entity, Rectangle bounds)
    {
        foreach (var other in Entities)
        {
            if (ReferenceEquals(entity, other) || !other.BlocksMovement)
                continue;

            if (Raylib.CheckCollisionRecs(bounds, other.GetCollisionBounds(other.Position)))
                return false;
        }

        return true;
    }

    public void Move(Entity entity, Vector2 displacement)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (!float.IsFinite(displacement.X) || !float.IsFinite(displacement.Y))
            throw new ArgumentOutOfRangeException(nameof(displacement));

        var position = entity.Position;
        var horizontalPosition = position + new Vector2(displacement.X, 0);
        if (CanOccupy(entity, horizontalPosition))
            position = horizontalPosition;

        var verticalPosition = position + new Vector2(0, displacement.Y);
        if (CanOccupy(entity, verticalPosition))
            position = verticalPosition;

        entity.Position = position;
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
    public Vector2 SpriteOffset { get; set; }
    public Vector2 CollisionSize { get; set; }
    public Vector2 CollisionOffset { get; set; }
    public bool BlocksMovement { get; set; }

    public Material Material { get; set; } = new Material();
    public AnimationController Animator { get; } = new();

    public Entity(string name, Vector2 position, Vector2 size)
    {
        Name = name;
        Position = position;
        Size = size;
        CollisionSize = size;
    }

    public Rectangle GetCollisionBounds(Vector2 position) => new(
        position.X + CollisionOffset.X,
        position.Y + CollisionOffset.Y,
        CollisionSize.X,
        CollisionSize.Y);

    public virtual void Update(float deltaTime)
    {
        Animator.Update(deltaTime);
    }

    public virtual void Draw()
    {
        if (Animator.CurrentAnimation != null)
        {
            Animator.Draw(Position + SpriteOffset, Material.Color);
        }
        else
        {
            // We don't have textures yet so just draw the colour for now
            Raylib.DrawRectangle((int)Position.X, (int)Position.Y, (int)Size.X, (int)Size.Y, Material.Color);
        }

#if DEBUG
        Raylib.DrawRectangleLines((int)Position.X, (int)Position.Y, (int)Size.X, (int)Size.Y, Color.Red);
        var collisionBounds = GetCollisionBounds(Position);
        Raylib.DrawRectangleLines(
            (int)collisionBounds.X,
            (int)collisionBounds.Y,
            (int)collisionBounds.Width,
            (int)collisionBounds.Height,
            Color.Green);
#endif
    }

    public virtual void Dispose() { }
}
