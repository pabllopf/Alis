using System;
using System.Collections.Generic;

namespace Alis.Core.Sample.Validation
{
    /// <summary>
    ///     Small assertion helpers used by the sample validation checks. Failures throw
    ///     <see cref="InvalidOperationException" /> with a descriptive message.
    /// </summary>
    internal static class AssertEx
    {
        /// <summary>Asserts that a condition is true.</summary>
        internal static void True(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        /// <summary>Asserts that a condition is false.</summary>
        internal static void False(bool condition, string message)
        {
            if (condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        /// <summary>Asserts that an object is not null.</summary>
        internal static void NotNull(object value, string message)
        {
            if (value == null)
            {
                throw new InvalidOperationException(message);
            }
        }

        /// <summary>Asserts that a string is not null or empty.</summary>
        internal static void NotNullOrEmpty(string value, string message)
        {
            if (string.IsNullOrEmpty(value))
            {
                throw new InvalidOperationException(message);
            }
        }

        /// <summary>Asserts that two values are equal.</summary>
        internal static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException($"{message} Expected: {expected}; actual: {actual}.");
            }
        }

        /// <summary>Asserts that two values are not equal.</summary>
        internal static void NotEqual<T>(T unexpected, T actual, string message)
        {
            if (EqualityComparer<T>.Default.Equals(unexpected, actual))
            {
                throw new InvalidOperationException($"{message} Did not expect: {unexpected}.");
            }
        }

        /// <summary>Asserts that two single-precision values are near each other.</summary>
        internal static void Near(float expected, float actual, float tolerance, string message)
        {
            if (float.IsNaN(actual) || Math.Abs(expected - actual) > tolerance)
            {
                throw new InvalidOperationException($"{message} Expected {expected} +/- {tolerance}; actual: {actual}.");
            }
        }

        /// <summary>Asserts that a value lies within an inclusive range.</summary>
        internal static void InRange(float value, float min, float max, string message)
        {
            if (float.IsNaN(value) || value < min || value > max)
            {
                throw new InvalidOperationException($"{message} Expected range [{min}, {max}]; actual: {value}.");
            }
        }

        /// <summary>Asserts that a value satisfies the supplied predicate.</summary>
        internal static void That<T>(T value, Func<T, bool> predicate, string message)
        {
            if (!predicate(value))
            {
                throw new InvalidOperationException($"{message} Actual value: {value}.");
            }
        }

        /// <summary>Asserts that a string contains a substring.</summary>
        internal static void Contains(string text, string expected, string message)
        {
            if (text == null || text.IndexOf(expected, StringComparison.Ordinal) < 0)
            {
                throw new InvalidOperationException($"{message} Expected to contain '{expected}'; actual: '{text}'.");
            }
        }

        /// <summary>Asserts that an action throws the specified exception type.</summary>
        internal static TException Throws<TException>(Action action, string message) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException exception)
            {
                return exception;
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException($"{message} Expected {ExceptionNames.NameOf<TException>()}; actual: {ExceptionNames.Get(exception)}: {exception.Message}.", exception);
            }

            throw new InvalidOperationException($"{message} Expected {ExceptionNames.NameOf<TException>()}; no exception was thrown.");
        }
    }
}
