using System.Collections.ObjectModel;
using System.Windows.Input;
using TournamentTool.Core.Common;
using TournamentTool.Core.Interfaces;
using TournamentTool.Domain.Entities;
using TournamentTool.Domain.Interfaces;
using TournamentTool.Domain.Obs;
using TournamentTool.Services.Logging;
using TournamentTool.Services.Obs;
using TournamentTool.Services.Obs.Binding;
using TournamentTool.ViewModels.Commands;
using TournamentTool.ViewModels.Factories;
using TournamentTool.ViewModels.Obs;
using TournamentTool.ViewModels.Obs.Items;
using TournamentTool.ViewModels.UI;

namespace TournamentTool.ViewModels.Selectable;

public class SceneManagementViewModel : SelectableViewModel
{
    private readonly IBindingEngine _bindingEngine;
    private readonly IObsController _obs;
    private readonly IWindowService _windowService;
    private readonly ILoggingService _logger;
    private readonly ISettingsSaver _settingsSaver;

    public SceneEditorViewModel SceneEditor { get; private set; }

    public ReadOnlyObservableCollection<SceneDto> Scenes { get; private set; }
    public ObservableCollection<TreeItemViewModel<SceneItemViewModel>> TreeItems { get; } = [];

    private SceneDto? PreviousSelectedScene;
    public SceneDto? SelectedScene
    {
        get;
        set => SetField(ref field, value);
    }
    public TreeItemViewModel<SceneItemViewModel>? SelectedSceneItem
    {
        get;
        set
        {
            SceneItemContentAction(field, item => item.UnFocus());

            field = value;
            OnPropertyChanged();

            SceneItemContentAction(field, item => item.Focus());
        }
    }

    public Dimension SceneDimension
    {
        get;
        set
        {
            field = value;
            SceneEditor.ResizeScene(value);
        }
    } = new(-1, -1);
    public int SceneRefreshTrigger
    {
        get;
        set => SetField(ref field, value);
    } = 0;
    public int SceneItemsRefreshTrigger
    {
        get;
        set => SetField(ref field, value);
    } = 0;

    public ICommand EditSceneItemCommand { get; }
    public ICommand MassEditSceneItemsCommand { get; }

    public ICommand RefreshScenesCommand { get; }
    public ICommand RefreshSceneItemsCommand { get; }
    public ICommand ExpandGroupsCommand { get; }
    public ICommand ShrinkGroupsCommand { get; }

    private ObsConfiguration _obsConfig;
    private bool _isChangingScenes;
    private bool _forceSceneItemsRefresh;


