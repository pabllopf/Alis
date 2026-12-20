// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:Path.cs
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
using System.Text;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Dynamics;

namespace Alis.Core.Physic.Common
{
/// <summary>
///     Represents a Catmull-Rom spline path defined by control points.
///     This class is similar to Vertices but specifically designed for 
///     creating smooth curves using the Catmull-Rom spline algorithm.
///     The path can be either open or closed, and provides methods for 
///     evaluating points along the curve, getting normals, and manipulating
///     the control points.
///     
///     Catmull-Rom splines are a type of interpolating spline where the curve
///     passes through each control point. The curve is defined piecewise by
///     cubic polynomials between each pair of control points.
///     
///     Usage example:
///     <code>
///     var path = new Path();
///     path.Add(new Vector2F(0, 0));
///     path.Add(new Vector2F(10, 0));
///     path.Add(new Vector2F(10, 10));
///     path.Add(new Vector2F(0, 10));
///     path.Closed = true;
///     
///     // Get points along the path
///     var vertices = path.GetVertices(10);
///     </code>
/// </summary>
    public class Path
    {
/// <summary>
///     The backing field for <see cref="ControlPoints" />.
/// </summary>
        internal readonly List<Vector2F> _controlPoints;

/// <summary>
///     Gets the list of control points that define the Catmull-Rom spline curve.
///     These points determine the shape of the curve, with the curve passing
///     through each point except possibly the first and last in an open curve.
/// </summary>
        public IReadOnlyList<Vector2F> ControlPoints => _controlPoints;

/// <summary>
///     Gets or sets the delta time value used for calculations along the spline.
///     This value represents the time increment between control points and is
///     automatically updated when points are added or removed.
/// </summary>
        internal float _deltaT;

        /// <summary>
        ///     Initializes a new instance of the <see cref="Path" /> class.
        /// </summary>
        public Path() => _controlPoints = new List<Vector2F>();

        /// <summary>
        ///     Initializes a new instance of the <see cref="Path" /> class.
        /// </summary>
        /// <param name="vertices">The vertices to created the path from.</param>
        public Path(Vector2F[] vertices)
        {
            _controlPoints = new List<Vector2F>(vertices.Length);

            for (int i = 0; i < vertices.Length; i++)
            {
                Add(vertices[i]);
            }
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="Path" /> class.
        /// </summary>
        /// <param name="vertices">The vertices to created the path from.</param>
        public Path(IList<Vector2F> vertices)
        {
            _controlPoints = new List<Vector2F>(vertices.Count);
            for (int i = 0; i < vertices.Count; i++)
            {
                Add(vertices[i]);
            }
        }

        /// <summary>
        ///     True if the curve is closed.
        /// </summary>
        /// <value><c>true</c> if closed; otherwise, <c>false</c>.</value>
        public bool Closed { get; set; }

        /// <summary>
        ///     Gets the next index of a controlpoint
        /// </summary>
        /// <param name="index">The index.</param>
        /// <returns></returns>
        public int NextIndex(int index)
        {
            if (index == _controlPoints.Count - 1)
            {
                return 0;
            }

            return index + 1;
        }

        /// <summary>
        ///     Gets the previous index of a controlpoint
        /// </summary>
        /// <param name="index">The index.</param>
        /// <returns></returns>
        public int PreviousIndex(int index)
        {
            if (index == 0)
            {
                return _controlPoints.Count - 1;
            }

            return index - 1;
        }

        /// <summary>
        ///     Translates the control points by the specified vector.
        /// </summary>
        /// <param name="vector">The vector.</param>
        public void Translate(ref Vector2F vector)
        {
            for (int i = 0; i < _controlPoints.Count; i++)
            {
                _controlPoints[i] = _controlPoints[i] + vector;
            }
        }

        /// <summary>
        ///     Scales the control points by the specified vector.
        /// </summary>
        /// <param name="value">The Value.</param>
        public void Scale(ref Vector2F value)
        {
            for (int i = 0; i < _controlPoints.Count; i++)
            {
                _controlPoints[i] = _controlPoints[i] * value;
            }
        }

        /// <summary>
        ///     Rotate the control points by the defined value in radians.
        /// </summary>
        /// <param name="value">The amount to rotate by in radians.</param>
        public void Rotate(float value)
        {
            Complex rotation = Complex.FromAngle(value);

            for (int i = 0; i < _controlPoints.Count; i++)
            {
                _controlPoints[i] = Complex.Multiply(_controlPoints[i], ref rotation);
            }
        }

        /// <summary>
        ///     Returns the string
        /// </summary>
        /// <returns>The string</returns>
        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < _controlPoints.Count; i++)
            {
                builder.Append(_controlPoints[i].ToString());
                if (i < _controlPoints.Count - 1)
                {
                    builder.Append(" ");
                }
            }

