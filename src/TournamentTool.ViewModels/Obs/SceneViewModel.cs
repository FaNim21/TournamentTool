using System.Collections.ObjectModel;
using System.Windows.Input;
using TournamentTool.Core.Common;
using TournamentTool.Core.Interfaces;
using TournamentTool.Domain.Enums;
using TournamentTool.Domain.Obs;
using TournamentTool.Presentation.Obs.Entities;
using TournamentTool.Services.Logging;
using TournamentTool.ViewModels.Commands;
using TournamentTool.ViewModels.Commands.Controller;
using TournamentTool.ViewModels.Obs.Items;

namespace TournamentTool.ViewModels.Obs;

public enum SceneRefreshState
{
    All,
    AddedSceneItem,
    RemovedSceneItem
}

public sealed class SceneRefreshEventArgs : EventArgs
{
    public SceneRefreshState RefreshState { get; }
    public SceneItemViewModel? ModifiedSceneItem { get; } = null;

    public SceneRefreshEventArgs(SceneRefreshState refreshState)
    {
        RefreshState = refreshState;
    }

    public SceneRefreshEventArgs(SceneRefreshState refreshState, SceneItemViewModel modifiedSceneItem) : this(refreshState)
    {
        ModifiedSceneItem = modifiedSceneItem;
    }
}

public class SceneViewModel : BaseViewModel
{
    private const float _studioFactor = 2.05f;

    private readonly Scene _scene;
    private readonly Lock _lock = new();
    protected SceneType Type { get; set; }

    public IScenePovInteractable? Interactable { get; }
    protected ILoggingService Logger { get; }

    public event EventHandler<SceneRefreshEventArgs>? SceneRefreshed;

    private bool InEditMode { get; }