    /// <summary>
    /// ViewModel nie moze byc glownym miejscem technicznej komunikacji, tylko rzeczywistym posrednikiem miedzy logika a UI
    /// Takze jak bedzie wygladac design komunikacji:
    /// - Trzeba uzywac uuid do przechwytywania danych o scene itemie w app cache
    ///
    /// Jak powinno byc rozbite UI (POWINNO BYC PROSTE I NIE OBCIAZAJACE W ZAWARTOSC Dla uzytkownika, czyli bez dodawania/usuwania elementow):
    /// - Ogolnie cale UI scene managementu powinno sie opierac o jak najwiecej potrzebnych kontrolek w celu obslugi OBS'a ze strony TT,
    /// - lista z itemami na scenie powinna byc filtrowana na typ i nazwe,
    /// - lista ze scenami,
    /// - lista z scene collection (jakos schowana poniewaz nie jest ciagle potrzebna)
    /// - panel do listy ze skryptami, czyli dodawanie/usuwanie/edycja
    ///     — w panelu jest opcja do podpięcia się pod istniejacy item?
    ///     — trzeba zdecydowac czy sie bedzie pisalo skrypt i wtedy w nim rejestrowalo custom zmienna, ktora wtedy byla by na przyklad taki drop down'em
    ///       w celu wyboru itemu? wtedy z poziomu skryptu ustala sie tym customowej zmiennej miedzy typem scene itemu (enum)
    ///     — zaprojektowac trzeba API LUA, czyli jakie eventy beda dostepne do przechwytywania, jak OnTextChanged dla textfielda,
    ///       czy OnSidePanelUpdate do przechwycenia informacji z bocznego panelu w celu aktualizacji scene itemu dla ktorego jest zrobiony skrypt
    ///
    /// INNE POMYSLY (Automatt):
    /// 1. tworzenie grupy pova za pomocą 1 przycisku w TT (presety defaultowe oraz własne, wybierasz który chcesz i bang wszystko się samo tworzy, rozmiary pozycje itp itd, grupuje się w obsie i miód malina)
    /// 2. wybierasz parę źródeł na Scene Configu, klikasz prawym i "add as a preset" i tworzy to nowy preset do rzeczy opisanych na górze
    /// </summary>
    public SceneManagementViewModel(IDispatcherService dispatcher, IBindingEngine bindingEngine, ISettingsProvider settingsProvider,
        ISceneControllerViewModelFactory sceneControllerFactory, IObsController obs, IWindowService windowService, ILoggingService logger,
        ISettingsSaver settingsSaver) : base(dispatcher)
    {
        _bindingEngine = bindingEngine;
        _obs = obs;
        _windowService = windowService;
        _logger = logger;
        _settingsSaver = settingsSaver;

        _obsConfig = settingsProvider.Get<ObsConfiguration>();

        SceneEditor = sceneControllerFactory.CreateEditor();
        Scenes = SceneEditor.Scenes;

        EditSceneItemCommand = new RelayCommand<SceneItemViewModel>(EditSceneItem);
        MassEditSceneItemsCommand = new RelayCommand<GroupItemViewModel>(MassEditSceneItems);

        SceneEditor.SelectedSceneChangedCommand = new AsyncRelayCommand(OnSelectedSceneChanged);

        RefreshScenesCommand = new AsyncRelayCommand(async () =>
        {
            SceneDto? currentChosen = SelectedScene;
            await SceneEditor.RefreshSceneListAsync();

            foreach (SceneDto scene in Scenes)
            {
                if (!scene.Equals(currentChosen)) continue;

                SelectedScene = scene;
            }
        });
        RefreshSceneItemsCommand = new RelayCommand(() =>
        {
            _forceSceneItemsRefresh = true;
            SceneEditor.SelectedSceneChangedCommand.Execute(CancellationToken.None);
            _forceSceneItemsRefresh = false;
        });

        ExpandGroupsCommand = new RelayCommand(() =>
        {
            foreach (TreeItemViewModel<SceneItemViewModel> treeItem in TreeItems) treeItem.IsExpanded = true;
        });
        ShrinkGroupsCommand = new RelayCommand(() =>
        {
            foreach (TreeItemViewModel<SceneItemViewModel> treeItem in TreeItems) treeItem.IsExpanded = false;
        });
    }

    public override void OnEnable(object? parameter)
    {
        SceneEditor.MainSceneViewModel.SceneRefreshed += OnMainSceneRefreshed;

        SceneEditor.OnEnable(null);

        if (string.IsNullOrEmpty(SceneEditor.MainSceneViewModel.SceneUuid)) return;

        SelectedScene = Scenes.FirstOrDefault(s => s.Uuid.Equals(SceneEditor.MainSceneViewModel.SceneUuid));
    }
    public override bool OnDisable()
    {
        SceneEditor.MainSceneViewModel.SceneRefreshed -= OnMainSceneRefreshed;

        SceneEditor.OnDisable();
        _settingsSaver.Save();

        return true;
    }

    private void EditSceneItem(SceneItemViewModel sceneItemViewModel)
    {
        SceneItemEditWindowViewModel viewModel = new(sceneItemViewModel, SceneEditor.MainSceneViewModel, _bindingEngine, _obsConfig, Dispatcher);
        _windowService.ShowCustomDialog(viewModel, OnEditSceneItemClosed, "SceneItemEditWindow");
    }
    private void MassEditSceneItems(GroupItemViewModel groupItem)
    {
        List<SceneItemViewModel> sceneItems = [];

        foreach (TreeItemViewModel<SceneItemViewModel> treeItem in TreeItems)
        {
            if (!ReferenceEquals(groupItem, treeItem.Content)) continue;

            foreach (TreeItemViewModel<SceneItemViewModel> subItem in treeItem.SubItems)
            {
                sceneItems.Add(subItem.Content);
            }
        }

        SceneItemEditWindowViewModel viewModel = new(sceneItems, SceneEditor.MainSceneViewModel, _bindingEngine, _obsConfig, Dispatcher);
        _windowService.ShowCustomDialog(viewModel, OnMassEditSceneItemsClosed, "SceneItemEditWindow");
    }

