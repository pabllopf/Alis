#if !NETSTANDARD2_0
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers the local HTTP MCP server request handling branches such as path validation,
    ///     OPTIONS, DELETE, method rejection, accepted notifications and payload limits.
    /// </summary>
    public class McpHttpServerCoverageTests
    {
        /// <summary>
        ///     Reserves and releases a loopback TCP port for the local listener.
        /// </summary>
        private static int GetFreePort()
        {
            TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint) listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        /// <summary>
        ///     Verifies handling of supported paths, HTTP methods, notifications, size limits
        ///     and repeated Start calls on a loopback listener.
        /// </summary>
        [Fact]
        public async Task HttpServer_HandlesPathsMethodsNotificationsAndPayloadLimit()
        {
            int port = GetFreePort();
            McpServer server = new McpServer(new McpToolRegistry());
            using McpHttpServer http = new McpHttpServer(server, "127.0.0.1", port, string.Empty);
            try
            {
                Assert.True(http.Start(out string startError), startError);
                Assert.True(http.IsRunning);
                Assert.True(http.Start(out string secondError), secondError);

                using HttpClient client = new HttpClient
                {
                    BaseAddress = new Uri("http://127.0.0.1:" + port + "/")
                };

                using HttpResponseMessage notFound = await client.GetAsync("other");
                Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);

                using HttpRequestMessage options = new HttpRequestMessage(HttpMethod.Options, "mcp");
                using HttpResponseMessage optionsResponse = await client.SendAsync(options);
                Assert.Equal(HttpStatusCode.NoContent, optionsResponse.StatusCode);

                using HttpResponseMessage getResponse = await client.GetAsync("mcp");
                Assert.Equal(HttpStatusCode.MethodNotAllowed, getResponse.StatusCode);

                using HttpRequestMessage delete = new HttpRequestMessage(HttpMethod.Delete, "mcp");
                using HttpResponseMessage deleteResponse = await client.SendAsync(delete);
                Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
                Assert.Contains("ok", await deleteResponse.Content.ReadAsStringAsync());

                using StringContent notification = new StringContent(
                    "{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}",
                    Encoding.UTF8, "application/json");
                using HttpResponseMessage notificationResponse = await client.PostAsync("mcp/", notification);
                Assert.Equal(HttpStatusCode.Accepted, notificationResponse.StatusCode);

                using StringContent ping = new StringContent(
                    "{\"jsonrpc\":\"2.0\",\"id\":7,\"method\":\"ping\"}",
                    Encoding.UTF8, "application/json");
                using HttpResponseMessage pingResponse = await client.PostAsync("mcp/", ping);
                Assert.Equal(HttpStatusCode.OK, pingResponse.StatusCode);
                Assert.Contains("\"result\"", await pingResponse.Content.ReadAsStringAsync());

                using StringContent rootPing = new StringContent(
                    "{\"jsonrpc\":\"2.0\",\"id\":8,\"method\":\"ping\"}",
                    Encoding.UTF8, "application/json");
                using HttpResponseMessage rootResponse = await client.PostAsync(string.Empty, rootPing);
                Assert.Equal(HttpStatusCode.OK, rootResponse.StatusCode);

                using TcpClient raw = new TcpClient();
                await raw.ConnectAsync(IPAddress.Loopback, port);
                using NetworkStream stream = raw.GetStream();
                string headers = "POST /mcp HTTP/1.1\r\nHost: 127.0.0.1:" + port +
                                 "\r\nContent-Type: application/json\r\nContent-Length: 8388609\r\nConnection: close\r\n\r\nx";
                byte[] headerBytes = Encoding.ASCII.GetBytes(headers);
                await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
                await stream.FlushAsync();
                using StreamReader reader = new StreamReader(stream, Encoding.ASCII);
                string statusLine = await reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5));
                Assert.NotNull(statusLine);
                Assert.Contains("413", statusLine);

                Assert.True(http.RequestsHandled >= 6);
            }
            finally
            {
                http.Stop();
            }
        }
    }
}
#endif
