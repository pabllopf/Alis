// --------------------------------------------------------------------------
//  File:OnlineContract.cs
//  Alis: GRANDMASTER CHESS - transport contract for future online play
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Threading.Tasks;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    ///     Optional boundary for a future online transport. The ALIS sample has no networking
    ///     backend, so no implementation is registered and the UI deliberately offers only local
    ///     play instead of simulating connectivity.
    /// </summary>
    public interface IMatchTransport
    {
        /// <summary>
        /// Gets the value of the is connected
        /// </summary>
        bool IsConnected { get; }
        /// <summary>
        /// Sends the move using the specified move
        /// </summary>
        /// <param name="move">The move</param>
        Task SendMoveAsync(ChessMove move);
        event Action<ChessMove> MoveReceived;
        event Action<string> PeerDisconnected;
    }

    /// <summary>
    /// The online capabilities class
    /// </summary>
    public static class OnlineCapabilities
    {
        /// <summary>
        /// Ises the available using the specified transport
        /// </summary>
        /// <param name="transport">The transport</param>
        /// <returns>The bool</returns>
        public static bool IsAvailable(IMatchTransport transport) => transport != null && transport.IsConnected;
        /// <summary>
        /// The unavailable message
        /// </summary>
        public const string UnavailableMessage = "Online multiplayer is not available: this ALIS sample has no network transport configured.";
    }
}
