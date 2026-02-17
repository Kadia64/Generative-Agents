using System.Collections.Generic;

namespace OpenWorld.Actions {

    public class MoveAction : IAction {
        public string Name => "move";
        public string Description => "Move one tile in a direction (up, down, left, right)";
        public string[] Parameters => new[] { "direction" };

        public ActionResult Execute(Agent agent, World world, Dictionary<string, string> parameters) {
            if (parameters == null || !parameters.TryGetValue("direction", out string direction)) {
                return ActionResult.Fail("Missing 'direction' parameter");
            }

            Direction dir = Direction.None;
            switch (direction.ToLower()) {
                case "left":
                case "west":
                    dir = Direction.Left;
                    break;
                case "right":
                case "east":
                    dir = Direction.Right;
                    break;
                case "up":
                case "north":
                    dir = Direction.Up;
                    break;
                case "down":
                case "south":
                    dir = Direction.Down;
                    break;
                default:
                    return ActionResult.Fail($"Invalid direction: {direction}");
            }

            int oldX = Globals.posX;
            int oldY = Globals.posY;

            agent.Update(dir, world.GetWorld());

            int newX = Globals.posX;
            int newY = Globals.posY;

            // Check if we actually moved
            if (oldX == newX && oldY == newY) {
                return ActionResult.Fail("Movement blocked");
            }

            return ActionResult.Ok($"Moved {direction}", new Dictionary<string, object> {
                { "old_x", oldX },
                { "old_y", oldY },
                { "new_x", newX },
                { "new_y", newY }
            });
        }
    }
}
