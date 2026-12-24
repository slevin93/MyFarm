using System.Numerics;
using Raylib_cs;

namespace MyFarm.App.Core;

public class Animation
{
    private double _frameProgress;

    public string Name { get; }
    public Texture2D Texture { get; }
    public Vector2 StartPosition { get; }
    public int FrameWidth { get; }
    public int FrameHeight { get; }
    public int FrameCount { get; }
    public float FramesPerSecond { get; }
    public int CurrentFrame { get; private set; }

    public Rectangle CurrentSourceRectangle => new(
        StartPosition.X + CurrentFrame * FrameWidth,
        StartPosition.Y,
        FrameWidth,
        FrameHeight);

    public Animation(
        string name,
        Texture2D texture,
        Vector2 startPosition,
        int frameWidth,
        int frameHeight,
        int frameCount,
        float framesPerSecond)
    {
        if (texture.Width <= 0 || texture.Height <= 0)
        {
            throw new ArgumentException("Texture must have a valid size.", nameof(texture));
        }

        if (!float.IsFinite(startPosition.X) || !float.IsFinite(startPosition.Y) ||
            startPosition.X < 0 || startPosition.Y < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(startPosition));
        }

        if (frameWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(frameWidth));
        }

        if (frameHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(frameHeight));
        }

        if (frameCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(frameCount));
        }

        if (!float.IsFinite(framesPerSecond) || framesPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(framesPerSecond));
        }

        if (startPosition.X + (double)frameWidth * frameCount > texture.Width ||
            startPosition.Y + frameHeight > texture.Height)
        {
            throw new ArgumentException("Animation frames must fit within the texture.", nameof(frameCount));
        }

        Name = name;
        Texture = texture;
        StartPosition = startPosition;
        FrameWidth = frameWidth;
        FrameHeight = frameHeight;
        FrameCount = frameCount;
        FramesPerSecond = framesPerSecond;
    }

    public void Update(float deltaTime)
    {
        if (!float.IsFinite(deltaTime) || deltaTime < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime));
        }

        var frameProgress = _frameProgress + deltaTime * (double)FramesPerSecond;
        var framesToAdvance = Math.Floor(frameProgress);

        CurrentFrame = (int)((CurrentFrame + (long)(framesToAdvance % FrameCount)) % FrameCount);
        _frameProgress = frameProgress - framesToAdvance;
    }

    public void Draw(Vector2 position, Color tint, bool flipHorizontally)
    {
        var sourceRectangle = CurrentSourceRectangle;
        if (flipHorizontally)
            sourceRectangle.Width = -sourceRectangle.Width;

        Raylib.DrawTextureRec(Texture, sourceRectangle, position, tint);
    }
}

public class AnimationController
{
    private readonly Dictionary<string, Animation> _animations = new(StringComparer.Ordinal);
    private Animation? _currentAnimation;
    private bool _flipHorizontally;

    public Animation? CurrentAnimation => _currentAnimation;

    public void AddAnimation(Animation animation)
    {
        ArgumentNullException.ThrowIfNull(animation);
        if (!_animations.TryAdd(animation.Name, animation))
            throw new ArgumentException($"An animation named '{animation.Name}' is already registered.", nameof(animation));
    }

    public void Play(string name)
    {
        if (!_animations.TryGetValue(name, out var animation))
            throw new KeyNotFoundException($"No animation named '{name}' is registered.");

        _currentAnimation = animation;
    }

    public void SetHorizontalDirection(float direction)
    {
        if (!float.IsFinite(direction))
            throw new ArgumentOutOfRangeException(nameof(direction));

        if (direction != 0)
            _flipHorizontally = direction < 0;
    }

    public void Update(float deltaTime)
    {
        _currentAnimation?.Update(deltaTime);
    }

    public void Draw(Vector2 position, Color tint)
    {
        _currentAnimation?.Draw(position, tint, _flipHorizontally);
    }
}
