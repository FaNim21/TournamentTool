using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ObsWebSocket.Core.Protocol.Common;
using TournamentTool.Domain.Entities;
using TournamentTool.Domain.Enums;
using TournamentTool.Domain.Obs;
using TournamentTool.Services.Logging;
using TournamentTool.Services.Obs.Binding;

namespace TournamentTool.Presentation.Obs.Entities;

public interface IScene
{
    string SceneName { get; }
    string SceneUuid { get; }

    bool IsReadonly { get; }

    bool ExistInItems<T>(Func<T, bool> condition) where T : SceneItem;
    T? GetItem<T>(Func<T, bool> condition) where T : SceneItem;

    void RegisterTarget(BindingKey key, IBindingTarget target);
    void UnregisterTarget(BindingKey key, IBindingTarget target);
    void PublishAll<T>(string SourceName) where T : BindingKey;
}

public class Scene : IScene
{
    private readonly ISceneManager _sceneManager;
    private readonly ILoggingService _logger;
    private readonly ObsConfiguration _obsConfig;
    private readonly IServiceProvider _serviceProvider;
    private readonly Lock _lock = new();
    
    private IBindingEngine _bindingEngine => _serviceProvider.GetRequiredService<IBindingEngine>();
    
    protected SceneType Type { get; set; }

    public List<SceneItem> SceneItems { get; set; } = [];

    public string SceneName { get; private set; } = string.Empty;
    public string SceneUuid { get; private set; } = string.Empty;

    public float BaseWidth { get; set; }

    public bool IsReadonly { get; init; }

    public event EventHandler<SceneItem>? ItemAdded;
    public event EventHandler<SceneItem>? ItemRemoved;
    public event EventHandler? ItemsCleared;
    public event EventHandler<Scene>? SceneRecreated;


    public Scene(ISceneManager sceneManager, ILoggingService logger, ObsConfiguration obsConfig, IServiceProvider serviceProvider, SceneType type)
    {
        _sceneManager = sceneManager;
        _logger = logger;
        _obsConfig = obsConfig;
        _serviceProvider = serviceProvider;

        Type = type;
    }
    
    public Scene Clone()
    {
        Scene clonedScene = new(_sceneManager, _logger, _obsConfig, _serviceProvider, Type)
        {
            SceneName = SceneName,
            SceneUuid = SceneUuid,
            BaseWidth = BaseWidth,
            IsReadonly = true
        };

        List<SceneItem> clonedSceneItems = [];
        foreach (SceneItem sceneItem in SceneItems)
        {
            SceneItem? clonedItem = sceneItem.Clone(clonedScene);
            if (clonedItem is null) continue;

            clonedSceneItems.Add(clonedItem);
        }
        
        clonedScene.SceneItems = clonedSceneItems;
        return clonedScene;
    }
    
    public void Swap(Scene other)
    {
        List<SceneItem> povs = other.SceneItems;
        float baseWidth = other.BaseWidth;
        string sceneName = other.SceneName;
        string sceneUuid = other.SceneUuid;

        other.SceneName = SceneName;
        other.SceneUuid = SceneUuid;
        other.SceneItems = SceneItems;
        other.BaseWidth = BaseWidth;

        SceneName = sceneName;
        SceneUuid = sceneUuid;
        SceneItems = povs;
        BaseWidth = baseWidth;
        
        SceneRecreated?.Invoke(null, this);
        other.SceneRecreated?.Invoke(null, other);
    }

    public async Task SetSceneItemsAsync(string sceneName, string sceneUuid, bool force = false)
    {
        if (string.IsNullOrEmpty(sceneName) && string.IsNullOrEmpty(sceneUuid)) return;
        if (sceneName.Equals(SceneName) && sceneUuid.Equals(SceneUuid) && !force) return;

        SceneName = sceneName;
        SceneUuid = sceneUuid;
        
        foreach (var sceneItem in SceneItems)
        {
            sceneItem.OnDestroy();
        }
        
        List<(SceneItemStub, SceneItemStub?)> items = await _sceneManager.GetSceneItemsAsync(sceneName, sceneUuid);
        List<SceneItem> createdSceneItems = [];
        
        for (int i = items.Count - 1; i >= 0; i--)
        {
            (SceneItemStub item, SceneItemStub? group) = items[i];
            
            SceneItem? sceneItem = CreateSceneItem(item, group);
            if (sceneItem == null) continue;
            
            createdSceneItems.Add(sceneItem);
        }
        
        lock (_lock)
        {
            SceneItems.Clear();
            
            foreach (var item in createdSceneItems)
            {
                SceneItems.Add(item);
            }
            
            SceneRecreated?.Invoke(this, this);
        }
        
        if (!IsReadonly)
        {
            foreach (var item in createdSceneItems)
            {
                await item.LoadAsync();
            }
        }
    }

