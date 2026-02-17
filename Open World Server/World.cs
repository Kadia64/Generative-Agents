using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OpenWorld.WorldObjects;

namespace OpenWorld {
    public class World {


        public const char DoorClosed = '║';
        public const char DoorOpen = '[';
        public const char Star = '*';

        private int sizeX;
        private int sizeY;
        private char[,] world;
        private Dictionary<Vector, char> drawPositions;
        private List<Vector> doorPositions;
        private List<Building> buildings = new List<Building>();


        public World(int sizeX, int sizeY) {

            this.world = new char[sizeX, sizeY];
            this.sizeX = sizeX;
            this.sizeY = sizeY;
            this.drawPositions = new Dictionary<Vector, char>();
            this.doorPositions = new List<Vector>();

        }

        public void SetWorldObjects() {
            RegisterBuilding(BuildingFactory.CreateHome());
            RegisterBuilding(BuildingFactory.CreateShop());
        }

        private void RegisterBuilding(Building building) {
            building.ComputeWorldPositions();
            buildings.Add(building);

            // Place the building's grid tiles
            PlaceBuildingGrid(building);

            // Place interior object symbols on the grid
            foreach (var obj in building.Objects) {
                AddMapObject(new Vector(obj.WorldX, obj.WorldY), obj.Symbol);
            }
        }

        private void PlaceBuildingGrid(Building building) {
            char[,] grid = building.Grid;
            int startX = building.StartX;
            int startY = building.StartY;

            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);

            for (int row = 0; row < rows; row++) {
                for (int col = 0; col < cols; col++) {
                    char cell = grid[row, col];
                    if (cell != ' ') {
                        int worldX = startX + col;
                        int worldY = startY + row;
                        if (worldX >= 0 && worldX < sizeX && worldY >= 0 && worldY < sizeY) {
                            AddMapObject(new Vector(worldX, worldY), cell);
                        }
                    }
                }
            }
        }

        public Building GetBuildingAt(int x, int y) {
            foreach (var b in buildings) {
                if (b.Contains(x, y)) return b;
            }
            return null;
        }

        public Building GetBuildingById(string id) {
            foreach (var b in buildings) {
                if (string.Equals(b.Id, id, StringComparison.OrdinalIgnoreCase)) return b;
            }
            return null;
        }

        public List<Building> GetAllBuildings() {
            return buildings;
        }
        public void Edit() {





       /*     // === ROOM 1: Small room near spawn (agent starts at 5,5) ===
            // Leave opening on right side
            for (int x = 10; x <= 18; x++) {
                AddMapObject(new Vector(x, 2), '#');  // Top wall
                AddMapObject(new Vector(x, 8), '#');  // Bottom wall
            }
            for (int y = 2; y <= 8; y++) {
                AddMapObject(new Vector(10, y), '#'); // Left wall
                if (y != 5) AddMapObject(new Vector(18, y), '#'); // Right wall with door
            }
            // Item inside room
            AddMapObject(new Vector(14, 5), '*');

            // === CORRIDOR: Horizontal passage ===
            for (int x = 25; x <= 45; x++) {
                AddMapObject(new Vector(x, 4), '#');
                AddMapObject(new Vector(x, 8), '#');
            }
            // Opening at start and end
            AddMapObject(new Vector(35, 6), '*'); // Item in corridor

            // === MAZE SECTION ===
            // Zigzag walls
            for (int x = 50; x <= 55; x++) AddMapObject(new Vector(x, 3), '#');
            for (int y = 3; y <= 7; y++) AddMapObject(new Vector(55, y), '#');
            for (int x = 55; x <= 60; x++) AddMapObject(new Vector(x, 7), '#');
            for (int y = 7; y <= 11; y++) AddMapObject(new Vector(60, y), '#');
            for (int x = 60; x <= 65; x++) AddMapObject(new Vector(x, 11), '#');

            // === SCATTERED OBSTACLES ===
            // Diamond shape
            AddMapObject(new Vector(75, 5), '#');
            AddMapObject(new Vector(74, 6), '#');
            AddMapObject(new Vector(76, 6), '#');
            AddMapObject(new Vector(73, 7), '#');
            AddMapObject(new Vector(77, 7), '#');
            AddMapObject(new Vector(74, 8), '#');
            AddMapObject(new Vector(76, 8), '#');
            AddMapObject(new Vector(75, 9), '#');
            // Item in center of diamond
            AddMapObject(new Vector(75, 7), '*');

            // === ROOM 2: Larger room on right side ===
            for (int x = 85; x <= 97; x++) {
                AddMapObject(new Vector(x, 1), '#');
                AddMapObject(new Vector(x, 13), '#');
            }
            for (int y = 1; y <= 13; y++) {
                if (y != 7) AddMapObject(new Vector(85, y), '#'); // Left wall with door
                AddMapObject(new Vector(97, y), '#');
            }
            // Items inside
            AddMapObject(new Vector(90, 4), '*');
            AddMapObject(new Vector(93, 10), '*');

            // === PILLARS ===
            AddMapObject(new Vector(30, 11), '#');
            AddMapObject(new Vector(32, 11), '#');
            AddMapObject(new Vector(34, 11), '#');
            AddMapObject(new Vector(30, 13), '#');
            AddMapObject(new Vector(32, 13), '#');
            AddMapObject(new Vector(34, 13), '#');

            // === CROSS SHAPE ===
            AddMapObject(new Vector(68, 2), '#');
            AddMapObject(new Vector(67, 3), '#');
            AddMapObject(new Vector(68, 3), '#');
            AddMapObject(new Vector(69, 3), '#');
            AddMapObject(new Vector(68, 4), '#');

            // === RANDOM ITEMS scattered around ===
            AddMapObject(new Vector(3, 12), '*');
            AddMapObject(new Vector(22, 1), '*');
            AddMapObject(new Vector(48, 12), '*');
            AddMapObject(new Vector(82, 3), '*');*/
        }
        private void AddMapObject(Vector position, char obj) {
            world[position.X, position.Y] = obj;
            drawPositions[position] = obj;
            if (obj == DoorClosed) {
                doorPositions.Add(position);
            }
        }

