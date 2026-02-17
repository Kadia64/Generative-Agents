using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenWorld.Actions {

    /// <summary>
    /// Registry of all available actions. Add new actions here.
    /// </summary>
    public class ActionRegistry {
        private readonly Dictionary<string, IAction> _actions = new Dictionary<string, IAction>();

        public ActionRegistry() {
            // Register all actions here
            Register(new MoveAction());
            Register(new WaitAction());
            Register(new InteractAction());
            Register(new ScanAction());
            Register(new ChainAction());
            Register(new PathfindAction());
            Register(new HaltAction());
            Register(new GoToAction());
        }

        private void Register(IAction action) {
            _actions[action.Name.ToLower()] = action;
            ServerLog.Log($"[ActionRegistry] Registered action: {action.Name}");
        }

        /// <summary>
        /// Get an action by name
        /// </summary>
        public IAction GetAction(string name) {
            if (_actions.TryGetValue(name.ToLower(), out IAction action)) {
                return action;
            }
            return null;
        }

        /// <summary>
        /// Execute an action by name
        /// </summary>
        public ActionResult Execute(string actionName, Agent agent, World world, Dictionary<string, string> parameters) {
            var action = GetAction(actionName);
            if (action == null) {
                return ActionResult.Fail($"Unknown action: {actionName}");
            }

            try {
                var result = action.Execute(agent, world, parameters);

                // Decrement scan cooldown after any non-scan action
                if (actionName.ToLower() != "scan") {
                    ScanAction.DecrementCooldown();
                }

                return result;
            }
            catch (Exception ex) {
                return ActionResult.Fail($"Action error: {ex.Message}");
            }
        }

        /// <summary>
        /// Get list of all available action names
        /// </summary>
        public string[] GetAvailableActions() {
            return _actions.Keys.ToArray();
        }

        /// <summary>
        /// Get action descriptions for the AI system prompt
        /// </summary>
        public List<ActionInfo> GetActionInfo() {
            var info = new List<ActionInfo>();
            foreach (var action in _actions.Values) {
                info.Add(new ActionInfo {
                    Name = action.Name,
                    Description = action.Description,
                    Parameters = action.Parameters
                });
            }
            return info;
        }
    }

    /// <summary>
    /// Information about an action for serialization
    /// </summary>
    public class ActionInfo {
        public string Name { get; set; }
        public string Description { get; set; }
        public string[] Parameters { get; set; }
    }
}