    public async Task RefreshAsync() => await SetSceneItemsAsync(SceneName, SceneUuid, true);
    public void Update(SceneItemStub item, SceneItemStub? group)
    {
        foreach (var sceneItem in SceneItems)
        {
            if (!sceneItem.SourceUUID.Equals(item.SourceUuid)) continue;
            
            sceneItem.Update(item, group);
        }
    }
    
    public async Task RefreshItems() 
    {
        for (int i = 0; i < SceneItems.Count; i++)
        {
            await SceneItems[i].RefreshAsync();
        }
    }

    private SceneItem? CreateSceneItem(SceneItemStub item, SceneItemStub? group = null)
    {
        if (item.SceneItemTransform == null) return null;

        _obsConfig.SceneItemConfigs.TryGetValue(item.SourceUuid ?? string.Empty, out SceneItemConfiguration? config);
        SetCustomInputKind(item, config);
        
        string inputKindText = item.ExtensionData?[nameof(ExtensionDataType.inputKind)].ToString() ?? string.Empty;
        if (string.IsNullOrEmpty(inputKindText)) return null;
        
        InputKind inputKind = Enum.TryParse<InputKind>(inputKindText, out var kind) ? kind : InputKind.unsupported;
        if (inputKind == InputKind.unsupported) return null;

        SceneItem? sceneItem = SceneItem.Create(inputKind, _sceneManager, _logger, Type);
        if (sceneItem == null) return null;

        sceneItem.Initialize(this, item, group, config);

        return sceneItem;
    }
    public async Task AddSceneItemAsync(SceneItemStub item, SceneItemStub? group = null)
    {
        SceneItem? sceneItem = CreateSceneItem(item, group);
        if (sceneItem == null) return;

        await sceneItem.LoadAsync();
        
        lock (_lock)
        {
            SceneItems.Add(sceneItem);
            ItemAdded?.Invoke(this, sceneItem);
        }
    }
    
    public void RemoveSceneItem(string? sourceUuid)
    {
        if (string.IsNullOrEmpty(sourceUuid)) return;

        for (int i = SceneItems.Count - 1; i >= 0; i--)
        {
            SceneItem item = SceneItems[i];
            if (!item.SourceUUID.Equals(sourceUuid)) continue;

            if (item is GroupItem)
            {
                RemoveItemsFromGroup(item.SourceName);
            }

            RemoveSceneItem(item);
            break;
        }
    }
    public void RemoveSceneItem(SceneItem item)
    {
        lock (_lock)
        {
            item.OnDestroy();
            SceneItems.Remove(item);
            ItemRemoved?.Invoke(this, item);
        }
    }
    public void ClearSceneItems()
    {
        foreach (SceneItem item in SceneItems)
        {
            item.OnDestroy();
        }

        lock (_lock)
        {
            SceneItems.Clear();
        }
        
        ItemsCleared?.Invoke(this, EventArgs.Empty);
    }

    private void RemoveItemsFromGroup(string groupName)
    {
        for (int i = SceneItems.Count - 1; i >= 0; i--)
        {
            SceneItem item = SceneItems[i];
            if (!item.GroupName.Equals(groupName)) continue;

            RemoveSceneItem(item);
        }
    }

    public void SetBaseWidth(float baseWidth) => BaseWidth = baseWidth;

    public bool ExistInItems<T>(Func<T, bool> condition) where T : SceneItem => SceneItems.OfType<T>().Any(condition);
    public T? GetItem<T>(Func<T, bool> condition) where T : SceneItem => SceneItems.OfType<T>().FirstOrDefault(condition);

    private static void SetCustomInputKind(SceneItemStub sceneItem, SceneItemConfiguration? configuration)
    {
        if (configuration == null) return;
        if (sceneItem.ExtensionData == null || string.IsNullOrEmpty(sceneItem.SourceUuid)) return;

        sceneItem.ExtensionData[nameof(ExtensionDataType.inputKind)] = JsonSerializer.SerializeToElement(configuration.InputKind.ToString());
    }
    
    public void RegisterTarget(BindingKey key, IBindingTarget target) => _bindingEngine.RegisterTarget(key, target);
    public void UnregisterTarget(BindingKey key, IBindingTarget target) => _bindingEngine.RemoveTarget(key, target);
    public void PublishAll<T>(string SourceName) where T : BindingKey
    {
        //Fajnie bylo by dac update na source name? jako optymalizacja, to samo w Clear
        _bindingEngine.PublishAll<T>();
    }

    public void Clear()
    {
        SceneName = string.Empty;
        SceneUuid = string.Empty;
        
        ClearSceneItems();
    }
}