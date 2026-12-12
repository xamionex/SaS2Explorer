using System;

namespace SaS2Explorer.Config;

public abstract class ConfigElement<T> : IConfigElement
{
    public string Name { get; }
    public string Description { get; }

    public T Value { get; set; }
    public T DefaultValue { get; }

    public bool IsInternal { get; set; }

    public Type ElementType => typeof(T);

    public object DefaultValueBoxed => DefaultValue;

    public Action OnValueChangedNotify { get; set; }

    public virtual object BoxedValue
    {
        get => Value;
        set
        {
            Value = (T)value;
            OnValueChangedNotify?.Invoke();
        }
    }

    object IConfigElement.DefaultValue => DefaultValue;

    public object GetLoaderConfigValue() => Value;

    public void RevertToDefaultValue()
    {
        BoxedValue = DefaultValue;
    }

    public ConfigElement(string name, T value, string description = null)
    {
        Name = name;
        Description = description;
        Value = value;
        DefaultValue = value;
    }
}

public class FloatConfigElement : ConfigElement<float>
{
    public FloatConfigElement(string name, float value, string description = null) : base(name, value, description) { }
}

public class BoolConfigElement : ConfigElement<bool>
{
    public BoolConfigElement(string name, bool value, string description = null) : base(name, value, description) { }
}

public class IntConfigElement : ConfigElement<int>
{
    public IntConfigElement(string name, int value, string description = null) : base(name, value, description) { }
}

public class StringConfigElement : ConfigElement<string>
{
    public StringConfigElement(string name, string value, string description = null) : base(name, value, description) { }
}
