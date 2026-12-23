using System.Reflection;
using System.Runtime.CompilerServices;
using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>
/// A store with nothing in it, for the Work pages: every read answers an empty list, set or record of lists, and null otherwise. A blocked item is always found, with nothing blocking it.
/// </summary>
public class EmptyStore : DispatchProxy
{
    public static T Of<T>() where T : class => Create<T, EmptyStore>();

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        var type = method!.ReturnType;
        if (type == typeof(Task)) return Task.CompletedTask;
        var value = type.GetGenericArguments()[0];
        return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(value).Invoke(null, [Nothing(value)]);
    }

    private static object? Nothing(Type type)
    {
        if (type == typeof(BlockedItem)) return new BlockedItem();
        if (type.IsValueType && !type.IsAssignableTo(typeof(ITuple))) return Activator.CreateInstance(type);
        if (type.IsGenericType)
        {
            var of = type.GetGenericArguments();
            var shape = type.GetGenericTypeDefinition();
            if (shape == typeof(IReadOnlyList<>) || shape == typeof(IReadOnlyCollection<>)) return Array.CreateInstance(of[0], 0);
            if (shape == typeof(IReadOnlyDictionary<,>)) return Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(of));
            if (shape == typeof(IReadOnlySet<>)) return Activator.CreateInstance(typeof(HashSet<>).MakeGenericType(of));
            if (type.IsAssignableTo(typeof(ITuple))) return Activator.CreateInstance(type, of.Select(Nothing).ToArray());
        }
        // A record made only of lists (the inbox facts, the cover) comes back with each one empty.
        var parts = type.GetConstructors().Select(c => c.GetParameters()).FirstOrDefault(p => p.Length > 0 && p.All(x => x.ParameterType.IsGenericType));
        return parts is null ? null : Activator.CreateInstance(type, parts.Select(x => Nothing(x.ParameterType)).ToArray());
    }
}
