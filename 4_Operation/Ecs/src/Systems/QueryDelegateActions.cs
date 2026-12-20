// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:QueryDelegateActions.cs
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

using Alis.Core.Aspect.Fluent.Components;

namespace Alis.Core.Ecs.Systems
{
    /// <summary>
    ///     Adapts a query delegate to <see cref="IAction{TArg}" />.
    /// </summary>
    internal readonly struct QueryDelegateAction<T> : IAction<T>
    {
        /// <summary>
        /// The action
        /// </summary>
        private readonly QueryDelegates.Query<T> _action;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryDelegateAction"/> class
        /// </summary>
        /// <param name="action">The action</param>
        public QueryDelegateAction(QueryDelegates.Query<T> action) => _action = action;

        /// <summary>
        /// Runs the arg
        /// </summary>
        /// <param name="arg">The arg</param>
        public void Run(ref T arg) => _action(ref arg);
    }

    /// <summary>
    ///     Adapts a query delegate to <see cref="IAction{TArg1,TArg2}" />.
    /// </summary>
    internal readonly struct QueryDelegateAction<T1, T2> : IAction<T1, T2>
    {
        /// <summary>
        /// The action
        /// </summary>
        private readonly QueryDelegates.Query<T1, T2> _action;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryDelegateAction"/> class
        /// </summary>
        /// <param name="action">The action</param>
        public QueryDelegateAction(QueryDelegates.Query<T1, T2> action) => _action = action;

        /// <summary>
        /// Runs the arg 1
        /// </summary>
        /// <param name="arg1">The arg</param>
        /// <param name="arg2">The arg</param>
        public void Run(ref T1 arg1, ref T2 arg2) => _action(ref arg1, ref arg2);
    }

    /// <summary>
    ///     Adapts a query delegate to <see cref="IAction{TArg1,TArg2,TArg3}" />.
    /// </summary>
    internal readonly struct QueryDelegateAction<T1, T2, T3> : IAction<T1, T2, T3>
    {
        /// <summary>
        /// The action
        /// </summary>
        private readonly QueryDelegates.Query<T1, T2, T3> _action;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryDelegateAction"/> class
        /// </summary>
        /// <param name="action">The action</param>
        public QueryDelegateAction(QueryDelegates.Query<T1, T2, T3> action) => _action = action;

        /// <summary>
        /// Runs the arg 1
        /// </summary>
        /// <param name="arg1">The arg</param>
        /// <param name="arg2">The arg</param>
        /// <param name="arg3">The arg</param>
        public void Run(ref T1 arg1, ref T2 arg2, ref T3 arg3) => _action(ref arg1, ref arg2, ref arg3);
    }

    /// <summary>
    ///     Adapts a query delegate to <see cref="IAction{TArg1,TArg2,TArg3,TArg4}" />.
    /// </summary>
    internal readonly struct QueryDelegateAction<T1, T2, T3, T4> : IAction<T1, T2, T3, T4>
    {
        /// <summary>
        /// The action
        /// </summary>
        private readonly QueryDelegates.Query<T1, T2, T3, T4> _action;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryDelegateAction"/> class
        /// </summary>
        /// <param name="action">The action</param>
        public QueryDelegateAction(QueryDelegates.Query<T1, T2, T3, T4> action) => _action = action;

        /// <summary>
        /// Runs the arg 1
        /// </summary>
        /// <param name="arg1">The arg</param>
        /// <param name="arg2">The arg</param>
        /// <param name="arg3">The arg</param>
        /// <param name="arg4">The arg</param>
        public void Run(ref T1 arg1, ref T2 arg2, ref T3 arg3, ref T4 arg4) =>
            _action(ref arg1, ref arg2, ref arg3, ref arg4);
    }

    /// <summary>
    ///     Adapts a query delegate to <see cref="IAction{TArg1,TArg2,TArg3,TArg4,TArg5}" />.
    /// </summary>
    internal readonly struct QueryDelegateAction<T1, T2, T3, T4, T5> : IAction<T1, T2, T3, T4, T5>
    {
        /// <summary>
        /// The action
        /// </summary>
        private readonly QueryDelegates.Query<T1, T2, T3, T4, T5> _action;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryDelegateAction"/> class
        /// </summary>
        /// <param name="action">The action</param>
        public QueryDelegateAction(QueryDelegates.Query<T1, T2, T3, T4, T5> action) => _action = action;

        /// <summary>
        /// Runs the arg 1
        /// </summary>
        /// <param name="arg1">The arg</param>
        /// <param name="arg2">The arg</param>
        /// <param name="arg3">The arg</param>
        /// <param name="arg4">The arg</param>
        /// <param name="arg5">The arg</param>
        public void Run(ref T1 arg1, ref T2 arg2, ref T3 arg3, ref T4 arg4, ref T5 arg5) =>
            _action(ref arg1, ref arg2, ref arg3, ref arg4, ref arg5);
    }

