using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Alis.Core.Aspect.Logging.Formatters;
using Xunit;

namespace Alis.Core.Aspect.Logging.Test.Formatters
{
    /// <summary>
    ///     Verifies exception-type precedence and fallback behavior for custom and derived
    ///     exception types.
    /// </summary>
    public class ExceptionTypeNamesPrecedenceTests
    {
        private sealed class CustomTestException : Exception
        {
        }

        private sealed class CustomIoException : IOException
        {
        }

        /// <summary>
        ///     Verifies a custom exception subtype not in the lookup falls back to the generic label.
        /// </summary>
        [Fact]
        public void Get_WithCustomException_ReturnsGenericLabel()
        {
            Assert.Equal("Exception", ExceptionTypeNames.Get(new CustomTestException()));
        }

        /// <summary>
        ///     Verifies specific built-in subtypes win over their base classes.
        /// </summary>
        [Fact]
        public void Get_WithDerivedBuiltInExceptions_PrefersMostSpecificMapping()
        {
            Assert.Equal(nameof(ArgumentNullException), ExceptionTypeNames.Get(new ArgumentNullException("value")));
            Assert.Equal(nameof(ArgumentOutOfRangeException), ExceptionTypeNames.Get(new ArgumentOutOfRangeException("value")));
            Assert.Equal(nameof(FileNotFoundException), ExceptionTypeNames.Get(new FileNotFoundException()));
            Assert.Equal(nameof(DirectoryNotFoundException), ExceptionTypeNames.Get(new DirectoryNotFoundException()));
            Assert.Equal(nameof(EndOfStreamException), ExceptionTypeNames.Get(new EndOfStreamException()));
            Assert.Equal(nameof(TaskCanceledException), ExceptionTypeNames.Get(new TaskCanceledException()));
            Assert.Equal(nameof(PlatformNotSupportedException), ExceptionTypeNames.Get(new PlatformNotSupportedException()));
            Assert.Equal(nameof(NotImplementedException), ExceptionTypeNames.Get(new NotImplementedException()));
            Assert.Equal(nameof(DivideByZeroException), ExceptionTypeNames.Get(new DivideByZeroException()));
            Assert.Equal(nameof(OverflowException), ExceptionTypeNames.Get(new OverflowException()));
            Assert.Equal(nameof(KeyNotFoundException), ExceptionTypeNames.Get(new KeyNotFoundException()));
            Assert.Equal(nameof(UnauthorizedAccessException), ExceptionTypeNames.Get(new UnauthorizedAccessException()));
            Assert.Equal(nameof(OutOfMemoryException), ExceptionTypeNames.Get(new OutOfMemoryException()));
            Assert.Equal(nameof(IOException), ExceptionTypeNames.Get(new CustomIoException()));
        }

        /// <summary>
        ///     Verifies aggregate exceptions report their aggregate name regardless of inner exceptions.
        /// </summary>
        [Fact]
        public void Get_WithAggregateContainingInnerExceptions_ReturnsAggregateName()
        {
            AggregateException exception = new AggregateException(
                new InvalidOperationException("first"),
                new ArgumentException("second"));

            Assert.Equal(nameof(AggregateException), ExceptionTypeNames.Get(exception));
        }
    }
}
