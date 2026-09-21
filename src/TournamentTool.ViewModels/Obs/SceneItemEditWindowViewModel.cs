using System.Collections.ObjectModel;
using TournamentTool.Core.Common;
using TournamentTool.Core.Interfaces;
using TournamentTool.Domain.Entities;
using TournamentTool.Domain.Obs;
using TournamentTool.Services.Obs.Binding;
using TournamentTool.ViewModels.Obs.Bindings;
using TournamentTool.ViewModels.Obs.Items;

namespace TournamentTool.ViewModels.Obs;

public class SceneItemEditWindowViewModel : BaseWindowViewModel
{
    private readonly SceneViewModel _sceneViewModel;
    private readonly IBindingEngine _bindingEngine;
    
    public SceneItemViewModel? SceneItemViewModel { get; }

    public ObservableCollection<InputKind> SupportedInputKinds
    {
        get;
        set => SetField(ref field, value);
    } = [];
    public InputKind InputKind
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            OnPropertyChanged();

            SupportedInputKinds = [.. field.GetSupportedInputKinds()];

            ShowSchemaOptions = field.IsSupportingBinding();
            if (!ShowSchemaOptions)
            {
                ChosenSchema = "Empty";
                return;
            }

            LoadSchemaFromConfig();
        }
    }

    private readonly IReadOnlyCollection<BindingSchema> AllSchemas;

    public BindingViewModelBase? BindingConfigurationViewModel
    {
        get;
        private set => SetField(ref field, value);
    }

    public ObservableCollection<string> Schemas { get; init; }

    public string ChosenSchema
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();

            if (string.IsNullOrEmpty(field) || field.Equals("Empty"))
            {
                LoadBindingViewModel(null);
                return;
            }

            BindingSchema? configSchema = AllSchemas.FirstOrDefault(schema => schema.Name.Equals(field, StringComparison.OrdinalIgnoreCase));
            LoadBindingViewModel(configSchema);
        }
    } = "Empty";
    public bool ShowSchemaOptions
    {
        get;
        set => SetField(ref field, value);
    } = true;

    private SceneItemConfiguration? _configuration;


    //TODO: 0 Przekminic ten viewmodel jakos lepiej, zeby nie byl tak ciezki do czytania i rozbudowac to pod masowa edycje
    // dodajac drugi konstruktor? albo wiecej klas do tego zeby lepiej modyfikowac czy merge'owac scene items
    public SceneItemEditWindowViewModel(SceneViewModel sceneViewModel, IBindingEngine bindingEngine, IDispatcherService dispatcher) : base(dispatcher)
    {
        _sceneViewModel = sceneViewModel;
        _bindingEngine = bindingEngine;

        AllSchemas = bindingEngine.AvailableSchemas;
        Schemas = ["Empty", .. AllSchemas.DistinctBy(s => s.Name).Select(s => s.Name)];
    }

    public SceneItemEditWindowViewModel(SceneItemViewModel sceneItemViewModel, SceneViewModel sceneViewModel, IBindingEngine bindingEngine,
        ObsConfiguration obsConfig, IDispatcherService dispatcher) : this(sceneViewModel, bindingEngine, dispatcher)
    {
        SceneItemViewModel = sceneItemViewModel;
        InputKind = SceneItemViewModel.InputKind;

        obsConfig.SceneItemConfigs.TryGetValue(SceneItemViewModel.SourceUUID, out SceneItemConfiguration? config);
        _configuration = config;

        LoadSchemaFromConfig();
    }

    public SceneItemEditWindowViewModel(IReadOnlyCollection<SceneItemViewModel> sceneItems, SceneViewModel sceneViewModel, IBindingEngine bindingEngine,
        ObsConfiguration obsConfig, IDispatcherService dispatcher) : this(sceneViewModel, bindingEngine, dispatcher)
    {
        
    }
    
    public void LoadBindingViewModel(BindingSchema? schema)
    {
        if (schema is null)
        {
            BindingConfigurationViewModel = null;
            return;
        }
        
        string schemaName = schema.Name;
        ObservableCollection<string> fields = [.. AllSchemas.Where(s => s.Name.Equals(schemaName) && !string.IsNullOrEmpty(s.Field)).Select(s => s.Field)];;
        
        if (_bindingEngine.SchemaToSubSchemaConnection.TryGetValue(schemaName, out var subSchemas))
        {
            foreach (BindingSubSchema subSchema in subSchemas)
            {
                string subSchemaName = subSchema.Name;
                foreach (BindingSubSchema availableSubSchema in _bindingEngine.AvailableSubSchemas)
                {
                    if (!subSchemaName.Equals(availableSubSchema.Name)) continue;
                    
                    fields.Add(availableSubSchema.Field);
                }
            }
        }
        
        BindingConfigurationViewModel = GetBindingConfigurationViewModel(schema, fields);
    }
    
    public BindingKey GetBindingKey() => BindingConfigurationViewModel?.GetBindingKey() ?? BindingKey.CreateEmpty();

    private void LoadSchemaFromConfig()
    {
        string configSchemaName = _configuration?.BindingKey.GetSchema()?.Name ?? "Empty";
        ChosenSchema = Schemas.FirstOrDefault(schema => schema.Equals(configSchemaName)) ?? string.Empty;
    }

    private BindingViewModelBase? GetBindingConfigurationViewModel(BindingSchema? schema, ObservableCollection<string> fields)
    {
        return schema switch
        {
            BindingPOVSchema => new BindingPovViewModel(fields, _sceneViewModel, _configuration?.BindingKey, Dispatcher),
            BindingRankedManagementSchema => new BindingRankedManagementViewModel(fields, _configuration?.BindingKey, Dispatcher),
            BindingLeaderboardSchema => new BindingLeaderboardViewModel(fields, _configuration?.BindingKey, Dispatcher),
            _ => null
        };
    }
}