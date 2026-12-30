// --------------------------------------------------------------------------
//  File: ZoningSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - residential, commercial and industrial zoning
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Paints and queries urban zoning designations on map cells.</summary>
    public sealed class ZoningSystem
    {
        /// <summary>
        /// The map
        /// </summary>
        private readonly CityMap _map;

        /// <summary>
        /// Initializes a new instance of the <see cref="ZoningSystem"/> class
        /// </summary>
        /// <param name="map">The map</param>
        /// <exception cref="ArgumentNullException"></exception>
        public ZoningSystem(CityMap map)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
        }

        /// <summary>Gets map reference.</summary>
        public CityMap Map => _map;

        /// <summary>Gets count of zoned cells.</summary>
        public int ZonedCellCount => CountZone(ZoneType.Residential) + CountZone(ZoneType.Commercial) +
                                     CountZone(ZoneType.Industrial);

        /// <summary>Returns whether a cell can be zoned.</summary>
        public bool CanZone(int x, int y, out string reason)
        {
            CityCell cell = _map.GetCellOrNull(x, y);
            if (cell == null)
            {
                reason = "Outside map";
                return false;
            }

            if (!cell.IsLand)
            {
                reason = "Cannot zone water";
                return false;
            }

            if (cell.Occupied || cell.Road != RoadType.None)
            {
                reason = "Cell is occupied by a road or building";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        /// <summary>Paints a single cell with a zone designation. None clears the zone.</summary>
        public bool PaintZone(ZoneType zone, int x, int y)
        {
            if (zone == ZoneType.None)
            {
                CityCell clearCell = _map.GetCellOrNull(x, y);
                if (clearCell == null)
                {
                    return false;
                }

                clearCell.Zone = ZoneType.None;
                return true;
            }

            if (!CanZone(x, y, out _))
            {
                return false;
            }

            _map.GetCell(x, y).Zone = zone;
            return true;
        }

        /// <summary>Paints a square zoning brush clamped to the map.</summary>
        public int PaintArea(ZoneType zone, int originX, int originY, int brushSize)
        {
            int size = CityConfig.ClampInt(brushSize, 1, 6);
            int painted = 0;
            for (int y = originY; y < originY + size; y++)
            {
                for (int x = originX; x < originX + size; x++)
                {
                    if (PaintZone(zone, x, y))
                    {
                        painted++;
                    }
                }
            }

            return painted;
        }

        /// <summary>Clears all zoning designations.</summary>
        public void ClearAll()
        {
            for (int y = 0; y < _map.Height; y++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    _map.GetCell(x, y).Zone = ZoneType.None;
                }
            }
        }

        /// <summary>Counts cells with a zone.</summary>
        public int CountZone(ZoneType zone)
        {
            int count = 0;
            for (int y = 0; y < _map.Height; y++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    if (_map.GetCell(x, y).Zone == zone)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>Counts zone cells not yet occupied by a building.</summary>
        public int CountVacantZone(ZoneType zone)
        {
            int count = 0;
            for (int y = 0; y < _map.Height; y++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    CityCell cell = _map.GetCell(x, y);
                    if (cell.Zone == zone && cell.IsFreeForBuilding)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>Returns whether every footprint cell has the required zone.</summary>
        public bool FootprintHasZone(int originX, int originY, int width, int height, ZoneType zone)
        {
            if (zone == ZoneType.None)
            {
                return true;
            }

            for (int y = originY; y < originY + height; y++)
            {
                for (int x = originX; x < originX + width; x++)
                {
                    CityCell cell = _map.GetCellOrNull(x, y);
                    if (cell == null || cell.Zone != zone)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
