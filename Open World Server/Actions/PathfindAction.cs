using System;
using System.Collections.Generic;

namespace OpenWorld.Actions {

    public class PathfindAction : IAction {
        public string Name => "pathfind";
        public string Description => "Navigate to a position using A* pathfinding";
        public string[] Parameters => new[] { "target_x", "target_y" };

        public static PathfindingState State { get; set; }

        public ActionResult Execute(Agent agent, World world, Dictionary<string, string> parameters) {
            if (State == null) {
                return ActionResult.Fail("Pathfinding system not initialized");
            }

            // Cancel any active pathfinding
            if (State.IsActive) {
                State.Stop("new_pathfind");
            }

            if (parameters == null ||
                !parameters.TryGetValue("target_x", out string txStr) ||
                !parameters.TryGetValue("target_y", out string tyStr)) {
                return ActionResult.Fail("Missing target_x or target_y parameters");
            }

            if (!int.TryParse(txStr, out int targetX) || !int.TryParse(tyStr, out int targetY)) {
                return ActionResult.Fail($"Invalid target coordinates: ({txStr}, {tyStr})");
            }

            // Bounds check
            if (targetX < 0 || targetX >= Globals.WorldLength || targetY < 0 || targetY >= Globals.WorldHeight) {
                return ActionResult.Fail($"Target ({targetX}, {targetY}) is out of bounds");
            }

            // Find path
            var path = Pathfinder.FindPath(
                world.GetWorld(),
                Globals.posX, Globals.posY,
                targetX, targetY,
                Globals.WorldLength, Globals.WorldHeight
            );

            if (path == null) {
                return ActionResult.Fail($"No path found to ({targetX}, {targetY})");
            }

            if (path.Count == 0) {
                return ActionResult.Ok("Already at target", new Dictionary<string, object> {
                    { "path_length", 0 }
                });
            }

            // Find door stops along path
            var doorStops = Pathfinder.FindDoorStops(world.GetWorld(), path);
            var doorStopData = new List<Dictionary<string, object>>();
            foreach (var door in doorStops) {
                doorStopData.Add(new Dictionary<string, object> {
                    { "x", door.X },
                    { "y", door.Y }
                });
            }

            // Start pathfinding
            State.StartPath(path, new Vector(targetX, targetY));

            double estimatedTime = path.Count * 0.08; // 80ms per tile

            return ActionResult.Ok(
                $"Pathfinding started to ({targetX}, {targetY}). {path.Count} steps, {doorStops.Count} door(s) along path.",
                new Dictionary<string, object> {
                    { "path_length", path.Count },
                    { "door_stops", doorStopData },
                    { "estimated_time_seconds", Math.Round(estimatedTime, 1) }
                }
            );
        }
    }
}
