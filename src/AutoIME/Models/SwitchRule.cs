using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AutoIME.Models;

public sealed class SwitchRule : INotifyPropertyChanged
{
    private Guid _id = Guid.NewGuid();
    private string _name = "New Rule";
    private int _priority;
    private bool _enabled = true;
    private RuleMatch _match = new();
    private ImeTarget _ime = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    public Guid Id
    {
        get => _id;
        set => SetField(ref _id, value);
    }

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public int Priority
    {
        get => _priority;
        set => SetField(ref _priority, value);
    }

    public bool Enabled
    {
        get => _enabled;
        set => SetField(ref _enabled, value);
    }

    public RuleMatch Match
    {
        get => _match;
        set => SetField(ref _match, value);
    }

    public ImeTarget Ime
    {
        get => _ime;
        set => SetField(ref _ime, value);
    }

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