        public bool TryToggleDoor(int agentX, int agentY) {
            foreach (var door in doorPositions) {
                int dx = Math.Abs(door.X - agentX);
                int dy = Math.Abs(door.Y - agentY);
                if (dx <= 1 && dy <= 1) {
                    char current = world[door.X, door.Y];
                    char toggled = (current == DoorClosed) ? DoorOpen : DoorClosed;
                    world[door.X, door.Y] = toggled;
                    drawPositions[door] = toggled;
                    return true;
                }
            }
            return false;
        }

        public bool TryCollectStar(int agentX, int agentY) {
            if (world[agentX, agentY] == Star) {
                world[agentX, agentY] = '\0';
                // Remove from draw positions
                Vector toRemove = null;
                foreach (var kvp in drawPositions) {
                    if (kvp.Key.X == agentX && kvp.Key.Y == agentY) {
                        toRemove = kvp.Key;
                        break;
                    }
                }
                if (toRemove != null) drawPositions.Remove(toRemove);

                // Track score
                Globals.StarsCollected++;
                Globals.Score += 100;

                return true;
            }
            return false;
        }

        public char[,] GetWorld() {
            return world;
        }

        public void Update() { }

        public void DrawBorders() {
            for (int i = 0; i < sizeX; i++) {
                Screen.WriteLine('═', i + Globals.WorldStartX, Globals.WorldStartY - 1);
                Screen.WriteLine('═', i + Globals.WorldStartX, Globals.WorldStartY + sizeY);
            }

            for (int j = 0; j < sizeY; j++) {
                Screen.WriteLine('║', Globals.WorldStartX - 1, j + Globals.WorldStartY);
                Screen.WriteLine('║', Globals.WorldStartX + sizeX, j + Globals.WorldStartY);
            }

            Screen.WriteLine('╔', Globals.WorldStartX - 1, Globals.WorldStartY - 1);
            Screen.WriteLine('╗', Globals.WorldStartX + Globals.WorldLength, Globals.WorldStartY - 1);
            Screen.WriteLine('╚', Globals.WorldStartX - 1, Globals.WorldStartY + Globals.WorldHeight);
            Screen.WriteLine('╝', Globals.WorldStartX + Globals.WorldLength, Globals.WorldStartY + Globals.WorldHeight);
        }

        public void Draw() {
            foreach (KeyValuePair<Vector, char> entry in drawPositions) {
                Screen.WriteLine(entry.Value, Globals.WorldStartX + entry.Key.X, Globals.WorldStartY + entry.Key.Y);
            }
        }
    }
    public class Vector {
        public int X { get; set; }
        public int Y { get; set; }
        public Vector(int x, int y) {
            this.X = x;
            this.Y = y;
        }

        public override bool Equals(object obj) {
            if (obj is Vector other)
                return X == other.X && Y == other.Y;
            return false;
        }

        public override int GetHashCode() {
            return X * 31 + Y;
        }
    }
}
