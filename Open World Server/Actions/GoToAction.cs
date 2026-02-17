using System;
using System.Collections.Generic;
using OpenWorld.WorldObjects;

namespace OpenWorld.Actions {

    public class GoToAction : IAction {
        public string Name => "go_to";
        public string Description => "Navigate to a building or interior object by name";
        public string[] Parameters => new[] { "target" };

        public static PathfindingState State { get; set; }

        public ActionResult Execute(Agent agent, World world, Dictionary<string, string> parameters) {
            if (State == null) {
                return ActionResult.Fail("Pathfinding system not initialized");
            }

            // Cancel any active pathfinding
            if (State.IsActive) {
                State.Stop("new_go_to");
            }

            if (parameters == null || !parameters.TryGetValue("target", out string target)) {
                return ActionResult.Fail("Missing target parameter. Use a building name like 'shop' or 'shop.computer'");
            }

            target = target.Trim().ToLower();

            int targetX, targetY;
            string resolvedName;

            // Try to resolve the target
            if (target.Contains(".")) {
                // Format: "building.object" (e.g., "shop.computer")
                var parts = target.Split('.', 2);
                string buildingId = parts[0];
                string objectName = parts[1];

                var building = world.GetBuildingById(buildingId);
                if (building == null) {
                    return ActionResult.Fail($"Unknown building: {buildingId}");
                }

                var obj = building.GetObject(objectName);
                if (obj == null) {
                    return ActionResult.Fail($"Unknown object '{objectName}' in {building.Name}");
                }

                targetX = obj.WorldX;
                targetY = obj.WorldY;
                resolvedName = $"{building.Name}.{obj.Name}";
            }
            else {
                // Try as building name
                var building = world.GetBuildingById(target);
                if (building != null) {
                    targetX = building.EntranceX;
                    targetY = building.EntranceY;
                    resolvedName = building.Name;
                }
                else {
                    // Try as raw "x,y" coordinates
                    var coordParts = target.Split(',');
                    if (coordParts.Length == 2 &&
                        int.TryParse(coordParts[0].Trim(), out int cx) &&
                        int.TryParse(coordParts[1].Trim(), out int cy)) {
                        targetX = cx;
                        targetY = cy;
                        resolvedName = $"({cx}, {cy})";
                    }
                    else {
                        return ActionResult.Fail($"Unknown target: {target}. Use building name, building.object, or x,y");
                    }
                }
            }

            // Bounds check
            if (targetX < 0 || targetX >= Globals.WorldLength || targetY < 0 || targetY >= Globals.WorldHeight) {
                return ActionResult.Fail($"Target {resolvedName} at ({targetX}, {targetY}) is out of bounds");
            }

            // Find path
            var path = Pathfinder.FindPath(
                world.GetWorld(),
                Globals.posX, Globals.posY,
                targetX, targetY,
                Globals.WorldLength, Globals.WorldHeight
            );

            if (path == null) {
                return ActionResult.Fail($"No path found to {resolvedName} at ({targetX}, {targetY})");
            }

            if (path.Count == 0) {
                return ActionResult.Ok($"Already at {resolvedName}", new Dictionary<string, object> {
                    { "path_length", 0 },
                    { "target", resolvedName }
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

            // Update agent mode
            Globals.AgentMode = "moving";
            Globals.MovingTo = resolvedName;

            // Start pathfinding
            State.StartPath(path, new Vector(targetX, targetY));

            double estimatedTime = path.Count * 0.08;

            return ActionResult.Ok(
                $"Navigating to {resolvedName} at ({targetX}, {targetY}). {path.Count} steps.",
                new Dictionary<string, object> {
                    { "path_length", path.Count },
                    { "target", resolvedName },
                    { "target_x", targetX },
                    { "target_y", targetY },
                    { "door_stops", doorStopData },
                    { "estimated_time_seconds", Math.Round(estimatedTime, 1) }
                }
            );
        }
    }
}
