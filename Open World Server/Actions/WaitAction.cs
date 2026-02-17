using System.Collections.Generic;

namespace OpenWorld.Actions {

    public class WaitAction : IAction {
        public string Name => "wait";
        public string Description => "Do nothing for one tick";
        public string[] Parameters => new string[0];

        public ActionResult Execute(Agent agent, World world, Dictionary<string, string> parameters) {
            return ActionResult.Ok("Waited");
        }
    }
}
