// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PathManager.cs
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
using System.Buffers;
using System.Collections.Generic;
using System.ComponentModel;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Collisions.Shapes;
using Alis.Core.Physic.Common.Decomposition;
using Alis.Core.Physic.Dynamics;
using Alis.Core.Physic.Dynamics.Joints;

namespace Alis.Core.Physic.Common
{
    /// <summary>
    ///     An easy to use manager for creating paths.
    /// </summary>
    public static class PathManager
    {
        /// <summary>
        ///     The link type enum
        /// </summary>
        public enum LinkType
        {
            /// <summary>
            ///     The revolute link type
            /// </summary>
            Revolute,

            /// <summary>
            ///     The slider link type
            /// </summary>
            Slider
        }


        

        /// <summary>
        ///     Convert a path into a set of edges and attaches them to the specified body.
        ///     Note: use only for static edges.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <param name="body">The body.</param>
        /// <param name="subdivisions">The subdivisions.</param>
        public static void ConvertPathToEdges(Path path, Body body, int subdivisions)
        {
            Vertices verts = path.GetVertices(subdivisions);

            if (path.Closed)
            {
                ChainShape chain = new ChainShape(verts, true);
                body.CreateFixture(chain);
            }
            else
            {
                for (int i = 1; i < verts.Count; i++)
                {
                    body.CreateFixture(new EdgeShape(verts[i], verts[i - 1]));
                }
            }
        }

        /// <summary>
        ///     Convert a closed path into a polygon.
        ///     Convex decomposition is automatically performed.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <param name="body">The body.</param>
        /// <param name="density">The density.</param>
        /// <param name="subdivisions">The subdivisions.</param>
        public static void ConvertPathToPolygon(Path path, Body body, float density, int subdivisions)
        {
            if (!path.Closed)
            {
                throw new InvalidOperationException("The path must be closed to convert to a polygon.");
            }

            List<Vector2F> verts = path.GetVertices(subdivisions);

            List<Vertices> decomposedVerts = Triangulate.ConvexPartition(new Vertices(verts), TriangulationAlgorithm.Bayazit);

            foreach (Vertices item in decomposedVerts)
            {
                body.CreateFixture(new PolygonShape(item, density));
            }
        }

        /// <summary>
        ///     Duplicates the given Body along the given path for approximatly the given copies.
        /// </summary>
        /// <param name="worldPhysic">The world.</param>
        /// <param name="path">The path.</param>
        /// <param name="shapes">The shapes.</param>
        /// <param name="type">The type.</param>
        /// <param name="copies">The copies.</param>
        /// <param name="userData"></param>
        /// <returns></returns>
        public static List<Body> EvenlyDistributeShapesAlongPath(WorldPhysic worldPhysic, Path path, IEnumerable<Shape> shapes, BodyType type, int copies, object userData = null)
        {
            List<Vector3F> centers = path.SubdivideEvenly(copies);
            List<Body> bodyList = new List<Body>();

            for (int i = 0; i < centers.Count; i++)
            {
                Body b = worldPhysic.CreateBody();

                b.GetBodyType = type;
                b.Position = new Vector2F(centers[i].X, centers[i].Y);
                b.Rotation = centers[i].Z;
                b.Tag = userData;

                foreach (Shape shape in shapes)
                {
                    b.CreateFixture(shape);
                }

                bodyList.Add(b);
            }

            return bodyList;
        }


        /// <summary>
        ///     Duplicates the given Body along the given path for approximatly the given copies.
        /// </summary>
        /// <param name="worldPhysic">The world.</param>
        /// <param name="path">The path.</param>
        /// <param name="shape">The shape.</param>
        /// <param name="type">The type.</param>
        /// <param name="copies">The copies.</param>
        /// <param name="userData">The user data.</param>
        /// <returns></returns>
        public static List<Body> EvenlyDistributeShapesAlongPath(WorldPhysic worldPhysic, Path path, Shape shape, BodyType type, int copies, object userData = null)
        {
            List<Shape> shapes = new List<Shape>(1);
            shapes.Add(shape);

            return EvenlyDistributeShapesAlongPath(worldPhysic, path, shapes, type, copies, userData);
        }

        /// <summary>
        ///     Duplicates the given bodies along the path and writes created bodies into the destination span.
        /// </summary>
        /// <param name="worldPhysic">The world.</param>
        /// <param name="path">The path.</param>
        /// <param name="shapes">The shapes.</param>
        /// <param name="type">The body type.</param>
        /// <param name="copies">The number of copies.</param>
        /// <param name="destination">The destination span for created bodies.</param>
        /// <param name="userData">The optional user data.</param>
        /// <returns>The total number of created bodies.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static int EvenlyDistributeShapesAlongPath(WorldPhysic worldPhysic, Path path, IEnumerable<Shape> shapes, BodyType type, int copies, Span<Body> destination, object userData = null)
        {
            int capacity = copies > 1 ? copies - 1 : 0;
            Vector3F[] rented = ArrayPool<Vector3F>.Shared.Rent(capacity);
            try
            {
                int centerCount = path.SubdivideEvenly(copies, rented);
                int created = 0;
                for (int i = 0; i < centerCount; i++)
                {
                    Body b = worldPhysic.CreateBody();
                    b.GetBodyType = type;
                    b.Position = new Vector2F(rented[i].X, rented[i].Y);
                    b.Rotation = rented[i].Z;
                    b.Tag = userData;

                    foreach (Shape shape in shapes)
                    {
                        b.CreateFixture(shape);
                    }

                    if (created < destination.Length)
                    {
                        destination[created] = b;
                    }
                    created++;
                }

                return created;
            }
            finally
            {
                ArrayPool<Vector3F>.Shared.Return(rented);
            }
        }

