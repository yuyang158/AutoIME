using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AutoIME.Models;

public sealed class ImeTarget : INotifyPropertyChanged
{
    private string _hkl = string.Empty;
    private string _displayName = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Hkl
    {
        get => _hkl;
        set
        {
            if (_hkl == value) return;
            _hkl = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Hkl)));
        }
    }

    public string DisplayName
    {
        get => _displayName;
        set
        {
            if (_displayName == value) return;
            _displayName = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayName)));
        }
    }
}
