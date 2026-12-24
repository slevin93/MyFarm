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
    public bool FlipHorizontally { get; set; }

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

    public void Draw(Vector2 position, Color tint)
    {
        var sourceRectangle = CurrentSourceRectangle;
        if (FlipHorizontally)
            sourceRectangle.Width = -sourceRectangle.Width;

        Raylib.DrawTextureRec(Texture, sourceRectangle, position, tint);
    }
}
