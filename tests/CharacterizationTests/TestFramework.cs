using System;
using System.Collections.Generic;

namespace CharacterizationTests
{
    internal sealed class AssertionException : Exception
    {
        public AssertionException(string message)
            : base(message)
        {
        }
    }

    internal static class Assert
    {
        public static void True(bool condition, string message = null)
        {
            if (!condition)
            {
                throw new AssertionException(message ?? "Expected condition to be true.");
            }
        }

        public static void False(bool condition, string message = null)
        {
            if (condition)
            {
                throw new AssertionException(message ?? "Expected condition to be false.");
            }
        }

        public static void Equal<T>(T expected, T actual, string message = null)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new AssertionException(
                    (message ?? "Values differ.") + " Expected: <" + expected + ">, actual: <" + actual + ">.");
            }
        }

        public static void Null(object value, string message = null)
        {
            if (value != null)
            {
                throw new AssertionException((message ?? "Expected null.") + " Actual: <" + value + ">.");
            }
        }

        public static void NotNull(object value, string message = null)
        {
            if (value == null)
            {
                throw new AssertionException(message ?? "Expected a non-null value.");
            }
        }

        public static void Contains(string expectedSubstring, string actual)
        {
            if (actual == null || actual.IndexOf(expectedSubstring, StringComparison.Ordinal) < 0)
            {
                throw new AssertionException(
                    "Expected string to contain <" + expectedSubstring + ">, actual: <" + actual + ">.");
            }
        }

        public static void Throws<T>(Action action, string message = null) where T : Exception
        {
            try
            {
                action();
            }
            catch (T)
            {
                return;
            }
            catch (Exception ex)
            {
                throw new AssertionException(
                    (message ?? "Unexpected exception type.") + " Expected: " + typeof(T).Name +
                    ", actual: " + ex.GetType().Name + ": " + ex.Message);
            }

            throw new AssertionException(
                (message ?? "Expected exception was not thrown.") + " Expected: " + typeof(T).Name);
        }
    }

    internal static class TestListExtensions
    {
        public static void AddTest(this List<KeyValuePair<string, Action>> tests, string name, Action action)
        {
            tests.Add(new KeyValuePair<string, Action>(name, action));
        }
    }
}
