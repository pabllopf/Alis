using System.Net.Http;
using System.Threading;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>
    ///     Synchronous HTTP send helper shared by the agent chat client and MCP HTTP transport.
    ///     Uses the native synchronous <see cref="HttpClient.Send" /> API on modern targets so
    ///     callers do not block on an incomplete <see cref="System.Threading.Tasks.Task{TResult}" />
    ///     while the request or response is disposed.
    /// </summary>
    internal static class AgentHttp
    {
        /// <summary>Sends one HTTP request synchronously and completes before returning.</summary>
        internal static HttpResponseMessage Send(HttpClient client, HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
#if NET5_0_OR_GREATER
            return client.Send(request, cancellationToken);
#else
            return client.SendAsync(request, cancellationToken).GetAwaiter().GetResult();
#endif
        }
    }
}
