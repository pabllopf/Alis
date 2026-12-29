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
        bool IsConnected { get; }
        Task SendMoveAsync(ChessMove move);
        event Action<ChessMove> MoveReceived;
        event Action<string> PeerDisconnected;
    }

    public static class OnlineCapabilities
    {
        public static bool IsAvailable(IMatchTransport transport) => transport != null && transport.IsConnected;
        public const string UnavailableMessage = "Online multiplayer is not available: this ALIS sample has no network transport configured.";
    }
}
