// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:TrapezoidalMap.cs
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
using System.ComponentModel;

namespace Alis.Core.Physic.Common.Decomposition.Seidel
{
    /// <summary>
    ///     The trapezoidal map class
    /// </summary>
    internal class TrapezoidalMap
    {
        // AABB margin
        /// <summary>
        ///     The margin
        /// </summary>
        internal readonly float _margin;

        // Trapezoid container
        /// <summary>
        ///     The map
        /// </summary>
        public readonly HashSet<Trapezoid> Map;

        // Bottom segment that spans multiple trapezoids
        /// <summary>
        ///     The cross
        /// </summary>
        private Edge _bCross;

        // Top segment that spans multiple trapezoids
        /// <summary>
        ///     The cross
        /// </summary>
        private Edge _cross;

        /// <summary>
        ///     Initializes a new instance of the <see cref="TrapezoidalMap" /> class
        /// </summary>
        public TrapezoidalMap()
        {
            Map = new HashSet<Trapezoid>();
            _margin = 50.0f;
            _bCross = null;
            _cross = null;
        }

        /// <summary>
        ///     Clears this instance
        /// </summary>
        public void Clear()
        {
            _bCross = null;
            _cross = null;
        }

        // Case 1: segment completely enclosed by trapezoid
        //         break trapezoid into 4 smaller trapezoids
        /// <summary>
        ///     Cases the 1 using the specified t
        /// </summary>
        /// <param name="t">The </param>
        /// <param name="e">The </param>
        /// <returns>The trapezoids</returns>
        public static Trapezoid[] Case1(Trapezoid t, Edge e)
        {
            Trapezoid[] trapezoids = new Trapezoid[4];
            Case1(t, e, trapezoids);
            return trapezoids;
        }

        /// <summary>
        ///     Handles case 1 and writes the resulting trapezoids into the supplied destination span.
        /// </summary>
        /// <param name="t">The source trapezoid.</param>
        /// <param name="e">The splitting edge.</param>
        /// <param name="trapezoids">The destination span for the resulting trapezoids.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static void Case1(Trapezoid t, Edge e, Span<Trapezoid> trapezoids)
        {
            Trapezoid first = new Trapezoid(t.LeftPoint, e.P, t.Top, t.Bottom);
            Trapezoid second = new Trapezoid(e.P, e.Q, t.Top, e);
            Trapezoid third = new Trapezoid(e.P, e.Q, e, t.Bottom);
            Trapezoid fourth = new Trapezoid(e.Q, t.RightPoint, t.Top, t.Bottom);

            first.UpdateLeft(t.UpperLeft, t.LowerLeft);
            second.UpdateLeftRight(first, null, fourth, null);
            third.UpdateLeftRight(null, first, null, fourth);
            fourth.UpdateRight(t.UpperRight, t.LowerRight);

            WriteTrapezoids(trapezoids, first, second, third, fourth);
        }

        // Case 2: Trapezoid contains point p, q lies outside
        //         break trapezoid into 3 smaller trapezoids
        /// <summary>
        ///     Cases the 2 using the specified t
        /// </summary>
        /// <param name="t">The </param>
        /// <param name="e">The </param>
        /// <returns>The trapezoids</returns>
        public Trapezoid[] Case2(Trapezoid t, Edge e)
        {
            Trapezoid[] trapezoids = new Trapezoid[3];
            Case2(t, e, trapezoids);
            return trapezoids;
        }

