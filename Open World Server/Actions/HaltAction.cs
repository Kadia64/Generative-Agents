using System.Collections.Generic;

namespace OpenWorld.Actions {

    public class HaltAction : IAction {
        public string Name => "halt";
        public string Description => "Stop current pathfinding movement";
        public string[] Parameters => new string[0];

        public ActionResult Execute(Agent agent, World world, Dictionary<string, string> parameters) {
            if (PathfindAction.State != null && PathfindAction.State.IsActive) {
                PathfindAction.State.Stop("agent_request");
                return ActionResult.Ok("Pathfinding halted", new Dictionary<string, object> {
                    { "x", Globals.posX },
                    { "y", Globals.posY }
                });
            }
            return ActionResult.Fail("No active pathfinding to halt");
        }
    }
}
