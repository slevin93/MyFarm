# MyFarm

## Run the game

From the repository root, run:

```sh
dotnet run --project MyFarm.App/MyFarm.App.csproj
```

## Load and draw a world

`WorldSystem` stores named worlds and tracks the selected world. A `World`
loads a finite orthogonal TMX map, its tile layers, and the atlas images
referenced by its tilesets. The current farm map uses CSV-encoded tile layers
and an image atlas:

```csharp
var worlds = WorldSystem.Instance;
worlds.LoadWorld(
    "Farm",
    Path.Combine(AppContext.BaseDirectory, "Editor", "farm.tmx"));
worlds.SelectWorld("Farm");
```

Load worlds after `Raylib.InitWindow()`. The TMX file and any TSX tileset files
must be copied to the output directory alongside their referenced images.
Inside the camera's 2D drawing mode, draw the selected map before entities:

```csharp
CameraSystem.Instance.BeginMode2D();
WorldSystem.Instance.Draw();
EntitySystem.Instance.Draw();
CameraSystem.Instance.EndMode2D();
```

Switch between already loaded maps with `SelectWorld("WorldName")`. `ResourceSystem`
can coordinate cleanup of loaded worlds, entities, sounds, and other disposable
resources before closing the Raylib window. Entities removed from the entity
system are disposed when pending changes are committed.

```csharp
try
{
    using (var resources = new ResourceSystem())
    {
        var worlds = resources.Register(WorldSystem.Instance);
        var entities = resources.Register(EntitySystem.Instance);
        var sounds = resources.Register(SoundSystem.Instance);
        var shader = resources.Register(new CosyDreamShader());

        // Load and use game resources here.
    }
}
finally
{
    Raylib.CloseWindow();
}
```

Currently supported maps are finite orthogonal TMX maps with uncompressed CSV
tile layers and single-image tileset atlases. Infinite maps, flipped tile IDs,
and image-collection tilesets are not supported.

## Configure collisions in Tiled

Imported tile layers and collision areas block entity movement. In Tiled, mark
a tile layer with a boolean custom property named `collidable` to make every
non-empty tile on that layer solid where no later tile layer covers it. This
lets a collidable water layer sit beneath walkable sand or land. To mark only
selected atlas tiles, add a boolean `collidable` property to each tile in its
tileset. Tile properties can be defined in the map or in an external TSX
tileset.

Add rectangular collision regions to an object layer named `Collision` (case
insensitive), or mark another object layer with the boolean `collidable`
property. Collision object coordinates and sizes are in map pixels; only
rectangles are currently supported.

Entities only block movement when `BlocksMovement` is enabled. `CollisionSize`
and `CollisionOffset` tune the entity's movement bounds independently from its
visual size. Player movement checks imported map collisions and blocking
entities, sliding along obstacles when moving diagonally.

## Find paths

`World.FindPath` runs A* over the map's tile grid using the supplied collider
size and offset. It returns entity-position waypoints at tile centers, `null`
when no route exists, or an empty list when the start and goal are in the same
tile. Diagonal corner-cutting is prevented. Use `EntitySystem.FindPath` to also
route around entities whose `BlocksMovement` property is enabled:

```csharp
var path = EntitySystem.Instance.FindPath(goblin, player.Position);
if (path is not null)
{
    foreach (var waypoint in path)
    {
        // Move the goblin toward each waypoint in order.
    }
}
```

In the sample game, left-clicking inside the camera viewport sends the goblin
along a path to that world position. Clicks in the letterboxed area are ignored.

## Add an entity

The examples below assume these namespaces are imported:

```csharp
using System.Numerics;
using MyFarm.App.Core;
using Raylib_cs;
```

Entities use pixel coordinates in the game world. Add one to the entity system:

```csharp
var crate = new Entity(
    "Crate",
    new Vector2(250, 150), // world position
    new Vector2(40, 40))   // size, used when drawing a plain rectangle
{
    Material = { Color = Color.Brown }
};

EntitySystem.Instance.AddEntity(crate);
```

Make an entity solid and customize its collision bounds independently of its
rendered size:

```csharp
crate.BlocksMovement = true;
crate.CollisionSize = new Vector2(32, 24);
crate.CollisionOffset = new Vector2(4, 8);
```

`AddEntity` queues the entity. It becomes active the next time
`CommitChanges()` is called in the game loop. To remove it, call
`EntitySystem.Instance.RemoveEntity(crate)`; the removal is also committed by
`CommitChanges()`. Debug builds draw a red outline around each entity's
`Position` and `Size`.

The game loop should commit changes, update entities with the frame time, and
draw them. The camera system is a singleton; tell it which entity to follow
once, then update it each frame. The mouse wheel zooms between 1× and 8×:

