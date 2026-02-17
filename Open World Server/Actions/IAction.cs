using System.Collections.Generic;

namespace OpenWorld.Actions {

    /// <summary>
    /// Result of executing an action
    /// </summary>
    public class ActionResult {
        public bool Success { get; set; }
        public string Message { get; set; }
        public Dictionary<string, object> Data { get; set; }

        public static ActionResult Ok(string message = "OK") {
            return new ActionResult { Success = true, Message = message };
        }

        public static ActionResult Fail(string message) {
            return new ActionResult { Success = false, Message = message };
        }

        public static ActionResult Ok(string message, Dictionary<string, object> data) {
            return new ActionResult { Success = true, Message = message, Data = data };
        }
    }

    /// <summary>
    /// Interface for all agent actions
    /// </summary>
    public interface IAction {
        /// <summary>
        /// Unique name of the action (e.g., "move", "wait", "interact")
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Description for the AI to understand what this action does
        /// </summary>
        string Description { get; }

        /// <summary>
        /// List of parameter names this action accepts
        /// </summary>
        string[] Parameters { get; }

        /// <summary>
        /// Execute the action
        /// </summary>
        ActionResult Execute(Agent agent, World world, Dictionary<string, string> parameters);
    }
}
