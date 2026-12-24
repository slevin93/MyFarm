# MyFarm

## Run the game

From the repository root, run:

```sh
dotnet run --project MyFarm.App/MyFarm.App.csproj
```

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

## Add and play an animation

An animation reads a horizontal row of equally sized frames from a texture.
Its starting position is in texture pixels, `frameCount` is the number of
frames to play, and `framesPerSecond` controls playback speed. It loops back to
the first frame automatically.

For example, the bundled idle sheet has nine 96×64 frames:

```csharp
var idleTexture = Raylib.LoadTexture(
    Path.Combine(AppContext.BaseDirectory, "Assets", "Characters", "Human",
        "IDLE", "base_idle_strip9.png"));

var idleAnimation = new Animation(
    "Idle",
    idleTexture,
    Vector2.Zero, // first frame's top-left corner in the texture
    96,            // frame width
    64,            // frame height
    9,             // frame count
    9f);           // frames per second

var player = new Entity("Player", new Vector2(100, 100), new Vector2(96, 64))
{
    Material = { Color = Color.White },
    CurrentAnimation = idleAnimation
};

player.Animations.Add(idleAnimation);
EntitySystem.Instance.AddEntity(player);
```

`CurrentAnimation` is the animation the entity is playing. Add other animations
to the same entity, then assign one when the game state changes:

```csharp
var attackTexture = Raylib.LoadTexture(
    Path.Combine(AppContext.BaseDirectory, "Assets", "Characters", "Human",
        "ATTACK", "base_attack_strip10.png"));

var attackAnimation = new Animation(
    "Attack", attackTexture, Vector2.Zero, 96, 64, 10, 12f);
player.Animations.Add(attackAnimation);

// When an attack starts:
player.CurrentAnimation = attackAnimation;
```

When the attack is finished, switch back to idle:

```csharp
player.CurrentAnimation = idleAnimation;
```

Only the current animation advances during `EntitySystem.Update(deltaTime)`.
Changing back to an animation resumes its previous frame. The entity's
`Update` method handles animation updates, so pass `Raylib.GetFrameTime()` to
the entity system every frame.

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
Raylib.UnloadTexture(attackTexture);
```

Animated entities draw at the frame's texture size. `Entity.Size` is used for
plain rectangle entities; it does not scale an animation.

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