        /// <summary>
        ///     Handles case 2 and writes the resulting trapezoids into the supplied destination span.
        /// </summary>
        /// <param name="t">The source trapezoid.</param>
        /// <param name="e">The splitting edge.</param>
        /// <param name="trapezoids">The destination span for the resulting trapezoids.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void Case2(Trapezoid t, Edge e, Span<Trapezoid> trapezoids)
        {
            Point rp;
            if (Math.Abs(e.Q.X - t.RightPoint.X) < float.Epsilon)
            {
                rp = e.Q;
            }
            else
            {
                rp = t.RightPoint;
            }

            Trapezoid first = new Trapezoid(t.LeftPoint, e.P, t.Top, t.Bottom);
            Trapezoid second = new Trapezoid(e.P, rp, t.Top, e);
            Trapezoid third = new Trapezoid(e.P, rp, e, t.Bottom);

            first.UpdateLeft(t.UpperLeft, t.LowerLeft);
            second.UpdateLeftRight(first, null, t.UpperRight, null);
            third.UpdateLeftRight(null, first, null, t.LowerRight);

            _bCross = t.Bottom;
            _cross = t.Top;

            e.Above = second;
            e.Below = third;

            WriteTrapezoids(trapezoids, first, second, third);
        }

        // Case 3: Trapezoid is bisected
        /// <summary>
        ///     Cases the 3 using the specified t
        /// </summary>
        /// <param name="t">The </param>
        /// <param name="e">The </param>
        /// <returns>The trapezoids</returns>
        public Trapezoid[] Case3(Trapezoid t, Edge e)
        {
            Trapezoid[] trapezoids = new Trapezoid[2];
            Case3(t, e, trapezoids);
            return trapezoids;
        }

        /// <summary>
        ///     Handles case 3 and writes the resulting trapezoids into the supplied destination span.
        /// </summary>
        /// <param name="t">The source trapezoid.</param>
        /// <param name="e">The splitting edge.</param>
        /// <param name="trapezoids">The destination span for the resulting trapezoids.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void Case3(Trapezoid t, Edge e, Span<Trapezoid> trapezoids)
        {
            Point lp;
            if (Math.Abs(e.P.X - t.LeftPoint.X) < float.Epsilon)
            {
                lp = e.P;
            }
            else
            {
                lp = t.LeftPoint;
            }

            Point rp;
            if (Math.Abs(e.Q.X - t.RightPoint.X) < float.Epsilon)
            {
                rp = e.Q;
            }
            else
            {
                rp = t.RightPoint;
            }

            Trapezoid first;
            if (_cross == t.Top)
            {
                first = t.UpperLeft;
                first.UpdateRight(t.UpperRight, null);
                first.RightPoint = rp;
            }
            else
            {
                first = new Trapezoid(lp, rp, t.Top, e);
                first.UpdateLeftRight(t.UpperLeft, e.Above, t.UpperRight, null);
            }

            Trapezoid second;
            if (_bCross == t.Bottom)
            {
                second = t.LowerLeft;
                second.UpdateRight(null, t.LowerRight);
                second.RightPoint = rp;
            }
            else
            {
                second = new Trapezoid(lp, rp, e, t.Bottom);
                second.UpdateLeftRight(e.Below, t.LowerLeft, null, t.LowerRight);
            }

            _bCross = t.Bottom;
            _cross = t.Top;

            e.Above = first;
            e.Below = second;

            WriteTrapezoids(trapezoids, first, second);
        }

        // Case 4: Trapezoid contains point q, p lies outside
        //         break trapezoid into 3 smaller trapezoids
        /// <summary>
        ///     Cases the 4 using the specified t
        /// </summary>
        /// <param name="t">The </param>
        /// <param name="e">The </param>
        /// <returns>The trapezoids</returns>
        public Trapezoid[] Case4(Trapezoid t, Edge e)
        {
            Trapezoid[] trapezoids = new Trapezoid[3];
            Case4(t, e, trapezoids);
            return trapezoids;
        }

