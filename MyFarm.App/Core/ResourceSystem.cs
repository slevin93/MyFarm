namespace MyFarm.App.Core;

public sealed class ResourceSystem : IDisposable
{
    private readonly List<IDisposable> _resources = [];
    private bool _disposed;

    public T Register<T>(T resource) where T : IDisposable
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(resource);

        if (_resources.Contains(resource, ReferenceEqualityComparer.Instance))
        {
            throw new ArgumentException("The resource is already registered.", nameof(resource));
        }

        _resources.Add(resource);
        return resource;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        List<Exception>? errors = null;

        for (var i = _resources.Count - 1; i >= 0; i--)
        {
            try
            {
                _resources[i].Dispose();
            }
            catch (Exception exception)
            {
                errors ??= [];
                errors.Add(exception);
            }
        }

        _resources.Clear();

        if (errors is not null)
        {
            throw new AggregateException("One or more resources failed to unload.", errors);
        }
    }
}
