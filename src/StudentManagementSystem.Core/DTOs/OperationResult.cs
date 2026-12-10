namespace StudentManagementSystem.Core.DTOs;

public class OperationResult
{
    /// <summary>Errors tied to an input field (key = property name of the input DTO).</summary>
    public Dictionary<string, string> FieldErrors { get; } = new();

    /// <summary>Errors not tied to a single field.</summary>
    public List<string> GeneralErrors { get; } = new();

    public bool Succeeded => FieldErrors.Count == 0 && GeneralErrors.Count == 0;

    public void AddField(string field, string message)
    {
        if (!FieldErrors.ContainsKey(field))
            FieldErrors[field] = message;
    }

    public void AddError(string message) => GeneralErrors.Add(message);

    public void Merge(OperationResult other)
    {
        foreach (var pair in other.FieldErrors)
            AddField(pair.Key, pair.Value);
        GeneralErrors.AddRange(other.GeneralErrors);
    }

    public string AllMessages => string.Join(Environment.NewLine, FieldErrors.Values.Concat(GeneralErrors));

    public static OperationResult Success() => new();

    public static OperationResult Failure(string message)
    {
        var result = new OperationResult();
        result.AddError(message);
        return result;
    }
}

public class OperationResult<T> : OperationResult
{
    public T? Value { get; set; }

    public static OperationResult<T> Ok(T value) => new() { Value = value };

    public static OperationResult<T> Fail(string message)
    {
        var result = new OperationResult<T>();
        result.AddError(message);
        return result;
    }
}