        /// <summary>
        ///     Duplicates the given body along the path and writes created bodies into the destination span.
        /// </summary>
        /// <param name="worldPhysic">The world.</param>
        /// <param name="path">The path.</param>
        /// <param name="shape">The shape.</param>
        /// <param name="type">The body type.</param>
        /// <param name="copies">The number of copies.</param>
        /// <param name="destination">The destination span for created bodies.</param>
        /// <param name="userData">The optional user data.</param>
        /// <returns>The total number of created bodies.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static int EvenlyDistributeShapesAlongPath(WorldPhysic worldPhysic, Path path, Shape shape, BodyType type, int copies, Span<Body> destination, object userData = null)
        {
            int capacity = copies > 1 ? copies - 1 : 0;
            Vector3F[] rented = ArrayPool<Vector3F>.Shared.Rent(capacity);
            try
            {
                int centerCount = path.SubdivideEvenly(copies, rented);
                int created = 0;
                for (int i = 0; i < centerCount; i++)
                {
                    Body b = worldPhysic.CreateBody();
                    b.GetBodyType = type;
                    b.Position = new Vector2F(rented[i].X, rented[i].Y);
                    b.Rotation = rented[i].Z;
                    b.Tag = userData;
                    b.CreateFixture(shape);

                    if (created < destination.Length)
                    {
                        destination[created] = b;
                    }
                    created++;
                }

                return created;
            }
            finally
            {
                ArrayPool<Vector3F>.Shared.Return(rented);
            }
        }

        /// <summary>
        ///     Moves the given body along the defined path.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <param name="body">The body.</param>
        /// <param name="time">The time.</param>
        /// <param name="strength">The strength.</param>
        /// <param name="timeStep">The time step.</param>
        public static void MoveBodyOnPath(Path path, Body body, float time, float strength, float timeStep)
        {
            Vector2F destination = path.GetPosition(time);
            Vector2F positionDelta = body.Position - destination;
            Vector2F velocity = positionDelta / timeStep * strength;

            body.LinearVelocity = -velocity;
        }

        /// <summary>
        ///     Attaches the bodies with revolute joints.
        /// </summary>
        /// <param name="worldPhysic">The world.</param>
        /// <param name="bodies">The bodies.</param>
        /// <param name="localAnchorA">The local anchor A.</param>
        /// <param name="localAnchorB">The local anchor B.</param>
        /// <param name="connectFirstAndLast">if set to <c>true</c> [connect first and last].</param>
        /// <param name="collideConnected">if set to <c>true</c> [collide connected].</param>
        public static List<RevoluteJoint> AttachBodiesWithRevoluteJoint(WorldPhysic worldPhysic, List<Body> bodies, Vector2F localAnchorA, Vector2F localAnchorB, bool connectFirstAndLast, bool collideConnected)
        {
            List<RevoluteJoint> joints = new List<RevoluteJoint>(bodies.Count + 1);

            for (int i = 1; i < bodies.Count; i++)
            {
                RevoluteJoint joint = new RevoluteJoint(bodies[i], bodies[i - 1], localAnchorA, localAnchorB);
                joint.CollideConnected = collideConnected;
                worldPhysic.Add(joint);
                joints.Add(joint);
            }

            if (connectFirstAndLast)
            {
                RevoluteJoint lastjoint = new RevoluteJoint(bodies[0], bodies[bodies.Count - 1], localAnchorA, localAnchorB);
                lastjoint.CollideConnected = collideConnected;
                worldPhysic.Add(lastjoint);
                joints.Add(lastjoint);
            }

            return joints;
        }

        /// <summary>
        ///     Attaches bodies with revolute joints and writes created joints into the destination span.
        /// </summary>
        /// <param name="worldPhysic">The world.</param>
        /// <param name="bodies">The bodies.</param>
        /// <param name="localAnchorA">The local anchor A.</param>
        /// <param name="localAnchorB">The local anchor B.</param>
        /// <param name="connectFirstAndLast">Whether to connect the first and last bodies.</param>
        /// <param name="collideConnected">Whether connected bodies collide.</param>
        /// <param name="destination">The destination span for created joints.</param>
        /// <returns>The total number of created joints.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static int AttachBodiesWithRevoluteJoint(WorldPhysic worldPhysic, ReadOnlySpan<Body> bodies, Vector2F localAnchorA, Vector2F localAnchorB, bool connectFirstAndLast, bool collideConnected, Span<RevoluteJoint> destination)
        {
            int count = 0;
            for (int i = 1; i < bodies.Length; i++)
            {
                RevoluteJoint joint = new RevoluteJoint(bodies[i], bodies[i - 1], localAnchorA, localAnchorB);
                joint.CollideConnected = collideConnected;
                worldPhysic.Add(joint);
                if (count < destination.Length)
                {
                    destination[count] = joint;
                }
                count++;
            }

            if (connectFirstAndLast)
            {
                RevoluteJoint lastJoint = new RevoluteJoint(bodies[0], bodies[bodies.Length - 1], localAnchorA, localAnchorB);
                lastJoint.CollideConnected = collideConnected;
                worldPhysic.Add(lastJoint);
                if (count < destination.Length)
                {
                    destination[count] = lastJoint;
                }
                count++;
            }

            return count;
        }
    }
}