        /// <summary>
        ///     Handles case 4 and writes the resulting trapezoids into the supplied destination span.
        /// </summary>
        /// <param name="t">The source trapezoid.</param>
        /// <param name="e">The splitting edge.</param>
        /// <param name="trapezoids">The destination span for the resulting trapezoids.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void Case4(Trapezoid t, Edge e, Span<Trapezoid> trapezoids)
        {
            Point lp;
            if (Math.Abs(e.P.X - t.LeftPoint.X) < float.Epsilon)
            {
                lp = e.P;
            }
            else
            {
                lp = t.LeftPoint;
            }

            Trapezoid first;
            if (_cross == t.Top)
            {
                first = t.UpperLeft;
                first.RightPoint = e.Q;
            }
            else
            {
                first = new Trapezoid(lp, e.Q, t.Top, e);
                first.UpdateLeft(t.UpperLeft, e.Above);
            }

            Trapezoid second;
            if (_bCross == t.Bottom)
            {
                second = t.LowerLeft;
                second.RightPoint = e.Q;
            }
            else
            {
                second = new Trapezoid(lp, e.Q, e, t.Bottom);
                second.UpdateLeft(e.Below, t.LowerLeft);
            }

            Trapezoid third = new Trapezoid(e.Q, t.RightPoint, t.Top, t.Bottom);
            third.UpdateLeftRight(first, second, t.UpperRight, t.LowerRight);

            WriteTrapezoids(trapezoids, first, second, third);
        }

        /// <summary>
        ///     Writes up to four trapezoids into the supplied destination span.
        /// </summary>
        /// <param name="destination">The destination span.</param>
        /// <param name="first">The first trapezoid.</param>
        /// <param name="second">The second trapezoid.</param>
        /// <param name="third">The optional third trapezoid.</param>
        /// <param name="fourth">The optional fourth trapezoid.</param>
        private static void WriteTrapezoids(Span<Trapezoid> destination, Trapezoid first, Trapezoid second, Trapezoid third = null, Trapezoid fourth = null)
        {
            if (destination.Length > 0)
            {
                destination[0] = first;
            }
            if (destination.Length > 1)
            {
                destination[1] = second;
            }
            if (third != null && destination.Length > 2)
            {
                destination[2] = third;
            }
            if (fourth != null && destination.Length > 3)
            {
                destination[3] = fourth;
            }
        }

        // Create an AABB around segments
        /// <summary>
        ///     Boundings the box using the specified edges
        /// </summary>
        /// <param name="edges">The edges</param>
        /// <returns>The trapezoid</returns>
        public Trapezoid BoundingBox(List<Edge> edges)
        {
            Point max = edges[0].P + _margin;
            Point min = edges[0].Q - _margin;

            foreach (Edge e in edges)
            {
                UpdateMax(e, ref max, _margin);
                UpdateMin(e, ref min, _margin);
            }

            Edge top = new Edge(new Point(min.X, max.Y), new Point(max.X, max.Y));
            Edge bottom = new Edge(new Point(min.X, min.Y), new Point(max.X, min.Y));
            Point left = bottom.P;
            Point right = top.Q;

            return new Trapezoid(left, right, top, bottom);
        }

        /// <summary>
        /// Updates the max using the specified e
        /// </summary>
        /// <param name="e">The </param>
        /// <param name="max">The max</param>
        /// <param name="margin">The margin</param>
        private static void UpdateMax(Edge e, ref Point max, float margin)
        {
            if (e.P.X > max.X)
            {
                max = new Point(e.P.X + margin, max.Y);
            }

            if (e.P.Y > max.Y)
            {
                max = new Point(max.X, e.P.Y + margin);
            }

            if (e.Q.X > max.X)
            {
                max = new Point(e.Q.X + margin, max.Y);
            }

            if (e.Q.Y > max.Y)
            {
                max = new Point(max.X, e.Q.Y + margin);
            }
        }

        /// <summary>
        /// Updates the min using the specified e
        /// </summary>
        /// <param name="e">The </param>
        /// <param name="min">The min</param>
        /// <param name="margin">The margin</param>
        private static void UpdateMin(Edge e, ref Point min, float margin)
        {
            if (e.P.X < min.X)
            {
                min = new Point(e.P.X - margin, min.Y);
            }

            if (e.P.Y < min.Y)
            {
                min = new Point(min.X, e.P.Y - margin);
            }

            if (e.Q.X < min.X)
            {
                min = new Point(e.Q.X - margin, min.Y);
            }

            if (e.Q.Y < min.Y)
            {
                min = new Point(min.X, e.Q.Y - margin);
            }
        }
    }
}