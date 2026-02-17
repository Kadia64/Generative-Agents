using System;
using System.Collections.Generic;

namespace OpenWorld {

    public static class Pathfinder {

        /// <summary>
        /// A* pathfinding from (startX, startY) to (targetX, targetY).
        /// Returns ordered list of positions to walk through (excludes start).
        /// Returns null if no path exists.
        ///
        /// Passability:
        ///   - Passable: '\0', ' ', '*' (star), '[' (open door)
        ///   - Passable for path calc, stops execution: '║' (closed door)
        ///   - Impassable: '#', '≡', out of bounds
        /// </summary>
        public static List<Vector> FindPath(char[,] world, int startX, int startY, int targetX, int targetY, int worldWidth, int worldHeight) {
            // Bounds check
            if (targetX < 0 || targetX >= worldWidth || targetY < 0 || targetY >= worldHeight)
                return null;
            if (startX < 0 || startX >= worldWidth || startY < 0 || startY >= worldHeight)
                return null;

            // Already there
            if (startX == targetX && startY == targetY)
                return new List<Vector>();

            // Target is impassable
            if (!IsPassable(world[targetX, targetY]))
                return null;

            var openSet = new SortedSet<Node>(new NodeComparer());
            var closedSet = new HashSet<long>();
            var cameFrom = new Dictionary<long, long>();
            var gScore = new Dictionary<long, int>();

            long startKey = PackKey(startX, startY);
            long targetKey = PackKey(targetX, targetY);

            gScore[startKey] = 0;
            openSet.Add(new Node(startX, startY, ManhattanDistance(startX, startY, targetX, targetY)));

            // Direction offsets (no diagonals)
            int[] dx = { 0, 0, -1, 1 };
            int[] dy = { -1, 1, 0, 0 };

            while (openSet.Count > 0) {
                // Get node with lowest f score
                Node current;
                using (var enumerator = openSet.GetEnumerator()) {
                    enumerator.MoveNext();
                    current = enumerator.Current;
                }
                openSet.Remove(current);

                long currentKey = PackKey(current.X, current.Y);

                if (currentKey == targetKey) {
                    // Reconstruct path
                    return ReconstructPath(cameFrom, currentKey, startKey);
                }

                closedSet.Add(currentKey);

                for (int i = 0; i < 4; i++) {
                    int nx = current.X + dx[i];
                    int ny = current.Y + dy[i];

                    if (nx < 0 || nx >= worldWidth || ny < 0 || ny >= worldHeight)
                        continue;

                    long neighborKey = PackKey(nx, ny);
                    if (closedSet.Contains(neighborKey))
                        continue;

                    char cell = world[nx, ny];
                    if (!IsPassable(cell) && cell != World.DoorClosed)
                        continue;

                    int tentativeG = gScore[currentKey] + 1;

                    if (!gScore.ContainsKey(neighborKey) || tentativeG < gScore[neighborKey]) {
                        cameFrom[neighborKey] = currentKey;
                        gScore[neighborKey] = tentativeG;
                        int h = ManhattanDistance(nx, ny, targetX, targetY);
                        int f = tentativeG + h;

                        // Remove old entry if exists (to update priority)
                        openSet.Add(new Node(nx, ny, f, tentativeG));
                    }
                }
            }

            // No path found
            return null;
        }

        /// <summary>
        /// Find door positions along a calculated path.
        /// </summary>
        public static List<Vector> FindDoorStops(char[,] world, List<Vector> path) {
            var doors = new List<Vector>();
            if (path == null) return doors;

            foreach (var pos in path) {
                if (world[pos.X, pos.Y] == World.DoorClosed) {
                    doors.Add(pos);
                }
            }
            return doors;
        }

        private static bool IsPassable(char cell) {
            return cell == '\0' || cell == ' ' || cell == World.Star || cell == World.DoorOpen
                || IsInteriorObject(cell);
        }

        private static bool IsInteriorObject(char cell) {
            return cell == 'B' || cell == 'D' || cell == 'C' || cell == 'F';
        }

        private static int ManhattanDistance(int x1, int y1, int x2, int y2) {
            return Math.Abs(x1 - x2) + Math.Abs(y1 - y2);
        }

        private static long PackKey(int x, int y) {
            return ((long)x << 16) | (long)(y & 0xFFFF);
        }

        private static void UnpackKey(long key, out int x, out int y) {
            x = (int)(key >> 16);
            y = (int)(key & 0xFFFF);
        }

        private static List<Vector> ReconstructPath(Dictionary<long, long> cameFrom, long currentKey, long startKey) {
            var path = new List<Vector>();
            long key = currentKey;

            while (key != startKey) {
                UnpackKey(key, out int x, out int y);
                path.Add(new Vector(x, y));
                key = cameFrom[key];
            }

            path.Reverse();
            return path;
        }

        private class Node {
            public int X, Y, F, G;
            public Node(int x, int y, int f, int g = 0) {
                X = x; Y = y; F = f; G = g;
            }
        }

        private class NodeComparer : IComparer<Node> {
            public int Compare(Node a, Node b) {
                int cmp = a.F.CompareTo(b.F);
                if (cmp != 0) return cmp;
                cmp = a.G.CompareTo(b.G);
                if (cmp != 0) return -cmp; // Prefer higher G (closer to goal)
                cmp = a.X.CompareTo(b.X);
                if (cmp != 0) return cmp;
                return a.Y.CompareTo(b.Y);
            }
        }
    }
}
