namespace GitExtensions.Extensibility.Plugins;

/// <summary>
///  Define that the plugin provides features (clone, ...) related to an online git hosting service.
///  A plugin implementing this interface **must** have the `Export` attribute declared this way:
///  [Export(typeof(IRepositoryHostPlugin))]
/// </summary>
/// <remarks>
///  The host builds the plugin's "View in" menu from <see cref="IGitPlugin.Name"/>, <see cref="IGitPlugin.Icon"/>,
///  <see cref="GetHostedRemotesForModule"/> and <see cref="IHostedRemote.GetBlameUrl"/>.
/// </remarks>
public interface IRepositoryHostPlugin : IGitPlugin
{
    IReadOnlyList<IHostedRepository> SearchForRepository(string search);
    IReadOnlyList<IHostedRepository> GetRepositoriesOfUser(string user);
    IHostedRepository GetRepository(string user, string repositoryName);

    IReadOnlyList<IHostedRepository> GetMyRepos();

    bool ConfigurationOk { get; }

    bool GitModuleIsRelevantToMe();
    IReadOnlyList<IHostedRemote> GetHostedRemotesForModule();
    string? OwnerLogin { get; }

    Task<string?> AddUpstreamRemoteAsync();
}
