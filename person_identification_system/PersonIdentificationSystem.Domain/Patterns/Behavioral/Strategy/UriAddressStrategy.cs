using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.Strategy;

/// <summary>What a camera reached through a URL shares: a scheme, a host, and a label without the password.</summary>
public abstract class UriAddressStrategy : ICameraAddressStrategy
{
    public abstract CameraKind Kind { get; }

    protected abstract string[] Schemes { get; }

    public string Normalize(string address)
    {
        var text = address.Trim();
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || !Schemes.Contains(uri.Scheme)
            || string.IsNullOrEmpty(uri.Host))
        {
            throw new DomainException($"The address must be a URL that starts with {string.Join(" or ", Schemes.Select(s => s + "://"))}.");
        }

        return text;
    }

    public string Label(string address)
    {
        var uri = new Uri(address);

        // Authority has no user name or password, and the query (often a token) is left out.
        return $"{uri.Scheme}://{uri.Authority}{uri.AbsolutePath}";
    }
}
