#if !browserwasm && ALIS_EXTENSION_MEDIA_FFMPEG
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Alis.Extension.Media.FFmpeg;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Optional desktop video decoder backed by the removable FFmpeg extension module.
    /// </summary>
    public sealed class NativeVideoSource : IDisposable
    {
        private Stream _stream;
        private Process _process;
        private string _path = string.Empty;

        public string Error { get; private set; } = string.Empty;
        public int Width { get; private set; }
        public int Height { get; private set; }
        public double Duration { get; private set; }
        public double FrameRate { get; private set; }
        public string Codec { get; private set; } = string.Empty;

        public bool Open(string path)
        {
            Dispose();
            _path = path;
            try
            {
                string quoted = path.Replace("\"", "\\\"");
                (string output, string _) = FfMpegWrapper.RunCommand(ResolveExecutable("ffprobe"),
                    $"-v error -select_streams v:0 -show_entries stream=width,height,avg_frame_rate,codec_name:format=duration -of default=noprint_wrappers=1 \"{quoted}\"");
                Width = 0;
                Height = 0;
                Duration = 0.0;
                FrameRate = 0.0;
                Codec = string.Empty;
                string[] lines = (output ?? string.Empty).Split(new[] {'\r', '\n'}, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    int separator = line.IndexOf('=');
                    if (separator <= 0)
                    {
                        continue;
                    }

                    string key = line.Substring(0, separator).Trim().ToLowerInvariant();
                    string value = line.Substring(separator + 1).Trim();
                    switch (key)
                    {
                        case "width":
                            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int width);
                            Width = width;
                            break;
                        case "height":
                            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int height);
                            Height = height;
                            break;
                        case "duration":
                            double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double duration);
                            Duration = duration;
                            break;
                        case "avg_frame_rate":
                            FrameRate = ParseRational(value);
                            break;
                        case "codec_name":
                            Codec = value;
                            break;
                    }
                }

                if (Width <= 0 || Height <= 0)
                {
                    Error = "Invalid video metadata.";
                    return false;
                }

                if (FrameRate <= 0.1)
                {
                    FrameRate = 25.0;
                }

                return true;
            }
            catch (Exception exception)
            {
                Error = exception.Message;
                Dispose();
                return false;
            }
        }

        public bool Load(double seconds)
        {
            if (string.IsNullOrEmpty(_path) || Width <= 0 || Height <= 0)
            {
                return false;
            }

            CloseDecoder();
            try
            {
                string quoted = _path.Replace("\"", "\\\"");
                string seek = seconds > 0.001 ? "-ss " + seconds.ToString("0.###", CultureInfo.InvariantCulture) + " " : string.Empty;
                _stream = FfMpegWrapper.OpenOutput(ResolveExecutable("ffmpeg"),
                    $"{seek}-i \"{quoted}\" -pix_fmt rgb24 -f rawvideo -", out _process, false);
                return _stream != null;
            }
            catch (Exception exception)
            {
                Error = exception.Message;
                CloseDecoder();
                return false;
            }
        }

        public byte[] ReadFrame()
        {
            if (_stream == null)
            {
                return null;
            }

            int expected = Width * Height * 3;
            byte[] buffer = new byte[expected];
            int total = 0;
            try
            {
                while (total < expected)
                {
                    int read = _stream.Read(buffer, total, expected - total);
                    if (read <= 0)
                    {
                        return null;
                    }

                    total += read;
                }

                return buffer;
            }
            catch (Exception exception)
            {
                Error = exception.Message;
                return null;
            }
        }

        public void Dispose()
        {
            CloseDecoder();
            _path = string.Empty;
        }

        private void CloseDecoder()
        {
            if (_stream != null)
            {
                try
                {
                    _stream.Dispose();
                }
                catch
                {
                    // Ignore decoder cleanup failures.
                }

                _stream = null;
            }

            if (_process != null)
            {
                try
                {
                    if (!_process.HasExited)
                    {
                        _process.Kill();
                    }
                }
                catch
                {
                    // Process may have already exited.
                }

                try
                {
                    _process.WaitForExit(500);
                }
                catch
                {
                    // Ignore cleanup timeout.
                }

                try
                {
                    _process.Dispose();
                }
                catch
                {
                    // Ignore dispose failures.
                }

                _process = null;
            }
        }

        private static double ParseRational(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return 0.0;
            }

            int slash = value.IndexOf('/');
            if (slash > 0)
            {
                if (double.TryParse(value.Substring(0, slash), NumberStyles.Float, CultureInfo.InvariantCulture, out double numerator) &&
                    double.TryParse(value.Substring(slash + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out double denominator) &&
                    denominator > 0.0001)
                {
                    return numerator / denominator;
                }

                return 0.0;
            }

            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double rate) ? rate : 0.0;
        }

        private static string ResolveExecutable(string name)
        {
            string[] candidates =
            {
                "/opt/homebrew/bin/" + name,
                "/usr/local/bin/" + name,
                "/usr/bin/" + name
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                {
                    return candidates[i];
                }
            }

            return name;
        }
    }
}
#elif !browserwasm
namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Fallback video source used when the optional FFmpeg extension module is not part of the build.
    /// </summary>
    public sealed class NativeVideoSource : System.IDisposable
    {
        /// <summary>
        /// Gets or sets the value of the error
        /// </summary>
        public string Error { get; private set; } = "The optional FFmpeg module is not included in this build.";
        /// <summary>
        /// Gets or sets the value of the width
        /// </summary>
        public int Width { get; private set; }
        /// <summary>
        /// Gets or sets the value of the height
        /// </summary>
        public int Height { get; private set; }
        /// <summary>
        /// Gets or sets the value of the duration
        /// </summary>
        public double Duration { get; private set; }
        /// <summary>
        /// Gets or sets the value of the frame rate
        /// </summary>
        public double FrameRate { get; private set; }
        /// <summary>
        /// Gets or sets the value of the codec
        /// </summary>
        public string Codec { get; private set; } = string.Empty;

        /// <summary>
        /// Opens the path
        /// </summary>
        /// <param name="path">The path</param>
        /// <returns>The bool</returns>
        public bool Open(string path)
        {
            _ = path;
            return false;
        }

        /// <summary>
        /// Loads the seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The bool</returns>
        public bool Load(double seconds)
        {
            _ = seconds;
            return false;
        }

        /// <summary>
        /// Reads the frame
        /// </summary>
        /// <returns>The byte array</returns>
        public byte[] ReadFrame() => null;

        /// <summary>
        /// Disposes this instance
        /// </summary>
        public void Dispose()
        {
        }
    }
}
#endif
