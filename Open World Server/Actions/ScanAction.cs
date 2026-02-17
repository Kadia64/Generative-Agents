using System;
using System.Collections.Generic;

namespace OpenWorld.Actions {

    public class ScanAction : IAction {
        public string Name => "scan";
        public string Description => "Scan a 40x40 area for objects";
        public string[] Parameters => new[] { "filter" };

        private static DateTime _lastScanTime = DateTime.MinValue;
        private static readonly int CooldownSeconds = 20;

        public static void DecrementCooldown() {
            // No-op: cooldown is now time-based
        }

        public static int GetRemainingCooldown() {
            var elapsed = (DateTime.Now - _lastScanTime).TotalSeconds;
            return Math.Max(0, (int)(CooldownSeconds - elapsed));
        }

        public ActionResult Execute(Agent agent, World world, Dictionary<string, string> parameters) {
            // Check cooldown
            int remaining = GetRemainingCooldown();
            if (remaining > 0) {
                return new ActionResult {
                    Success = false,
                    Message = $"Scan on cooldown. {remaining} seconds remaining.",
                    Data = new Dictionary<string, object> {
                        { "cooldown_remaining", remaining }
                    }
                };
            }

            int centerX = Globals.posX;
            int centerY = Globals.posY;
            int scanRadius = 20;

            char[,] grid = world.GetWorld();
            int worldWidth = Globals.WorldLength;
            int worldHeight = Globals.WorldHeight;

            // Get optional filter
            string filter = null;
            if (parameters != null && parameters.TryGetValue("filter", out string filterParam)) {
                if (filterParam != "all") {
                    filter = filterParam;
                }
            }

            var objects = new List<Dictionary<string, object>>();

            int minX = Math.Max(0, centerX - scanRadius);
            int maxX = Math.Min(worldWidth - 1, centerX + scanRadius);
            int minY = Math.Max(0, centerY - scanRadius);
            int maxY = Math.Min(worldHeight - 1, centerY + scanRadius);

            for (int x = minX; x <= maxX; x++) {
                for (int y = minY; y <= maxY; y++) {
                    char cell = grid[x, y];
                    if (cell == '\0' || cell == ' ') continue;

                    string type = null;
                    switch (cell) {
                        case '*':
                            type = "star";
                            break;
                        case '║':
                            type = "door_closed";
                            break;
                        case '[':
                            type = "door_open";
                            break;
                        case '≡':
                            // Skip wood walls - too many, not useful
                            continue;
                        case '#':
                            // Skip stone walls - too many, not useful
                            continue;
                        default:
                            type = $"unknown_{cell}";
                            break;
                    }

                    if (type == null) continue;

                    // Apply filter if specified
                    if (filter != null && type != filter) continue;

                    objects.Add(new Dictionary<string, object> {
                        { "x", x },
                        { "y", y },
                        { "type", type }
                    });
                }
            }

            // Set cooldown
            _lastScanTime = DateTime.Now;

            return ActionResult.Ok($"Scan complete. Found {objects.Count} objects.", new Dictionary<string, object> {
                { "objects", objects },
                { "scan_radius", scanRadius },
                { "center_x", centerX },
                { "center_y", centerY },
                { "cooldown_remaining", 0 }
            });
        }
    }
}
