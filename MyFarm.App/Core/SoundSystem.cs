using Raylib_cs;

namespace MyFarm.App.Core;

public sealed class SoundAsset
{
    internal SoundAsset(string name, string category, string playlist, Raylib_cs.Sound sound)
    {
        Name = name;
        Category = category;
        Playlist = playlist;
        Sound = sound;
    }

    public string Name { get; }
    public string Category { get; }
    public string Playlist { get; }
    internal Raylib_cs.Sound Sound { get; }
}

public sealed class SoundSystem : IDisposable
{
    private static SoundSystem? _instance;
    private readonly Dictionary<(string Category, string Name), SoundAsset> _sounds = [];
    private readonly Dictionary<(string Category, string Playlist), List<SoundAsset>> _playlists = [];
    private bool _ownsAudioDevice;
    private bool _loaded;

    private SoundSystem() { }

    public static SoundSystem Instance => _instance ??= new SoundSystem();

    public IReadOnlyCollection<SoundAsset> Sounds => _sounds.Values;

    public void LoadAssets(string soundDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(soundDirectory);

        if (_loaded)
        {
            throw new InvalidOperationException("Sound assets have already been loaded.");
        }

        if (!Directory.Exists(soundDirectory))
        {
            throw new DirectoryNotFoundException($"Sound asset directory was not found: {soundDirectory}");
        }

        if (!Raylib.IsAudioDeviceReady())
        {
            Raylib.InitAudioDevice();
            if (!Raylib.IsAudioDeviceReady())
            {
                throw new InvalidOperationException("Raylib could not initialize the audio device.");
            }

            _ownsAudioDevice = true;
        }

        var loadedSounds = new List<SoundAsset>();
        try
        {
            foreach (var path in Directory.EnumerateFiles(soundDirectory, "*.ogg", SearchOption.AllDirectories)
                         .Order(StringComparer.Ordinal))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                var relativeDirectory = Path.GetRelativePath(soundDirectory, Path.GetDirectoryName(path)!);
                var category = relativeDirectory == "."
                    ? string.Empty
                    : relativeDirectory.Replace(Path.DirectorySeparatorChar, '/')
                        .Replace(Path.AltDirectorySeparatorChar, '/');
                var playlist = System.Text.RegularExpressions.Regex.Replace(name, @"_\d+$", "");
                var sound = new SoundAsset(name, category, playlist, Raylib.LoadSound(path));
                loadedSounds.Add(sound);
            }

            if (loadedSounds.Count == 0)
            {
                throw new InvalidOperationException($"No OGG sound assets were found in: {soundDirectory}");
            }

            foreach (var sound in loadedSounds)
            {
                _sounds.Add((sound.Category, sound.Name), sound);
                var playlistKey = (sound.Category, sound.Playlist);
                if (!_playlists.TryGetValue(playlistKey, out var playlist))
                {
                    playlist = [];
                    _playlists.Add(playlistKey, playlist);
                }

                playlist.Add(sound);
            }

            _loaded = true;
        }
        catch
        {
            foreach (var sound in loadedSounds)
            {
                Raylib.UnloadSound(sound.Sound);
            }

            _sounds.Clear();
            _playlists.Clear();
            if (_ownsAudioDevice)
            {
                Raylib.CloseAudioDevice();
                _ownsAudioDevice = false;
            }

            throw;
        }
    }

    public void Play(string category, string name)
    {
        EnsureLoaded();
        if (!_sounds.TryGetValue((category, name), out var sound))
        {
            throw new KeyNotFoundException($"Sound '{name}' was not found in category '{category}'.");
        }

        Raylib.PlaySound(sound.Sound);
    }

    public void PlayPlaylist(string category, string playlist)
    {
        EnsureLoaded();
        if (!_playlists.TryGetValue((category, playlist), out var sounds))
        {
            throw new KeyNotFoundException(
                $"Sound playlist '{playlist}' was not found in category '{category}'.");
        }

        Raylib.PlaySound(sounds[Random.Shared.Next(sounds.Count)].Sound);
    }

    public void UnloadAssets()
    {
        if (!_loaded)
        {
            return;
        }

        List<Exception>? errors = null;
        foreach (var sound in _sounds.Values)
        {
            try
            {
                Raylib.StopSound(sound.Sound);
            }
            catch (Exception exception)
            {
                errors ??= [];
                errors.Add(exception);
            }

            try
            {
                Raylib.UnloadSound(sound.Sound);
            }
            catch (Exception exception)
            {
                errors ??= [];
                errors.Add(exception);
            }
        }

        _sounds.Clear();
        _playlists.Clear();
        _loaded = false;

        if (_ownsAudioDevice)
        {
            try
            {
                Raylib.CloseAudioDevice();
            }
            catch (Exception exception)
            {
                errors ??= [];
                errors.Add(exception);
            }

            _ownsAudioDevice = false;
        }

        if (errors is not null)
        {
            throw new AggregateException("One or more sounds failed to unload.", errors);
        }
    }

    public void Dispose() => UnloadAssets();

    private void EnsureLoaded()
    {
        if (!_loaded)
        {
            throw new InvalidOperationException("Load sound assets before playing sounds.");
        }
    }
}
