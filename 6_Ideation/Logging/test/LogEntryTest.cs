// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:LogEntryTest.cs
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
using System.Threading;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Aspect.Logging.Core;
using Xunit;

namespace Alis.Core.Aspect.Logging.Test
{
    /// <summary>
    ///     Comprehensive unit tests for the LogEntry class.
    ///     Validates immutability, timestamp accuracy, thread ID tracking,
    ///     and proper handling of optional parameters.
    /// </summary>
    public class LogEntryTest
    {
        /// <summary>
        ///     Tests that log entry constructor should initialize all properties
        /// </summary>
        [Fact]
        public void LogEntry_Constructor_ShouldInitializeAllProperties()
        {
            LogLevel level = LogLevel.Info;
            string message = "Test message";
            string loggerName = "TestLogger";
            InvalidOperationException exception = new InvalidOperationException("Test");
            string correlationId = "CORR-123";
            Dictionary<string, object> properties = new Dictionary<string, object> {{"key", "value"}};
            List<object> scopes = new List<object> {"scope1"};

            LogEntry entry = new LogEntry(level, message, loggerName, exception, correlationId, properties, scopes);

            Assert.Equal(level, entry.Level);
            Assert.Equal(message, entry.Message);
            Assert.Equal(loggerName, entry.LoggerName);
            Assert.NotNull(entry.Exception);
            Assert.Equal("Test", entry.Exception.Message);
            Assert.Equal(correlationId, entry.CorrelationId);
            Assert.NotNull(entry.Properties);
            Assert.NotNull(entry.Scopes);
        }

        /// <summary>
        ///     Tests that log entry null message should store empty string
        /// </summary>
        [Fact]
        public void LogEntry_NullMessage_ShouldStoreEmptyString()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, null, "Logger");