    private async void OnEditSceneItemClosed(SceneItemEditWindowViewModel editWindowViewModel)
    {
        try
        {
            string uuid = editWindowViewModel.SceneItemViewModel?.SourceUUID ?? string.Empty;
            if (string.IsNullOrEmpty(uuid)) return;

            BindingKey key = editWindowViewModel.GetBindingKey();
            SceneItemConfiguration editedConfig = new(editWindowViewModel.InputKind, key);
            _obsConfig.SceneItemConfigs[uuid] = editedConfig;

            await SceneEditor.UpdateScenesAsync(uuid);
            _bindingEngine.PublishAll();
        }
        catch (Exception ex)
        {
            _logger.Error(ex);
        }
    }
    private async void OnMassEditSceneItemsClosed(SceneItemEditWindowViewModel editWindowViewModel)
    {
        try
        {
            //TODO: 0 Zrobic aplikowanie danych po masowej edycji do obs configu i aktualizacji scen razem z publikacja wszystkich bindingow

            // tu zapisze pomysl, czyli zrobic dalej okno do edycji, ale zeby panel z lewej mialej infomarcje odnosnie pojedynczego itemy, a
            // przy grupowej zeby byla lista itemow? i wtedy zeby sie dalo klikac na poszczegolne z grupy? i zeby aktualizowalo okno do edycji?

            // czy moze w ogole zrobic zakladke do edycji? Czyli byly by dwie zakladki w scene config i pierwsza glowna byla by od podgladu, czyli tworzenie
            // presetow czy tez tworzenie itemow, a druga byla by od edycji zawartosci dla tych itemow i tego jak one dzialaja? to by moglo wtedy byc prostsze
            // pod pisanie skryptow na itemy w obsie czy cos
        }
        catch (Exception ex)
        {
            _logger.Error(ex);
        }
    }

    private async Task OnSelectedSceneChanged(CancellationToken token)
    {
        if (PreviousSelectedScene == SelectedScene && !_forceSceneItemsRefresh) return;

        PreviousSelectedScene = SelectedScene;

        if (SelectedScene == null)
        {
            TreeItems.Clear();
            return;
        }

        _isChangingScenes = true;
        try
        {
            TreeItems.Clear();
            await SceneEditor.MainSceneViewModel.NewSceneAsync(SelectedScene.Name, SelectedScene.Uuid, _forceSceneItemsRefresh);

            foreach (var sceneItem in SceneEditor.MainSceneViewModel.SceneItems)
            {
                if (sceneItem is not GroupItemViewModel) continue;

                TreeItems.Add(new TreeItemViewModel<SceneItemViewModel>(Dispatcher, sceneItem)
                {
                    Header = sceneItem.SourceName
                });
            }

            SceneEditor.MainSceneViewModel.Refresh();
        }
        finally
        {
            _isChangingScenes = false;
        }

        RefreshSubItems();
    }

