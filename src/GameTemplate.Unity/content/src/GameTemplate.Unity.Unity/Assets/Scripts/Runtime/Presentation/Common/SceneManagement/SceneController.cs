using System.Threading;
using Cysharp.Threading.Tasks;

namespace GameTemplate.RootNamespace.Presentation.Common.SceneManagement;

public sealed class SceneController
{
    private readonly Transition.SceneController<SceneName, PopupName> _controller = new(SceneRepository.Load()!);

    public SceneName? CurrentScene => _controller.CurrentScene;

    public UniTask LoadAsync(SceneName next, CancellationToken cancellationToken = default) => _controller.LoadAsync(next, cancellationToken);

    public UniTask<IUniTaskAsyncDisposable> LoadAsync(PopupName popup, CancellationToken cancellationToken = default) => _controller.LoadAsync(popup, cancellationToken);

    public UniTask UnloadAllAsync(CancellationToken cancellationToken = default) => _controller.UnloadAllAsync(cancellationToken);

    public UniTask RestartAsync(bool forceImmediate, CancellationToken cancellationToken = default) => _controller.RestartAsync(forceImmediate, cancellationToken);
}