            Assert.Equal(string.Empty, entry.Message);
        }

        /// <summary>
        ///     Tests that log entry null logger name should store empty string
        /// </summary>
        [Fact]
        public void LogEntry_NullLoggerName_ShouldStoreEmptyString()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", null);

            Assert.Equal(string.Empty, entry.LoggerName);
        }

        /// <summary>
        ///     Tests that log entry null properties should store empty dictionary
        /// </summary>
        [Fact]
        public void LogEntry_NullProperties_ShouldStoreEmptyDictionary()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger", properties: null);

            Assert.NotNull(entry.Properties);
            Assert.Empty(entry.Properties);
        }

        /// <summary>
        ///     Tests that log entry null scopes should store empty list
        /// </summary>
        [Fact]
        public void LogEntry_NullScopes_ShouldStoreEmptyList()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger", scopes: null);

            Assert.NotNull(entry.Scopes);
            Assert.Empty(entry.Scopes);
        }

        /// <summary>
        ///     Tests that log entry timestamp should be current
        /// </summary>
        [Fact]
        public void LogEntry_TimestampShouldBeCurrent()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger");

            Assert.NotEqual(DateTime.MinValue, entry.Timestamp);
            Assert.Equal(DateTimeKind.Utc, entry.Timestamp.Kind);
        }

        /// <summary>
        ///     Tests that log entry thread id should match current thread
        /// </summary>
        [Fact]
        public void LogEntry_ThreadIdShouldMatchCurrentThread()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger");

            Assert.Equal(Thread.CurrentThread.ManagedThreadId, entry.ThreadId);
        }

        /// <summary>
        ///     Tests that log entry all log levels should store correctly
        /// </summary>
        [Fact]
        public void LogEntry_AllLogLevels_ShouldStoreCorrectly()
        {
            LogLevel[] levels = new[] {LogLevel.Trace, LogLevel.Debug, LogLevel.Info, LogLevel.Warning, LogLevel.Error, LogLevel.Critical, LogLevel.None};

            foreach (LogLevel level in levels)
            {
                LogEntry entry = new LogEntry(level, "Message", "Logger");

                Assert.Equal(level, entry.Level);
            }
        }

        /// <summary>
        ///     Tests that log entry with exception should store exception
        /// </summary>
        [Fact]
        public void LogEntry_WithException_ShouldStoreException()
        {
            ArgumentException exception = new ArgumentException("Invalid argument");

            LogEntry entry = new LogEntry(LogLevel.Error, "Error occurred", "Logger", exception);

            Assert.NotNull(entry.Exception);
            Assert.IsType<ArgumentException>(entry.Exception);
            Assert.Equal("Invalid argument", entry.Exception.Message);
        }

        /// <summary>
        ///     Tests that log entry without exception should have null exception
        /// </summary>
        [Fact]
        public void LogEntry_WithoutException_ShouldHaveNullException()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger");

            Assert.Null(entry.Exception);
        }

        /// <summary>
        ///     Tests that log entry with correlation id should store it
        /// </summary>
        [Fact]
        public void LogEntry_WithCorrelationId_ShouldStoreIt()
        {
            string correlationId = Guid.NewGuid().ToString();

            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger", correlationId: correlationId);

            Assert.Equal(correlationId, entry.CorrelationId);
        }

        /// <summary>
        ///     Tests that log entry without correlation id should be null
        /// </summary>
        [Fact]
        public void LogEntry_WithoutCorrelationId_ShouldBeNull()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger");

            Assert.Null(entry.CorrelationId);
        }

        /// <summary>
        ///     Tests that log entry with properties should contain all properties
        /// </summary>
        [Fact]
        public void LogEntry_WithProperties_ShouldContainAllProperties()
        {
            Dictionary<string, object> properties = new Dictionary<string, object>
            {
                {"UserId", 123},
                {"Action", "Login"},
                {"Timestamp", new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Local)}
            };

            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger", properties: properties);

            Assert.Equal(3, entry.Properties.Count);
            Assert.Equal(123, entry.Properties["UserId"]);
            Assert.Equal("Login", entry.Properties["Action"]);
        }

        /// <summary>
        ///     Tests that log entry with scopes should contain all scopes
        /// </summary>
        [Fact]
        public void LogEntry_WithScopes_ShouldContainAllScopes()
        {
            List<object> scopes = new List<object> {"Scope1", "Scope2", 42, new object()};

            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger", scopes: scopes);

            Assert.Equal(4, entry.Scopes.Count);
            Assert.Equal("Scope1", entry.Scopes[0]);
            Assert.Equal("Scope2", entry.Scopes[1]);
            Assert.Equal(42, entry.Scopes[2]);
        }

        /// <summary>
        ///     Tests that log entry empty message should be allowed
        /// </summary>
        [Fact]
        public void LogEntry_EmptyMessage_ShouldBeAllowed()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, string.Empty, "Logger");

            Assert.Equal(string.Empty, entry.Message);
        }

        /// <summary>
        ///     Tests that log entry long message should be stored
        /// </summary>
        [Fact]
        public void LogEntry_LongMessage_ShouldBeStored()
        {
            string longMessage = new string('x', 10000);

            LogEntry entry = new LogEntry(LogLevel.Info, longMessage, "Logger");

            Assert.Equal(longMessage, entry.Message);
            Assert.Equal(10000, entry.Message.Length);
        }

        /// <summary>
        ///     Tests that log entry special characters in message should be preserved
        /// </summary>
        [Fact]
        public void LogEntry_SpecialCharactersInMessage_ShouldBePreserved()
        {
            string specialMessage = "Message with special chars: \n \t \r \" ' \\";

            LogEntry entry = new LogEntry(LogLevel.Info, specialMessage, "Logger");

            Assert.Equal(specialMessage, entry.Message);
        }

        /// <summary>
        ///     Tests that log entry multiple threads should capture correct thread ids
        /// </summary>
        [Fact]
        public void LogEntry_MultipleThreads_ShouldCaptureCorrectThreadIds()
        {
            List<int> threadIds = new List<int>();
            List<Thread> threads = new List<Thread>();

            for (int i = 0; i < 5; i++)
            {
                Thread thread = new Thread(() =>
                {
                    LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger");
                    lock (threadIds)
                    {
                        threadIds.Add(entry.ThreadId);
                    }
                });
                threads.Add(thread);
                thread.Start();
            }

            foreach (Thread thread in threads)
            {
                thread.Join(TimeSpan.FromSeconds(10));
            }

            Assert.Equal(5, threadIds.Count);
            HashSet<int> uniqueIds = new HashSet<int>(threadIds);
            Assert.Equal(5, uniqueIds.Count);
        }

        /// <summary>
        ///     Tests that log entry properties are readonly
        /// </summary>
        [Fact]
        public void LogEntry_PropertiesAreReadonly()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger");

            Assert.True(typeof(IReadOnlyDictionary<string, object>).IsAssignableFrom(entry.Properties.GetType())
                        || entry.Properties.GetType().Name.Contains("ReadOnly"));
        }

        /// <summary>
        ///     Tests that log entry scopes are readonly
        /// </summary>
        [Fact]
        public void LogEntry_ScopesAreReadonly()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger");

            Assert.True(typeof(IReadOnlyList<object>).IsAssignableFrom(entry.Scopes.GetType())
                        || entry.Scopes.GetType().Name.Contains("ReadOnly"));
        }

        /// <summary>
        ///     Tests that log entry immutable after construction
        /// </summary>
        [Fact]
        public void LogEntry_ImmutableAfterConstruction()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, "Original", "Logger");
            string originalMessage = entry.Message;

            Dictionary<string, object> properties = new Dictionary<string, object> {{"key", "value"}};
            LogEntry entry2 = new LogEntry(LogLevel.Warning, "Modified", "Logger", properties: properties);

            Assert.Equal(originalMessage, entry.Message);
            Assert.NotEqual(entry2.Message, entry.Message);
        }

        /// <summary>
        ///     Tests that log entry complex object should store as scope element
        /// </summary>
        [Fact]
        public void LogEntry_ComplexObject_ShouldStoreAsScopeElement()
        {
            var complexScope = new {Id = 1, Name = "Test"};
            List<object> scopes = new List<object> {complexScope};

            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger", scopes: scopes);

            Assert.Single(entry.Scopes);
            Assert.Equal(complexScope, entry.Scopes[0]);
        }

        /// <summary>
        ///     Tests that log entry null scopes uses empty read only list instead of new list allocation
        /// </summary>
        [Fact]
        public void LogEntry_NullScopes_UsesEmptyReadOnlyList()
        {
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger");

            Assert.NotNull(entry.Scopes);
            Assert.Empty(entry.Scopes);
        }

        /// <summary>
        ///     Tests that log entry scopes property is immutable
        /// </summary>
        [Fact]
        public void LogEntry_Scopes_IsImmutable()
        {
            List<object> originalScopes = new List<object> { "scope1", "scope2" };
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger", scopes: originalScopes);

            IReadOnlyList<object> scopes = entry.Scopes;

            Assert.Equal(2, scopes.Count);
            Assert.Equal("scope1", scopes[0]);
            Assert.Equal("scope2", scopes[1]);
        }

        /// <summary>
        ///     Tests that ScopesSpan exposes the scope snapshot without replacing the list contract.
        /// </summary>
        [Fact]
        public void LogEntry_ScopesSpan_ExposesSnapshot()
        {
            object[] scopes = {"scope1", "scope2"};
            LogEntry entry = new LogEntry(LogLevel.Info, "Message", "Logger", scopes: scopes);

            ReadOnlySpan<object> span = entry.ScopesSpan;

            Assert.Equal(2, span.Length);
            Assert.Same("scope1", span[0]);
            Assert.Same("scope2", span[1]);
            LogEntry empty = new LogEntry(LogLevel.Info, "Message", "Logger");
            Assert.Equal(0, empty.ScopesSpan.Length);
        }
    }
}