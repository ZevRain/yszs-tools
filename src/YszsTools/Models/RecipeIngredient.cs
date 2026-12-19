using System.ComponentModel;

namespace YszsTools.Models;

public sealed class RecipeIngredient : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _description = string.Empty;
    private string _time = string.Empty;
    private string _imageFile = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name
    {
        get => _name;
        set
        {
            _name = value;
            OnChanged(nameof(Name));
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            _description = value;
            OnChanged(nameof(Description));
            OnChanged(nameof(DescriptionDisplay));
        }
    }

    public string DescriptionDisplay => string.IsNullOrWhiteSpace(_description) ? "暂无介绍" : _description;

    public string Time
    {
        get => _time;
        set
        {
            _time = value;
            OnChanged(nameof(Time));
            OnChanged(nameof(TimeDisplay));
        }
    }

    public string TimeDisplay => string.IsNullOrWhiteSpace(_time) ? "未设秒数" : $"{_time}s";

    public int TimeSeconds => int.TryParse(_time, out var seconds) ? seconds : int.MaxValue;

    public string ImageFile
    {
        get => _imageFile;
        set
        {
            _imageFile = value;
            OnChanged(nameof(ImageFile));
        }
    }

    public RecipeIngredient Clone()
    {
        return new RecipeIngredient
        {
            Name = Name,
            Description = Description,
            Time = Time,
            ImageFile = ImageFile,
        };
    }

    private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
