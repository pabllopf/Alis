using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace Alis.Core.Aspect.Logging.Formatters
{
    /// <summary>
    ///     AOT-safe exception kind labels for text and JSON formatters without runtime type metadata.
    /// </summary>
    internal static class ExceptionTypeNames
    {
        /// <summary>Returns a stable diagnostic name for an exception instance.</summary>
        public static string Get(Exception exception)
        {
            if (exception == null)
            {
                return string.Empty;
            }

            switch (exception)
            {
                case ObjectDisposedException:
                    return nameof(ObjectDisposedException);
                case TaskCanceledException:
                    return nameof(TaskCanceledException);
                case InvalidOperationException:
                    return nameof(InvalidOperationException);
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
                case EndOfStreamException:
                    return nameof(EndOfStreamException);
                case IOException:
                    return nameof(IOException);
                case NullReferenceException:
                    return nameof(NullReferenceException);
                case PlatformNotSupportedException:
                    return nameof(PlatformNotSupportedException);
                case NotSupportedException:
                    return nameof(NotSupportedException);
                case NotImplementedException:
                    return nameof(NotImplementedException);
                case TimeoutException:
                    return nameof(TimeoutException);
                case InvalidCastException:
                    return nameof(InvalidCastException);
                case OperationCanceledException:
                    return nameof(OperationCanceledException);
                case FormatException:
                    return nameof(FormatException);
                case DivideByZeroException:
                    return nameof(DivideByZeroException);
                case OverflowException:
                    return nameof(OverflowException);
                case ArithmeticException:
                    return nameof(ArithmeticException);
                case IndexOutOfRangeException:
                    return nameof(IndexOutOfRangeException);
                case KeyNotFoundException:
                    return nameof(KeyNotFoundException);
                case UnauthorizedAccessException:
                    return nameof(UnauthorizedAccessException);
                case AggregateException:
                    return nameof(AggregateException);
                case OutOfMemoryException:
                    return nameof(OutOfMemoryException);
                case ApplicationException:
                    return nameof(ApplicationException);
                case SystemException:
                    return nameof(SystemException);
                default:
                    return "Exception";
            }
        }
    }
}