            return builder.ToString();
        }

        /// <summary>
        ///     Returns a set of points defining the
        ///     curve with the specifed number of divisions
        ///     between each control point.
        /// </summary>
        /// <param name="divisions">Number of divisions between each control point.</param>
        /// <returns></returns>
        public Vertices GetVertices(int divisions)
        {
            Vertices verts = new Vertices();

            float timeStep = 1f / divisions;

            for (float i = 0; i < 1f; i += timeStep)
            {
                verts.Add(GetPosition(i));
            }

            return verts;
        }

        /// <summary>
        ///     Gets the position using the specified time
        /// </summary>
        /// <param name="time">The time</param>
        /// <exception cref="Exception">You need at least 2 control points to calculate a position.</exception>
        /// <returns>The temp</returns>
        public Vector2F GetPosition(float time)
        {
            if (_controlPoints.Count < 2)
            {
                throw new InvalidOperationException("You need at least 2 control points to calculate a position.");
            }

            return Closed ? GetClosedPosition(time) : GetOpenPosition(time);
        }

        /// <summary>
        /// Gets the closed position using the specified time
        /// </summary>
        /// <param name="time">The time</param>
        /// <returns>The temp</returns>
        private Vector2F GetClosedPosition(float time)
        {
            Add(_controlPoints[0]);

            _deltaT = 1f / (_controlPoints.Count - 1);

            int p = (int) (time / _deltaT);

            int p0 = WrapIndex(p - 1);
            int p1 = WrapIndex(p);
            int p2 = WrapIndex(p + 1);
            int p3 = WrapIndex(p + 2);

            float lt = (time - _deltaT * p) / _deltaT;

            CalcCatmullRom(_controlPoints[p0], _controlPoints[p1], _controlPoints[p2], _controlPoints[p3], lt, out Vector2F temp);

            RemoveAt(_controlPoints.Count - 1);

            return temp;
        }

        /// <summary>
        /// Gets the open position using the specified time
        /// </summary>
        /// <param name="time">The time</param>
        /// <returns>The temp</returns>
        private Vector2F GetOpenPosition(float time)
        {
            int p = (int) (time / _deltaT);

            int p0 = ClampIndex(p - 1);
            int p1 = ClampIndex(p);
            int p2 = ClampIndex(p + 1);
            int p3 = ClampIndex(p + 2);

            float lt = (time - _deltaT * p) / _deltaT;

            CalcCatmullRom(_controlPoints[p0], _controlPoints[p1], _controlPoints[p2], _controlPoints[p3], lt, out Vector2F temp);

            return temp;
        }

        /// <summary>
        /// Wraps the index using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The index</returns>
        internal int WrapIndex(int index)
        {
            int max = _controlPoints.Count - 1;
            if (index < 0) return index + max;
            if (index >= max) return index - max;
            return index;
        }

        /// <summary>
        /// Clamps the index using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The index</returns>
        internal int ClampIndex(int index)
        {
            int max = _controlPoints.Count - 1;
            if (index < 0) return 0;
            if (index >= max) return max;
            return index;
        }

        /// <summary>
        ///     Calcs the catmull rom using the specified p 0
        /// </summary>
        /// <param name="p0">The first control point.</param>
        /// <param name="p1">The second control point.</param>
        /// <param name="p2">The third control point.</param>
        /// <param name="p3">The fourth control point.</param>
        /// <param name="amount">The interpolation amount.</param>
        /// <param name="result">The interpolated position on the Catmull-Rom curve.</param>
        internal static void CalcCatmullRom(Vector2F p0, Vector2F p1, Vector2F p2, Vector2F p3, float amount, out Vector2F result)
        {
            double sqAmount = amount * amount;
            double cuAmount = sqAmount * amount;

            double x;
            double y;
            x = 2.0 * p1.X;
            y = 2.0 * p1.Y;
            x += (p2.X - p0.X) * amount;
            y += (p2.Y - p0.Y) * amount;
            x += (2.0 * p0.X - 5.0 * p1.X + 4.0 * p2.X - p3.X) * sqAmount;
            y += (2.0 * p0.Y - 5.0 * p1.Y + 4.0 * p2.Y - p3.Y) * sqAmount;
            x += (3.0 * p1.X - p0.X - 3.0 * p2.X + p3.X) * cuAmount;
            y += (3.0 * p1.Y - p0.Y - 3.0 * p2.Y + p3.Y) * cuAmount;
            x *= 0.5;
            y *= 0.5;

            result = new Vector2F((float) x, (float) y);
        }

