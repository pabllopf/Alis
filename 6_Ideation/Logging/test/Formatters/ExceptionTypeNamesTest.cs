// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ExceptionTypeNamesTest.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Alis.Core.Aspect.Logging.Formatters;
using Xunit;

namespace Alis.Core.Aspect.Logging.Test.Formatters
{
    /// <summary>
    ///     Tests for the AOT-safe exception type name mapping.
    /// </summary>
    public class ExceptionTypeNamesTest
    {
        /// <summary>
        ///     Tests that a null exception returns an empty diagnostic name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsNull_ReturnsEmpty()
        {
            string result = ExceptionTypeNames.Get(null);

            Assert.Equal(string.Empty, result);
        }

        /// <summary>
        ///     Tests that an object disposed exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsObjectDisposedException_ReturnsObjectDisposedException()
        {
            Exception exception = new ObjectDisposedException("resource");

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(ObjectDisposedException), result);
        }

        /// <summary>
        ///     Tests that a task canceled exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsTaskCanceledException_ReturnsTaskCanceledException()
        {
            Exception exception = new TaskCanceledException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(TaskCanceledException), result);
        }

        /// <summary>
        ///     Tests that an invalid operation exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsInvalidOperationException_ReturnsInvalidOperationException()
        {
            Exception exception = new InvalidOperationException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(InvalidOperationException), result);
        }

        /// <summary>
        ///     Tests that an argument null exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsArgumentNullException_ReturnsArgumentNullException()
        {
            Exception exception = new ArgumentNullException("value");

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(ArgumentNullException), result);
        }

        /// <summary>
        ///     Tests that an argument out of range exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsArgumentOutOfRangeException_ReturnsArgumentOutOfRangeException()
        {
            Exception exception = new ArgumentOutOfRangeException("value");

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(ArgumentOutOfRangeException), result);
        }

        /// <summary>
        ///     Tests that an argument exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsArgumentException_ReturnsArgumentException()
        {
            Exception exception = new ArgumentException("invalid");

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(ArgumentException), result);
        }

        /// <summary>
        ///     Tests that a file not found exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsFileNotFoundException_ReturnsFileNotFoundException()
        {
            Exception exception = new FileNotFoundException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(FileNotFoundException), result);
        }

        /// <summary>
        ///     Tests that a directory not found exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsDirectoryNotFoundException_ReturnsDirectoryNotFoundException()
        {
            Exception exception = new DirectoryNotFoundException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(DirectoryNotFoundException), result);
        }

        /// <summary>
        ///     Tests that an end of stream exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsEndOfStreamException_ReturnsEndOfStreamException()
        {
            Exception exception = new EndOfStreamException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(EndOfStreamException), result);
        }

        /// <summary>
        ///     Tests that an IO exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsIOException_ReturnsIOException()
        {
            Exception exception = new IOException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(IOException), result);
        }

        /// <summary>
        ///     Tests that a null reference exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsNullReferenceException_ReturnsNullReferenceException()
        {
            Exception exception = new NullReferenceException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(NullReferenceException), result);
        }

        /// <summary>
        ///     Tests that a platform not supported exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsPlatformNotSupportedException_ReturnsPlatformNotSupportedException()
        {
            Exception exception = new PlatformNotSupportedException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(PlatformNotSupportedException), result);
        }

        /// <summary>
        ///     Tests that a not supported exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsNotSupportedException_ReturnsNotSupportedException()
        {
            Exception exception = new NotSupportedException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(NotSupportedException), result);
        }

        /// <summary>
        ///     Tests that a not implemented exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsNotImplementedException_ReturnsNotImplementedException()
        {
            Exception exception = new NotImplementedException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(NotImplementedException), result);
        }

        /// <summary>
        ///     Tests that a timeout exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsTimeoutException_ReturnsTimeoutException()
        {
            Exception exception = new TimeoutException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(TimeoutException), result);
        }

        /// <summary>
        ///     Tests that an invalid cast exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsInvalidCastException_ReturnsInvalidCastException()
        {
            Exception exception = new InvalidCastException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(InvalidCastException), result);
        }

        /// <summary>
        ///     Tests that an operation canceled exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsOperationCanceledException_ReturnsOperationCanceledException()
        {
            Exception exception = new OperationCanceledException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(OperationCanceledException), result);
        }

        /// <summary>
        ///     Tests that a format exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsFormatException_ReturnsFormatException()
        {
            Exception exception = new FormatException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(FormatException), result);
        }

        /// <summary>
        ///     Tests that a divide by zero exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsDivideByZeroException_ReturnsDivideByZeroException()
        {
            Exception exception = new DivideByZeroException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(DivideByZeroException), result);
        }

        /// <summary>
        ///     Tests that an overflow exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsOverflowException_ReturnsOverflowException()
        {
            Exception exception = new OverflowException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(OverflowException), result);
        }

        /// <summary>
        ///     Tests that an arithmetic exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsArithmeticException_ReturnsArithmeticException()
        {
            Exception exception = new ArithmeticException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(ArithmeticException), result);
        }

        /// <summary>
        ///     Tests that an index out of range exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsIndexOutOfRangeException_ReturnsIndexOutOfRangeException()
        {
            Exception exception = new IndexOutOfRangeException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(IndexOutOfRangeException), result);
        }

        /// <summary>
        ///     Tests that a key not found exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsKeyNotFoundException_ReturnsKeyNotFoundException()
        {
            Exception exception = new KeyNotFoundException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(KeyNotFoundException), result);
        }

        /// <summary>
        ///     Tests that an unauthorized access exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsUnauthorizedAccessException_ReturnsUnauthorizedAccessException()
        {
            Exception exception = new UnauthorizedAccessException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(UnauthorizedAccessException), result);
        }

        /// <summary>
        ///     Tests that an aggregate exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsAggregateException_ReturnsAggregateException()
        {
            Exception exception = new AggregateException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(AggregateException), result);
        }

        /// <summary>
        ///     Tests that an out of memory exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsOutOfMemoryException_ReturnsOutOfMemoryException()
        {
            Exception exception = new OutOfMemoryException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(OutOfMemoryException), result);
        }

        /// <summary>
        ///     Tests that an application exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsApplicationException_ReturnsApplicationException()
        {
            Exception exception = new ApplicationException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(ApplicationException), result);
        }

        /// <summary>
        ///     Tests that a system exception returns its stable name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsSystemException_ReturnsSystemException()
        {
            Exception exception = new SystemException();

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal(nameof(SystemException), result);
        }

        /// <summary>
        ///     Tests that an unrecognized exception type falls back to the generic name.
        /// </summary>
        [Fact]
        public void Get_WhenExceptionIsUnrecognizedType_ReturnsException()
        {
            Exception exception = new Exception("unrecognized");

            string result = ExceptionTypeNames.Get(exception);

            Assert.Equal("Exception", result);
        }
    }
}
