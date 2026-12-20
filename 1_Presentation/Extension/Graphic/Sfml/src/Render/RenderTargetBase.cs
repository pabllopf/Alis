// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RenderTargetBase.cs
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
using System.Runtime.InteropServices;
using Alis.Extension.Graphic.Sfml.Systems;

namespace Alis.Extension.Graphic.Sfml.Render
{
    /// <summary>
    ///     Shared drawing implementation for SFML render targets.
    /// </summary>
    public abstract class RenderTargetBase : ObjectBase
    {
        /// <summary>
        ///     Construct the render target from a pointer to the C library object.
        /// </summary>
        /// <param name="cPointer">Internal pointer to the object in the C library.</param>
        protected RenderTargetBase(IntPtr cPointer) : base(cPointer)
        {
        }

        /// <summary>
        ///     Draw a drawable object to the render-target, with default render states
        /// </summary>
        /// <param name="drawable">Object to draw</param>
        public void Draw(IDrawable drawable)
        {
            Draw(drawable, RenderStates.Default);
        }

        /// <summary>
        ///     Draw a drawable object to the render-target
        /// </summary>
        /// <param name="drawable">Object to draw</param>
        /// <param name="states">Render states to use for drawing</param>
        public void Draw(IDrawable drawable, RenderStates states)
        {
            drawable.Draw((IRenderTarget) this, states);
        }

        /// <summary>
        ///     Draw primitives defined by an array of vertices, with default render states
        /// </summary>
        /// <param name="vertices">Pointer to the vertices</param>
        /// <param name="type">Type of primitives to draw</param>
        public void Draw(Vertex[] vertices, PrimitiveType type)
        {
            Draw(vertices, type, RenderStates.Default);
        }

        /// <summary>
        ///     Draw primitives defined by an array of vertices
        /// </summary>
        /// <param name="vertices">Pointer to the vertices</param>
        /// <param name="type">Type of primitives to draw</param>
        /// <param name="states">Render states to use for drawing</param>
        public void Draw(Vertex[] vertices, PrimitiveType type, RenderStates states)
        {
            Draw(vertices, 0, (uint) vertices.Length, type, states);
        }

        /// <summary>
        ///     Draw primitives defined by a sub-array of vertices, with default render states
        /// </summary>
        /// <param name="vertices">Array of vertices to draw</param>
        /// <param name="start">Index of the first vertex to draw in the array</param>
        /// <param name="count">Number of vertices to draw</param>
        /// <param name="type">Type of primitives to draw</param>
        public void Draw(Vertex[] vertices, uint start, uint count, PrimitiveType type)
        {
            Draw(vertices, start, count, type, RenderStates.Default);
        }

        /// <summary>
        ///     Draw primitives defined by a sub-array of vertices
        /// </summary>
        /// <param name="vertices">Pointer to the vertices</param>
        /// <param name="start">Index of the first vertex to use in the array</param>
        /// <param name="count">Number of vertices to draw</param>
        /// <param name="type">Type of primitives to draw</param>
        /// <param name="states">Render states to use for drawing</param>
        public void Draw(Vertex[] vertices, uint start, uint count, PrimitiveType type, RenderStates states)
        {
            RenderStates.MarshalData marshaledStates = states.Marshal();

            GCHandle handle = GCHandle.Alloc(vertices, GCHandleType.Pinned);
            try
            {
                IntPtr vertexPtr = handle.AddrOfPinnedObject() + (int) (start * Marshal.SizeOf<Vertex>());
                DrawPrimitives(CPointer, vertexPtr, count, type, ref marshaledStates);
            }
            finally
            {
                handle.Free();
            }
        }

        /// <summary>
        ///     Invokes the native primitive drawing function for the concrete render target.
        /// </summary>
        /// <param name="cPointer">Pointer to the native render target.</param>
        /// <param name="vertexPtr">Pointer to the first vertex.</param>
        /// <param name="count">Number of vertices.</param>
        /// <param name="type">Type of primitives to draw.</param>
        /// <param name="states">Marshaled render states.</param>
        internal virtual void DrawPrimitives(IntPtr cPointer, IntPtr vertexPtr, uint count, PrimitiveType type,
            ref RenderStates.MarshalData states)
        {
            throw new NotSupportedException("Drawing primitives is not supported by this render target.");
        }
    }
}
