using System;
using System.IO;
using Alis.Core.Aspect.Data.Json.Exceptions;

namespace Alis.Core.Sample.Validation
{
    /// <summary>
    ///     AOT-safe exception labels for validation diagnostics without runtime type metadata.
    /// </summary>
    internal static class ExceptionNames
    {
        /// <summary>Returns a stable diagnostic name for an exception instance.</summary>
        internal static string Get(Exception exception)
        {
            if (exception == null)
            {
                return "Exception";
            }

            switch (exception)
            {
                case JsonParsingException:
                    return nameof(JsonParsingException);
                case JsonDeserializationException:
                    return nameof(JsonDeserializationException);
                case JsonSerializationException:
                    return nameof(JsonSerializationException);
                case ArgumentNullException:
                    return nameof(ArgumentNullException);
                case ArgumentOutOfRangeException:
                    return nameof(ArgumentOutOfRangeException);
                case ArgumentException:
                    return nameof(ArgumentException);
                case FileNotFoundException:
                    return nameof(FileNotFoundException);
                case DirectoryNotFoundException:
                    return nameof(DirectoryNotFoundException);
                case InvalidDataException:
                    return nameof(InvalidDataException);
                case EndOfStreamException:
                    return nameof(EndOfStreamException);
                case IOException:
                    return nameof(IOException);
                case InvalidOperationException:
                    return nameof(InvalidOperationException);
                case NotSupportedException:
                    return nameof(NotSupportedException);
                case FormatException:
                    return nameof(FormatException);
                default:
                    return "Exception";
            }
        }

        /// <summary>Returns the name of the requested expected exception type without reflection.</summary>
        internal static string NameOf<TException>() where TException : Exception
        {
            if (typeof(TException) == typeof(JsonParsingException)) return nameof(JsonParsingException);
            if (typeof(TException) == typeof(JsonDeserializationException)) return nameof(JsonDeserializationException);
            if (typeof(TException) == typeof(JsonSerializationException)) return nameof(JsonSerializationException);
            if (typeof(TException) == typeof(ArgumentNullException)) return nameof(ArgumentNullException);
            if (typeof(TException) == typeof(ArgumentOutOfRangeException)) return nameof(ArgumentOutOfRangeException);
            if (typeof(TException) == typeof(ArgumentException)) return nameof(ArgumentException);
            if (typeof(TException) == typeof(FileNotFoundException)) return nameof(FileNotFoundException);
            if (typeof(TException) == typeof(DirectoryNotFoundException)) return nameof(DirectoryNotFoundException);
            if (typeof(TException) == typeof(InvalidDataException)) return nameof(InvalidDataException);
            if (typeof(TException) == typeof(EndOfStreamException)) return nameof(EndOfStreamException);
            if (typeof(TException) == typeof(IOException)) return nameof(IOException);
            if (typeof(TException) == typeof(InvalidOperationException)) return nameof(InvalidOperationException);
            if (typeof(TException) == typeof(NotSupportedException)) return nameof(NotSupportedException);
            if (typeof(TException) == typeof(FormatException)) return nameof(FormatException);
            return "Exception";
        }
    }
}
