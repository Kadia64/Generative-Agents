using System;
using System.Collections.Generic;

namespace OpenWorld.WorldObjects {

    public class InteriorObject {
        public string Name { get; set; }
        public int RelX { get; set; }
        public int RelY { get; set; }
        public char Symbol { get; set; }

        // World-absolute coordinates (computed after placement)
        public int WorldX { get; set; }
        public int WorldY { get; set; }
    }

    public class Building {
        public string Id { get; set; }
        public string Name { get; set; }
        public char[,] Grid { get; set; }
        public int StartX { get; set; }
        public int StartY { get; set; }

        // Door position relative to grid
        public int EntranceRelX { get; set; }
        public int EntranceRelY { get; set; }

        // Computed world coordinates for entrance
        public int EntranceX => StartX + EntranceRelX;
        public int EntranceY => StartY + EntranceRelY;

        // Dimensions from grid
        public int Width => Grid.GetLength(1);
        public int Height => Grid.GetLength(0);

        // Bounding box
        public int MinX => StartX;
        public int MaxX => StartX + Width - 1;
        public int MinY => StartY;
        public int MaxY => StartY + Height - 1;

        // Interior objects
        public List<InteriorObject> Objects { get; set; } = new List<InteriorObject>();

        public bool Contains(int worldX, int worldY) {
            return worldX >= MinX && worldX <= MaxX
                && worldY >= MinY && worldY <= MaxY;
        }

        public void ComputeWorldPositions() {
            foreach (var obj in Objects) {
                obj.WorldX = StartX + obj.RelX;
                obj.WorldY = StartY + obj.RelY;
            }
        }

        public InteriorObject GetObject(string name) {
            foreach (var obj in Objects) {
                if (string.Equals(obj.Name, name, StringComparison.OrdinalIgnoreCase))
                    return obj;
            }
            return null;
        }
    }
}
