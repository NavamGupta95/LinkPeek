using LinkPeek.Core.Registration;
using Xunit;

namespace LinkPeek.Core.Tests;

public sealed class DefaultBrowserRegistrarTests
{
    private sealed class FakeRegistryStore : IRegistryStore
    {
        private readonly Dictionary<string, Dictionary<string, string>> _keys = new(StringComparer.OrdinalIgnoreCase);

        public void SetCurrentUserString(string subKeyPath, string? valueName, string value)
        {
            if (!_keys.TryGetValue(subKeyPath, out Dictionary<string, string>? values))
            {
                values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                _keys[subKeyPath] = values;
            }

            values[valueName ?? string.Empty] = value;
        }

        public void DeleteCurrentUserValue(string subKeyPath, string valueName)
        {
            if (_keys.TryGetValue(subKeyPath, out Dictionary<string, string>? values))
            {
                values.Remove(valueName);
            }
        }

        public void DeleteCurrentUserSubKeyTree(string subKeyPath)
        {
            string prefix = subKeyPath + @"\";
            List<string> toRemove = [];
            foreach (string key in _keys.Keys)
            {
                if (string.Equals(key, subKeyPath, StringComparison.OrdinalIgnoreCase) ||
                    key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    toRemove.Add(key);
                }
            }

            foreach (string key in toRemove)
            {
                _keys.Remove(key);
            }
        }

        public string? GetCurrentUserString(string subKeyPath, string? valueName)
        {
            if (_keys.TryGetValue(subKeyPath, out Dictionary<string, string>? values) &&
                values.TryGetValue(valueName ?? string.Empty, out string? value))
            {
                return value;
            }

            return null;
        }

        public int KeyCount => _keys.Count;
    }

    [Fact]
    public void RegisterAndUnregister_WritesAndRemovesExactHkcuEntries()
    {
        FakeRegistryStore store = new();
        DefaultBrowserRegistrar registrar = new(store);
        string exe = @"C:\Apps\LinkPeek\LinkPeek.exe";

        Assert.False(registrar.IsRegistered());

        registrar.Register(exe);

        Assert.True(registrar.IsRegistered());
        Assert.Equal("\"C:\\Apps\\LinkPeek\\LinkPeek.exe\" \"%1\"",
            store.GetCurrentUserString(@"Software\Classes\LinkPeekURL\shell\open\command", null));
        Assert.Equal("LinkPeekURL",
            store.GetCurrentUserString(@"Software\Clients\StartMenuInternet\LinkPeek\Capabilities\URLAssociations", "https"));
        Assert.Null(store.GetCurrentUserString(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice", "ProgId"));

        registrar.Unregister();

        Assert.False(registrar.IsRegistered());
        Assert.Null(store.GetCurrentUserString(@"Software\RegisteredApplications", "LinkPeek"));
        Assert.Null(store.GetCurrentUserString(@"Software\Classes\LinkPeekURL\shell\open\command", null));
        Assert.Null(store.GetCurrentUserString(@"Software\Clients\StartMenuInternet\LinkPeek\Capabilities\URLAssociations", "https"));
    }
}
