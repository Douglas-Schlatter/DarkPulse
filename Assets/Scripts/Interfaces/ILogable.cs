using System.Collections.Generic;

/// <summary>Provides named values that can be sampled by GameInstanceLogger.</summary>
public interface ILogable
{
    IReadOnlyDictionary<string, object> GetLoggableVariables();
}