```csharp
CameraSystem.Instance.Follow(player);
```

In the game loop:

```csharp
var deltaTime = Raylib.GetFrameTime();

EntitySystem.Instance.CommitChanges();
EntitySystem.Instance.Update(deltaTime);
CameraSystem.Instance.Update();

CameraSystem.Instance.BeginMode2D();
EntitySystem.Instance.Draw();
CameraSystem.Instance.EndMode2D();
```

The camera keeps the window's initial aspect ratio when it is resized, centering
the game view with letterboxing or pillarboxing as needed.

## Add and play animations

An `Animation` describes a horizontal row of equally sized frames in a texture.
Its starting position is in texture pixels, `frameCount` is the number of
frames, and `framesPerSecond` controls playback speed. Animations loop
automatically.

Each entity has an `Animator` (`AnimationController`) that registers named
animations, selects the one to play, and handles updating, drawing, and
horizontal flipping. Animated characters use a 16×16 logical footprint while
their 96×64 sprite is drawn above and centered on that footprint with
`SpriteOffset`. For example, the bundled human idle sheet has nine 96×64 frames:

```csharp
var idleTexture = Raylib.LoadTexture(
    Path.Combine(AppContext.BaseDirectory, "Assets", "Characters", "Human",
        "IDLE", "base_idle_strip9.png"));
var walkingTexture = Raylib.LoadTexture(
    Path.Combine(AppContext.BaseDirectory, "Assets", "Characters", "Human",
        "WALKING", "base_walk_strip8.png"));

var player = new Entity("Player", new Vector2(100, 100), new Vector2(16, 16))
{
    SpriteOffset = new Vector2(-40, -23),
    Material = { Color = Color.White }
};

player.Animator.AddAnimation(new Animation(
    "Idle", idleTexture, Vector2.Zero, 96, 64, 9, 9f));
player.Animator.AddAnimation(new Animation(
    "Walking", walkingTexture, Vector2.Zero, 96, 64, 8, 8f));
player.Animator.Play("Idle");
EntitySystem.Instance.AddEntity(player);
```

Switch animations by name when the entity's state changes:

```csharp
player.Animator.Play("Walking");
// Later, when movement stops:
player.Animator.Play("Idle");
```

`Play` throws if the name has not been registered. Only the selected animation
advances during `EntitySystem.Update(deltaTime)`; switching away and back
resumes each animation at its previous frame.

To keep the facing direction consistent across animation changes, pass the
horizontal movement to `SetHorizontalDirection`. Negative values flip the
animation, positive values face the default direction, and zero leaves the
last horizontal facing unchanged:

```csharp
player.Animator.SetHorizontalDirection(movement.X);
player.Animator.Play(movement == Vector2.Zero ? "Idle" : "Walking");
```

The entity system updates and draws the animator, so pass
`Raylib.GetFrameTime()` to `EntitySystem.Update` each frame. Animated entities
draw at the frame's texture size; `Entity.Size` does not scale animations.
`SpriteOffset` positions the sprite relative to the entity's logical position.

Add each texture used by the game to `MyFarm.App.csproj` so it is copied beside
the built application:

```xml
<None Update="Assets/Characters/Human/ATTACK/base_attack_strip10.png"
      CopyToOutputDirectory="PreserveNewest" />
```

Textures are loaded after `Raylib.InitWindow()` and should be unloaded before
`Raylib.CloseWindow()`:

```csharp
Raylib.UnloadTexture(idleTexture);
Raylib.UnloadTexture(walkingTexture);
```

`Entity.Size` is used for plain rectangle entities.

## Load and play sounds

`SoundSystem` is a singleton. Load the bundled OGG files after creating the
window; it initializes Raylib's audio device if needed. Sound files are copied
to the output directory by the project:

```csharp
SoundSystem.Instance.LoadAssets(
    Path.Combine(AppContext.BaseDirectory, "Assets", "Sounds"));
```

Each loaded sound has a `Name` (the filename without its extension), a
`Category` (its relative folder under `Assets/Sounds`), and a `Playlist`.
Numbered variations in the same folder share a playlist name formed by
removing the trailing underscore and number. For example, `Footstep_Grass_01`
through `Footstep_Grass_05` are in category `Footsteps/Grass` and playlist
`Footstep_Grass`.

Play an individual sound by category and name, or play a random variation from
a playlist:

```csharp
SoundSystem.Instance.Play("Animals/Bees", "Bee_01");
SoundSystem.Instance.PlayPlaylist("Footsteps/Grass", "Footstep_Grass");
```

Inspect the loaded metadata through `SoundSystem.Instance.Sounds`. Unload all
sounds before closing the window; the sound system also closes the audio device
if it initialized it:

```csharp
SoundSystem.Instance.UnloadAssets();
Raylib.CloseWindow();
```