    public ObservableCollection<SceneItemViewModel> SceneItems
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();
        }
    } = [];

    public string SceneName => _scene.SceneName;
    public string SceneUuid => _scene.SceneUuid;

    public float CanvasWidth
    {
        get;
        private set => SetField(ref field, value);
    }
    public float CanvasHeight
    {
        get;
        private set => SetField(ref field, value);
    }

    public float ProportionsRatio => _scene.BaseWidth / CanvasWidth;

    public bool StudioModeEnabled
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    }

    public ICommand ClearPOVCommand { get; }
    public ICommand RefreshPOVCommand { get; }
    public ICommand ShowInfoWindowCommand { get; }


    public static SceneViewModel Empty()
        => new(null!, SceneType.Main, false, null, null!, null!, null!);
    public SceneViewModel(Scene scene, SceneType type, bool inEditMode, IScenePovInteractable? interactable, IWindowService windowService,
        ILoggingService logger, IDispatcherService dispatcher) : base(dispatcher)
    {
        _scene = scene;
        Interactable = interactable;
        Logger = logger;
        InEditMode = inEditMode;

        Type = type;

        ClearPOVCommand = new RelayCommand<PointOfViewViewModel>(pov => { pov!.Clear(true); });
        RefreshPOVCommand = new RelayCommand<PointOfViewViewModel>(pov => { pov.RefreshCommand.Execute(null); });
        ShowInfoWindowCommand = new ShowPOVInfoWindowCommand(windowService, this, dispatcher);
    }
    public override void OnEnable(object? parameter)
    {
        _scene.ItemAdded += OnItemAdded;
        _scene.ItemRemoved += OnItemRemoved;
        _scene.ItemsCleared += OnItemsCleared;
        _scene.SceneRecreated += OnSceneRecreated;

        Refresh();
    }
    public override bool OnDisable()
    {
        _scene.ItemAdded -= OnItemAdded;
        _scene.ItemRemoved -= OnItemRemoved;
        _scene.ItemsCleared -= OnItemsCleared;
        _scene.SceneRecreated -= OnSceneRecreated;

        return base.OnDisable();
    }

    private void OnSceneRecreated(object? sender, Scene scene) => Refresh();
    private void OnItemsCleared(object? sender, EventArgs e) => Dispatcher.Invoke(SceneItems.Clear);
    private void OnItemAdded(object? sender, SceneItem item) => AddSceneItemAsync(item);
    private void OnItemRemoved(object? sender, SceneItem item) => RemoveSceneItem(item);

    public void SetStudioMode(bool option)
    {
        if (option && !StudioModeEnabled)
        {
            CanvasWidth /= _studioFactor;
            CanvasHeight /= _studioFactor;
        }
        else if (!option && StudioModeEnabled)
        {
            CanvasWidth *= _studioFactor;
            CanvasHeight *= _studioFactor;
        }

        StudioModeEnabled = option;

        UpdateItemsProportions();
    }

    public void SetSceneItems(string sceneName, string sceneUuid, bool force = false)
    {
        if (string.IsNullOrEmpty(sceneName) && string.IsNullOrEmpty(sceneUuid)) return;
        if (SceneName.Equals(sceneName) && SceneUuid.Equals(sceneUuid) && !force) return;

        if (!SceneName.Equals(sceneName) || force)
        {
            OnPropertyChanged(nameof(SceneName));
        }

        if (!SceneUuid.Equals(sceneUuid) || force)
        {
            OnPropertyChanged(nameof(SceneUuid));
        }

        foreach (var sceneItem in SceneItems)
        {
            sceneItem.OnDestroy();
        }

        List<SceneItemViewModel> createdSceneItems = [];

        for (int i = 0; i < _scene.SceneItems.Count; i++)
        {
            SceneItem currentSceneItemData = _scene.SceneItems[i];
            SceneItemViewModel? sceneItem = CreateSceneItem(currentSceneItemData);
            if (sceneItem == null) continue;

            createdSceneItems.Add(sceneItem);
        }

        Dispatcher.Invoke(delegate
        {
            lock (_lock)
            {
                SceneItems.Clear();
                foreach (var item in createdSceneItems)
                {
                    SceneItems.Add(item);
                }
            }
        }, CustomDispatcherPriority.Background);
    }

    public async Task NewSceneAsync(string sceneName, string sceneUuid, bool force = false)
    {
        if (SceneUuid.Equals(sceneUuid) && !force) return;

        await _scene.SetSceneItemsAsync(sceneName, sceneUuid, force);
    }

    public void Refresh()
    {
        SetSceneItems(SceneName!, SceneUuid, true);
        SceneRefreshed?.Invoke(this, new SceneRefreshEventArgs(SceneRefreshState.All));
    }
    public async Task RefreshItems()
    {
        for (int i = 0; i < SceneItems.Count; i++)
        {
            await SceneItems[i].RefreshAsync();
        }
    }

    private SceneItemViewModel? CreateSceneItem(SceneItem item)
    {
        SceneItemViewModel? sceneItem = item switch
        {
            PointOfView pov => new PointOfViewViewModel(pov, Dispatcher, Logger),
            BrowserItem browser => new BrowserItemViewModel(browser, Dispatcher, Logger),
            TextItem text => new TextItemViewModel(text, Dispatcher, Logger),
            GroupItem group => new GroupItemViewModel(group, Dispatcher, Logger),
            _ => null
        };

        if (sceneItem == null) return null;

        bool isDisplayed = !(!InEditMode && sceneItem.InputKind != InputKind.tt_point_of_view);

        sceneItem.Initialize(InEditMode, isDisplayed);
        sceneItem.Transform.UpdateProportions(ProportionsRatio);

        return sceneItem;
    }
    public void AddSceneItemAsync(SceneItem item)
    {
        SceneItemViewModel? sceneItem = CreateSceneItem(item);
        if (sceneItem == null) return;

        Dispatcher.Invoke(delegate
        {
            lock (_lock)
            {
                SceneItems.Add(sceneItem);
            }
        });

        SceneRefreshed?.Invoke(this, new SceneRefreshEventArgs(SceneRefreshState.AddedSceneItem, sceneItem));
    }

    public void RemoveSceneItem(SceneItem itemData)
    {
        for (var index = SceneItems.Count - 1; index >= 0; index--)
        {
            SceneItemViewModel sceneItemViewModel = SceneItems[index];
            if (!sceneItemViewModel.SceneItem.Equals(itemData)) continue;

            RemoveSceneItem(sceneItemViewModel);
            SceneRefreshed?.Invoke(this, new SceneRefreshEventArgs(SceneRefreshState.RemovedSceneItem, sceneItemViewModel));
            break;
        }
    }
    public void RemoveSceneItem(SceneItemViewModel item)
    {
        Dispatcher.BeginInvoke(() =>
        {
            lock (_lock)
            {
                item.OnDestroy();
                SceneItems.Remove(item);
            }
        });
    }

    public void ClearSceneItems()
    {
        foreach (SceneItemViewModel item in SceneItems)
        {
            item.OnDestroy();
        }

        Dispatcher.Invoke(SceneItems.Clear);
        SceneRefreshed?.Invoke(this, new SceneRefreshEventArgs(SceneRefreshState.All));
    }

    public bool ExistInItems<T>(Func<T, bool> condition) where T : SceneItemViewModel
        => SceneItems.OfType<T>().Any(condition);
    public T? GetItem<T>(Func<T, bool> condition) where T : SceneItemViewModel
        => SceneItems.OfType<T>().FirstOrDefault(condition);

    public void ChangeSceneSize(float newWidth, float newHeight)
    {
        if (StudioModeEnabled)
        {
            CanvasWidth = newWidth / _studioFactor;
            CanvasHeight = newHeight / _studioFactor;
        }
        else
        {
            CanvasWidth = newWidth;
            CanvasHeight = newHeight;
        }

        UpdateItemsProportions();
    }

    public void UpdateItemsProportions()
    {
        for (int i = 0; i < SceneItems.Count; i++)
        {
            var pov = SceneItems[i];
            pov.Transform.UpdateProportions(ProportionsRatio);
        }
    }
}