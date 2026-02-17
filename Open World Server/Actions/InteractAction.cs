using System.Collections.Generic;

namespace OpenWorld.Actions {

    public class InteractAction : IAction {
        public string Name => "interact";
        public string Description => "Interact with adjacent object (open/close doors)";
        public string[] Parameters => new string[0];

        public ActionResult Execute(Agent agent, World world, Dictionary<string, string> parameters) {
            bool toggled = world.TryToggleDoor(Globals.posX, Globals.posY);

            if (toggled) {
                return ActionResult.Ok("Door toggled");
            }

            return ActionResult.Fail("Nothing to interact with");
        }
    }
}
