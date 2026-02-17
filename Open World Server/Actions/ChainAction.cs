using System;
using System.Collections.Generic;

namespace OpenWorld.Actions {

    public class ChainAction : IAction {
        public string Name => "chain";
        public string Description => "Execute a sequence of moves, auto-opening doors";
        public string[] Parameters => new[] { "moves" };

        public ActionResult Execute(Agent agent, World world, Dictionary<string, string> parameters) {
            if (parameters == null || !parameters.TryGetValue("moves", out string movesStr)) {
                return ActionResult.Fail("Missing 'moves' parameter");
            }

            string[] moveList = movesStr.Split(',');
            int movesPlanned = moveList.Length;
            int movesCompleted = 0;
            int doorsOpened = 0;
            List<string> itemsCollected = new List<string>();
            string stoppedReason = null;

            foreach (string rawMove in moveList) {
                string move = rawMove.Trim().ToLower();

                // Parse direction into dx/dy offsets
                int dx = 0, dy = 0;
                Direction dir = Direction.None;

                switch (move) {
                    case "left":
                    case "west":
                        dx = -1; dir = Direction.Left;
                        break;
                    case "right":
                    case "east":
                        dx = 1; dir = Direction.Right;
                        break;
                    case "up":
                    case "north":
                        dy = -1; dir = Direction.Up;
                        break;
                    case "down":
                    case "south":
                        dy = 1; dir = Direction.Down;
                        break;
                    default:
                        stoppedReason = $"invalid_direction:{move}";
                        goto done;
                }

                // Calculate target position
                int targetX = Globals.posX + dx;
                int targetY = Globals.posY + dy;

                // Bounds check
                char[,] grid = world.GetWorld();
                if (targetX < 0 || targetX >= Globals.WorldLength ||
                    targetY < 0 || targetY >= Globals.WorldHeight) {
                    stoppedReason = "wall";
                    goto done;
                }

                char targetCell = grid[targetX, targetY];

                // Check what's at the target
                if (targetCell == '#' || targetCell == '≡') {
                    // Wall - stop the chain
                    stoppedReason = "wall";
                    goto done;
                }
                else if (targetCell == World.DoorClosed) {
                    // Closed door - open it, then move through
                    world.TryToggleDoor(Globals.posX, Globals.posY);
                    doorsOpened++;

                    // Now move through the opened door
                    int oldX = Globals.posX;
                    int oldY = Globals.posY;
                    agent.Update(dir, world.GetWorld());

                    if (Globals.posX == oldX && Globals.posY == oldY) {
                        // Still blocked even after opening door
                        stoppedReason = "wall";
                        goto done;
                    }

                    movesCompleted++;
                }
                else if (targetCell == World.Star) {
                    // Star - move there and collect
                    agent.Update(dir, world.GetWorld());
                    if (world.TryCollectStar(Globals.posX, Globals.posY)) {
                        itemsCollected.Add("star");
                    }
                    movesCompleted++;
                }
                else {
                    // Normal movement
                    int oldX = Globals.posX;
                    int oldY = Globals.posY;
                    agent.Update(dir, world.GetWorld());

                    if (Globals.posX == oldX && Globals.posY == oldY) {
                        stoppedReason = "wall";
                        goto done;
                    }

                    movesCompleted++;
                }

                // Decrement scan cooldown for each move in the chain
                ScanAction.DecrementCooldown();
            }

            done:

            var data = new Dictionary<string, object> {
                { "moves_planned", movesPlanned },
                { "moves_completed", movesCompleted },
                { "final_x", Globals.posX },
                { "final_y", Globals.posY },
                { "stopped_reason", stoppedReason },
                { "doors_opened", doorsOpened },
                { "items_collected", itemsCollected }
            };

            string message = $"Chain: {movesCompleted}/{movesPlanned} moves completed";
            if (doorsOpened > 0) message += $", {doorsOpened} door(s) opened";
            if (itemsCollected.Count > 0) message += $", collected {itemsCollected.Count} item(s)";
            if (stoppedReason != null) message += $" (stopped: {stoppedReason})";

            return ActionResult.Ok(message, data);
        }
    }
}