    private void OnMainSceneRefreshed(object? sender, SceneRefreshEventArgs e)
    {
        if (_isChangingScenes) return;
        RefreshTreeItems(e.RefreshState, e.ModifiedSceneItem);
    }
    private void RefreshTreeItems(SceneRefreshState refreshState, SceneItemViewModel? sceneItemViewModel)
    {
        switch (refreshState)
        {
            case SceneRefreshState.All:
                RefreshAllTreeItems();
                break;
            case SceneRefreshState.AddedSceneItem:
                if (sceneItemViewModel is null) break;

                bool found = false;

                foreach (TreeItemViewModel<SceneItemViewModel> treeItem in TreeItems)
                {
                    if (treeItem.Content is not GroupItemViewModel groupItem) continue;
                    if (!sceneItemViewModel.GroupName.Equals(groupItem.SourceName)) continue;

                    Dispatcher.Invoke(() =>
                    {
                        treeItem.SubItems.Add(new TreeItemViewModel<SceneItemViewModel>(Dispatcher, sceneItemViewModel)
                        {
                            Header = sceneItemViewModel.SourceName
                        });
                    });

                    found = true;
                    break;
                }

                if (found) break;

                if (sceneItemViewModel is GroupItemViewModel)
                {
                    Dispatcher.Invoke(() =>
                    {
                        TreeItems.Add(new TreeItemViewModel<SceneItemViewModel>(Dispatcher, sceneItemViewModel)
                        {
                            Header = sceneItemViewModel.SourceName,
                            IsExpanded = false
                        });
                    });
                    break;
                }

                Dispatcher.Invoke(() =>
                {
                    TreeItems.Add(new TreeItemViewModel<SceneItemViewModel>(Dispatcher, sceneItemViewModel)
                    {
                        Header = sceneItemViewModel.SourceName
                    });
                });

                break;
            case SceneRefreshState.RemovedSceneItem:
                if (sceneItemViewModel is null) break;

                Dispatcher.Invoke(() =>
                {
                    for (int i = TreeItems.Count - 1; i >= 0; i--)
                    {
                        TreeItemViewModel<SceneItemViewModel> treeItem = TreeItems[i];

                        if (treeItem.Content.SourceUUID == sceneItemViewModel.SourceUUID)
                        {
                            treeItem.SubItems.Clear();
                            TreeItems.RemoveAt(i);
                            break;
                        }

                        for (int j = treeItem.SubItems.Count - 1; j >= 0; j--)
                        {
                            TreeItemViewModel<SceneItemViewModel> subItem = treeItem.SubItems[j];
                            if (subItem.Content.SourceUUID != sceneItemViewModel.SourceUUID) continue;

                            treeItem.SubItems.RemoveAt(j);
                            break;
                        }
                    }
                });

                break;
        }
    }

    private void RefreshAllTreeItems()
    {
        if (TreeItems.Count == 0) return;

        Dictionary<string, bool> itemsExpandedLookup = [];

        foreach (var treeItem in TreeItems)
        {
            itemsExpandedLookup[treeItem.Content.SourceUUID] = treeItem.IsExpanded;
        }

        Dispatcher.Invoke(TreeItems.Clear);

        foreach (var sceneItem in SceneEditor.MainSceneViewModel.SceneItems)
        {
            if (sceneItem is not GroupItemViewModel) continue;

            Dispatcher.Invoke(() =>
            {
                bool isFound = itemsExpandedLookup.TryGetValue(sceneItem.SourceUUID, out bool isExpanded);
                if (!isFound) isExpanded = true;

                TreeItems.Add(new TreeItemViewModel<SceneItemViewModel>(Dispatcher, sceneItem)
                {
                    Header = sceneItem.SourceName,
                    IsExpanded = isExpanded
                });
            });
        }

        RefreshSubItems();
    }
    private void RefreshSubItems()
    {
        foreach (var sceneItem in SceneEditor.MainSceneViewModel.SceneItems)
        {
            bool found = false;

            foreach (var treeItem in TreeItems)
            {
                if (treeItem.Content.SourceUUID.Equals(sceneItem.SourceUUID)) found = true;
                if (!treeItem.Header.Equals(sceneItem.GroupName)) continue;

                Dispatcher.Invoke(() =>
                {
                    treeItem.SubItems.Add(new TreeItemViewModel<SceneItemViewModel>(Dispatcher, sceneItem)
                    {
                        Header = sceneItem.SourceName
                    });
                });

                found = true;
                break;
            }

            if (found) continue;

            Dispatcher.Invoke(() =>
            {
                TreeItems.Add(new TreeItemViewModel<SceneItemViewModel>(Dispatcher, sceneItem)
                {
                    Header = sceneItem.SourceName
                });
            });
        }
    }

    private static void SceneItemContentAction(TreeItemViewModel<SceneItemViewModel>? treeItem, Action<SceneItemViewModel> contentAction)
    {
        if (treeItem is null) return;

        if (treeItem.Content is GroupItemViewModel)
        {
            foreach (var subItem in treeItem.SubItems)
            {
                contentAction(subItem.Content);
            }

            return;
        }

        contentAction(treeItem.Content);
    }
}