        /// <summary>
        ///     Gets the normal for the given time.
        /// </summary>
        /// <param name="time">The time</param>
        /// <returns>The normal.</returns>
        public Vector2F GetPositionNormal(float time)
        {
            float offsetTime = time + 0.0001f;

            Vector2F a = GetPosition(time);
            Vector2F b = GetPosition(offsetTime);

            Vector2F output;

            Vector2F.Subtract(ref a, ref b, out Vector2F temp);

            output = new Vector2F(temp.Y, -temp.X);

            output.Normalize();

            return output;
        }

        /// <summary>
        ///     Adds the point
        /// </summary>
        /// <param name="point">The point</param>
        public void Add(Vector2F point)
        {
            _controlPoints.Add(point);
            _deltaT = 1f / (_controlPoints.Count - 1);
        }

        /// <summary>
        ///     Removes the point
        /// </summary>
        /// <param name="point">The point</param>
        public void Remove(Vector2F point)
        {
            _controlPoints.Remove(point);
            _deltaT = 1f / (_controlPoints.Count - 1);
        }

        /// <summary>
        ///     Removes the at using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        public void RemoveAt(int index)
        {
            _controlPoints.RemoveAt(index);
            _deltaT = 1f / (_controlPoints.Count - 1);
        }

        /// <summary>
        ///     Gets the length
        /// </summary>
        /// <returns>The length</returns>
        public float GetLength()
        {
            List<Vector2F> verts = GetVertices(_controlPoints.Count * 25);
            float length = 0;

            for (int i = 1; i < verts.Count; i++)
            {
                length += Vector2F.Distance(verts[i - 1], verts[i]);
            }

            if (Closed)
            {
                length += Vector2F.Distance(verts[_controlPoints.Count - 1], verts[0]);
            }

            return length;
        }

        /// <summary>
        ///     Subdivides the evenly using the specified divisions
        /// </summary>
        /// <param name="divisions">The divisions</param>
        /// <returns>The verts</returns>
        public List<Vector3F> SubdivideEvenly(int divisions)
        {
            List<Vector3F> verts = new List<Vector3F>();

            float length = GetLength();

            float deltaLength = length / divisions + 0.001f;
            float t = 0.000f;

            Vector2F start = _controlPoints[0];
            Vector2F end = GetPosition(t);

            while (deltaLength * 0.5f >= Vector2F.Distance(start, end))
            {
                end = GetPosition(t);
                t += 0.0001f;

                if (t >= 1f)
                {
                    break;
                }
            }

            start = end;

            for (int i = 1; i < divisions; i++)
            {
                Vector2F normal = GetPositionNormal(t);
                float angle = (float) Math.Atan2(normal.Y, normal.X);

                verts.Add(new Vector3F(end.X, end.Y, angle));

                while (deltaLength >= Vector2F.Distance(start, end))
                {
                    end = GetPosition(t);
                    t += 0.00001f;

                    if (t >= 1f)
                    {
                        break;
                    }
                }

                if (t >= 1f)
                {
                    break;
                }

                start = end;
            }

            return verts;
        }

        /// <summary>
        ///     Subdivides the path evenly and writes the resulting points into the supplied destination span.
        /// </summary>
        /// <param name="divisions">The number of divisions.</param>
        /// <param name="destination">The destination span for subdivided points.</param>
        /// <returns>The total number of produced points.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public int SubdivideEvenly(int divisions, Span<Vector3F> destination)
        {
            float length = GetLength();
            float deltaLength = length / divisions + 0.001f;
            float t = 0.000f;

            Vector2F start = _controlPoints[0];
            Vector2F end = GetPosition(t);

            while (deltaLength * 0.5f >= Vector2F.Distance(start, end))
            {
                end = GetPosition(t);
                t += 0.0001f;

                if (t >= 1f)
                {
                    break;
                }
            }

            start = end;
            int count = 0;

            for (int i = 1; i < divisions; i++)
            {
                Vector2F normal = GetPositionNormal(t);
                float angle = (float) Math.Atan2(normal.Y, normal.X);

                if (count < destination.Length)
                {
                    destination[count] = new Vector3F(end.X, end.Y, angle);
                }
                count++;

                while (deltaLength >= Vector2F.Distance(start, end))
                {
                    end = GetPosition(t);
                    t += 0.00001f;

                    if (t >= 1f)
                    {
                        break;
                    }
                }

                if (t >= 1f)
                {
                    break;
                }

                start = end;
            }

            return count;
        }
    }
}