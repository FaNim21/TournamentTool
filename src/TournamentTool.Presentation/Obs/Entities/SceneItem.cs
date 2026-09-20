using ObsWebSocket.Core.Protocol.Common;
using TournamentTool.Domain.Entities;
using TournamentTool.Domain.Enums;
using TournamentTool.Domain.Obs;
using TournamentTool.Services.Logging;

namespace TournamentTool.Presentation.Obs.Entities;

public abstract class SceneItem : ISceneItem, IBindingTarget 
{
    protected ILoggingService Logger { get; }
    
    protected ISceneManager SceneManager { get; }
    protected IScene Scene { get; private set; } = null!;

    public Transform Transform { get; init; } = new();

    public BindingKey BindingKey { get; private set; } = BindingKey.CreateEmpty();

    public abstract string BaseItemType { get; }
    public InputKind InputKind { get; protected set; }

    public string GroupName { get; protected set; } = string.Empty;
    public string SourceName { get; protected set; } = string.Empty;
    public string SourceUUID { get; private set; } = string.Empty;
    
    public string LastAppliedValue { get; private set;} = string.Empty;

    protected Dictionary<string, object> Inputs { get; } = [];
    protected SceneItemStub _item = new();
    protected SceneItemStub? _group = null;

    
    protected SceneItem(ISceneManager sceneManager, ILoggingService logger)
    {
        SceneManager = sceneManager;
        Logger = logger;
    }
    public virtual void OnDestroy()
    {
        if (Scene.IsReadonly) return;
        
        Scene.UnregisterTarget(BindingKey, this);
    }
    
    public static SceneItem? Create(InputKind inputKind, ISceneManager sceneManager, ILoggingService logger, SceneType sceneType = SceneType.Main)
    {
        return inputKind switch
        {
            InputKind.tt_point_of_view => new PointOfView(sceneManager, logger, sceneType),
            InputKind.browser_source => new BrowserItem(sceneManager, logger),
            InputKind.text_gdiplus_v2 or InputKind.text_gdiplus_v3 => new TextItem(sceneManager, logger),
            InputKind.group_source => new GroupItem(sceneManager, logger),
            _ => null
        };
    }
    
    public abstract SceneItem? Clone(Scene scene);

    public virtual void Initialize(IScene scene, SceneItemStub item, SceneItemStub? group = null, SceneItemConfiguration? configuration = null)
    {
        Scene = scene;
        Update(item, group);
        
        string inputKindText = item.ExtensionData?[nameof(ExtensionDataType.inputKind)].ToString() ?? string.Empty;
        if (!string.IsNullOrEmpty(inputKindText))
        {
            InputKind inputKind = Enum.TryParse<InputKind>(inputKindText, out var kind) ? kind : InputKind.unsupported;
            InputKind = inputKind;
        }

        SetupConfiguration(configuration);

        if (Scene.IsReadonly) return;
        Scene.RegisterTarget(BindingKey, this);
    }
    
    public void Update(SceneItemStub item, SceneItemStub? group = null)
    {
        _item = item;
        _group = group;
        
        SourceName = _item.SourceName ?? string.Empty;
        SourceUUID = _item.SourceUuid ?? string.Empty;
        GroupName = _group != null ? _group.SourceName ?? string.Empty : string.Empty;
        
        Transform.Initialize(_item.SceneItemTransform!, _group?.SceneItemTransform);
    }

    public virtual Task LoadAsync() => Task.CompletedTask;
    public virtual void Update() => SceneManager.QueueUpdate(SourceUUID, Inputs);
    protected async Task ForceUpdateAsync() => await SceneManager.SetItemInputSettingsAsync(SourceUUID, Inputs);

    public virtual Task RefreshAsync() => Task.CompletedTask;

    public virtual void ApplyBindingValue(string value)
    {
        LastAppliedValue = value;
    }
    public virtual void Clear(bool fullClear = false) { }
    
    public void SetupConfiguration(SceneItemConfiguration? configuration)
    {
        if (string.IsNullOrEmpty(SourceUUID)) return;
        if (configuration == null) return;

        BindingKey = configuration.BindingKey;
        InputKind = configuration.InputKind;
    }
}