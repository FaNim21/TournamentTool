using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using TournamentTool.Core.Interfaces;

namespace TournamentTool.Core.Common;

public class BaseViewModel : INotifyPropertyChanged, INotifyDataErrorInfo, IDisposable
{
    protected IDispatcherService Dispatcher { get; }
    
    private readonly Dictionary<string, List<string>> _errors = [];
    
    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;
    
    public bool HasErrors => _errors.Count != 0;

    
    protected BaseViewModel(IDispatcherService dispatcher)
    {
        Dispatcher = dispatcher;
    }

    public virtual void OnEnable(object? parameter) { }
    public virtual bool OnDisable() => true;

    public virtual void Dispose() { }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        if (Dispatcher == null) return;

        if (Dispatcher.CheckAccess())
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        else
            Dispatcher.Invoke(delegate { PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName)); });
    }
    
    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
    
    public IEnumerable GetErrors(string? propertyName) => _errors!.GetValueOrDefault(propertyName)!;
    protected void AddError(string propertyName, string error)
    {
        if (!_errors.ContainsKey(propertyName)) _errors[propertyName] = [];
        if (_errors[propertyName].Contains(error)) return;
        
        _errors[propertyName].Add(error);
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
    }
    protected void ClearErrors(string propertyName)
    {
        if (!_errors.Remove(propertyName)) return;
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
    }
}