    /// <summary>
    ///     Adapts a query delegate to <see cref="IAction{TArg1,TArg2,TArg3,TArg4,TArg5,TArg6}" />.
    /// </summary>
    internal readonly struct QueryDelegateAction<T1, T2, T3, T4, T5, T6> : IAction<T1, T2, T3, T4, T5, T6>
    {
        /// <summary>
        /// The action
        /// </summary>
        private readonly QueryDelegates.Query<T1, T2, T3, T4, T5, T6> _action;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryDelegateAction"/> class
        /// </summary>
        /// <param name="action">The action</param>
        public QueryDelegateAction(QueryDelegates.Query<T1, T2, T3, T4, T5, T6> action) => _action = action;

        /// <summary>
        /// Runs the arg 1
        /// </summary>
        /// <param name="arg1">The arg</param>
        /// <param name="arg2">The arg</param>
        /// <param name="arg3">The arg</param>
        /// <param name="arg4">The arg</param>
        /// <param name="arg5">The arg</param>
        /// <param name="arg6">The arg</param>
        public void Run(ref T1 arg1, ref T2 arg2, ref T3 arg3, ref T4 arg4, ref T5 arg5, ref T6 arg6) =>
            _action(ref arg1, ref arg2, ref arg3, ref arg4, ref arg5, ref arg6);
    }

    /// <summary>
    ///     Adapts a query delegate to <see cref="IAction{TArg1,TArg2,TArg3,TArg4,TArg5,TArg6,TArg7}" />.
    /// </summary>
    internal readonly struct QueryDelegateAction<T1, T2, T3, T4, T5, T6, T7> : IAction<T1, T2, T3, T4, T5, T6, T7>
    {
        /// <summary>
        /// The action
        /// </summary>
        private readonly QueryDelegates.Query<T1, T2, T3, T4, T5, T6, T7> _action;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryDelegateAction"/> class
        /// </summary>
        /// <param name="action">The action</param>
        public QueryDelegateAction(QueryDelegates.Query<T1, T2, T3, T4, T5, T6, T7> action) => _action = action;

        /// <summary>
        /// Runs the arg 1
        /// </summary>
        /// <param name="arg1">The arg</param>
        /// <param name="arg2">The arg</param>
        /// <param name="arg3">The arg</param>
        /// <param name="arg4">The arg</param>
        /// <param name="arg5">The arg</param>
        /// <param name="arg6">The arg</param>
        /// <param name="arg7">The arg</param>
        public void Run(ref T1 arg1, ref T2 arg2, ref T3 arg3, ref T4 arg4, ref T5 arg5, ref T6 arg6, ref T7 arg7) =>
            _action(ref arg1, ref arg2, ref arg3, ref arg4, ref arg5, ref arg6, ref arg7);
    }

    /// <summary>
    ///     Adapts a query delegate to <see cref="IAction{TArg1,TArg2,TArg3,TArg4,TArg5,TArg6,TArg7,TArg8}" />.
    /// </summary>
    internal readonly struct QueryDelegateAction<T1, T2, T3, T4, T5, T6, T7, T8> : IAction<T1, T2, T3, T4, T5, T6, T7, T8>
    {
        /// <summary>
        /// The action
        /// </summary>
        private readonly QueryDelegates.Query<T1, T2, T3, T4, T5, T6, T7, T8> _action;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryDelegateAction"/> class
        /// </summary>
        /// <param name="action">The action</param>
        public QueryDelegateAction(QueryDelegates.Query<T1, T2, T3, T4, T5, T6, T7, T8> action) => _action = action;

        /// <summary>
        /// Runs the arg 1
        /// </summary>
        /// <param name="arg1">The arg</param>
        /// <param name="arg2">The arg</param>
        /// <param name="arg3">The arg</param>
        /// <param name="arg4">The arg</param>
        /// <param name="arg5">The arg</param>
        /// <param name="arg6">The arg</param>
        /// <param name="arg7">The arg</param>
        /// <param name="arg8">The arg</param>
        public void Run(ref T1 arg1, ref T2 arg2, ref T3 arg3, ref T4 arg4, ref T5 arg5, ref T6 arg6, ref T7 arg7,
            ref T8 arg8) => _action(ref arg1, ref arg2, ref arg3, ref arg4, ref arg5, ref arg6, ref arg7, ref arg8);
    }
}
