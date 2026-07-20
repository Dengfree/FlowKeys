using System.Collections;
using System.Reflection;

namespace FlowKeys.Tests;

[AttributeUsage(AttributeTargets.Class)]
internal sealed class TestClassAttribute : Attribute;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class TestMethodAttribute : Attribute;

internal static class Assert
{
    public static void IsTrue(bool condition, string? message = null)
    {
        if (!condition)
            throw new InvalidOperationException(message ?? "Expected true, but was false.");
    }

    public static void IsFalse(bool condition, string? message = null) => IsTrue(!condition, message ?? "Expected false, but was true.");

    public static void IsNotNull(object? value, string? message = null)
    {
        if (value is null)
            throw new InvalidOperationException(message ?? "Expected a non-null value.");
    }

    public static void AreEqual<T>(T expected, T actual, string? message = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException(message ?? $"Expected <{expected}>, but was <{actual}>.");
    }

    public static void AreEqual(double expected, double actual, double delta)
    {
        if (Math.Abs(expected - actual) > delta)
            throw new InvalidOperationException($"Expected <{expected}> ± {delta}, but was <{actual}>.");
    }
}

internal static class CollectionAssert
{
    public static void AreEqual(IEnumerable expected, IEnumerable actual)
    {
        object?[] expectedItems = expected.Cast<object?>().ToArray();
        object?[] actualItems = actual.Cast<object?>().ToArray();
        if (!expectedItems.SequenceEqual(actualItems))
            throw new InvalidOperationException(
                $"Expected [{string.Join(", ", expectedItems)}], but was [{string.Join(", ", actualItems)}].");
    }

    public static void Contains(IEnumerable collection, object? expected)
    {
        if (!collection.Cast<object?>().Contains(expected))
            throw new InvalidOperationException($"Collection did not contain <{expected}>.");
    }
}

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        var tests = Assembly.GetExecutingAssembly().GetTypes()
            .Where(type => type.GetCustomAttribute<TestClassAttribute>() is not null)
            .SelectMany(type => type.GetMethods()
                .Where(method => method.GetCustomAttribute<TestMethodAttribute>() is not null)
                .Select(method => (Type: type, Method: method)))
            .OrderBy(test => test.Type.Name)
            .ThenBy(test => test.Method.Name)
            .ToArray();

        int failed = 0;
        foreach ((Type type, MethodInfo method) in tests)
        {
            try
            {
                object instance = Activator.CreateInstance(type)
                    ?? throw new InvalidOperationException($"Cannot create {type.FullName}.");
                method.Invoke(instance, null);
                Console.WriteLine($"PASS {type.Name}.{method.Name}");
            }
            catch (Exception exception)
            {
                failed++;
                Exception failure = exception is TargetInvocationException { InnerException: not null }
                    ? exception.InnerException
                    : exception;
                Console.WriteLine($"FAIL {type.Name}.{method.Name}: {failure.Message}");
            }
        }

        Console.WriteLine($"Total: {tests.Length}, Passed: {tests.Length - failed}, Failed: {failed}");
        return failed == 0 ? 0 : 1;
    }
}
