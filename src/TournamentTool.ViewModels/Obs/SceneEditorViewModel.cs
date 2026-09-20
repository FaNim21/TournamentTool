using ObsWebSocket.Core.Protocol.Common;
using TournamentTool.Core.Interfaces;
using TournamentTool.Domain.Entities;
using TournamentTool.Presentation.Obs;
using TournamentTool.Presentation.Obs.Entities;
using TournamentTool.Services.Logging;
using TournamentTool.Services.Obs;

namespace TournamentTool.ViewModels.Obs;

public class SceneEditorViewModel : SceneCanvasViewModel
{
    private readonly ISceneManager _sceneManager;
    private readonly AppCache _appCache;
    
    protected override bool InEditMode => true;
    
    private Scene _editableMainScene;
    private Scene _editablePreviewScene;

    public SceneEditorViewModel(IObsController obs, ILoggingService logger, IDispatcherService dispatcher, IWindowService windowService,
        ISceneManager sceneManager, AppCache appCache) : base(obs, logger, dispatcher, sceneManager)
    {
        _sceneManager = sceneManager;
        _appCache = appCache;
        
        _editableMainScene = sceneManager.MainScene.Clone();
        _editablePreviewScene = sceneManager.PreviewScene.Clone();

        _sceneManager.AddAdditionalScene(_editableMainScene);
        _sceneManager.AddAdditionalScene(_editablePreviewScene);
        
        Setup(_editableMainScene, _editablePreviewScene, null, windowService);
    }
    public override bool OnDisable()
    {
        _sceneManager.RemoveAdditionalScene(_editableMainScene);
        _sceneManager.RemoveAdditionalScene(_editablePreviewScene);
        
        return base.OnDisable();
    }

    public async Task UpdateScenes(string sourceUuid)
    {
        IReadOnlyCollection<(SceneItemStub item, SceneItemStub? group)> sceneItems = await SceneManager.GetSceneItemsAsync(_editableMainScene.SceneName, _editableMainScene.SceneUuid);

        SceneItemStub? sceneItem = null;
        SceneItemStub? groupItem = null;
        foreach ((SceneItemStub item, SceneItemStub? group) in sceneItems)
        {
            if (string.IsNullOrEmpty(item.SourceUuid)) continue;
            if (!item.SourceUuid.Equals(sourceUuid)) continue;
            
            sceneItem = item;
            groupItem = group;
            break;
        }
        
        if (sceneItem is null) return;
        
        _editableMainScene.Update(sceneItem, groupItem);

        SceneItem? foundItem = SceneManager.MainScene.GetItem<SceneItem>(item => item.SourceUUID.Equals(sourceUuid));
        if (foundItem is { })
        {
            SceneManager.MainScene.Update(sceneItem, groupItem);
        }
        else
        {
            foundItem ??= SceneManager.PreviewScene.GetItem<SceneItem>(item => item.SourceUUID.Equals(sourceUuid));
            if (foundItem is { })
            {
                SceneManager.PreviewScene.Update(sceneItem, groupItem);
            }
        }
    }
}