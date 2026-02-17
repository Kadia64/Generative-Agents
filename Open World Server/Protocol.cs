using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using OpenWorld.WorldObjects;

namespace OpenWorld {

    // Base message class
    public class BaseMessage {
        [JsonPropertyName("type")]
        public string Type { get; set; }
    }

    // Ping message to check connection
    public class PingMessage : BaseMessage {
        public PingMessage() {
            Type = "ping";
        }
    }

    // Pong response
    public class PongMessage : BaseMessage {
        [JsonPropertyName("tick")]
        public int Tick { get; set; }

        public PongMessage() {
            Type = "pong";
        }
    }

    // Request to get current game state
    public class GetStateMessage : BaseMessage {
        public GetStateMessage() {
            Type = "get_state";
        }
    }

    // Agent state data
    public class AgentState {
        [JsonPropertyName("x")]
        public int X { get; set; }

        [JsonPropertyName("y")]
        public int Y { get; set; }
    }

    // View data containing the visible grid
    public class ViewData {
        [JsonPropertyName("grid")]
        public List<List<string>> Grid { get; set; }

        public ViewData() {
            Grid = new List<List<string>>();
        }
    }

    // State response message
    public class StateMessage : BaseMessage {
        [JsonPropertyName("tick")]
        public int Tick { get; set; }

        [JsonPropertyName("agent")]
        public AgentState Agent { get; set; }

        [JsonPropertyName("view")]
        public ViewData View { get; set; }

        [JsonPropertyName("available_actions")]
        public string[] AvailableActions { get; set; }

        [JsonPropertyName("score")]
        public int Score { get; set; }

        [JsonPropertyName("stars_collected")]
        public int StarsCollected { get; set; }

        [JsonPropertyName("agent_mode")]
        public string AgentMode { get; set; }

        [JsonPropertyName("current_building")]
        public string CurrentBuilding { get; set; }

        [JsonPropertyName("buildings")]
        public List<BuildingInfo> Buildings { get; set; }

        [JsonPropertyName("world_time")]
        public string WorldTime { get; set; }

        [JsonPropertyName("world_day")]
        public int WorldDay { get; set; }

        [JsonPropertyName("time_period")]
        public string TimePeriod { get; set; }

        [JsonPropertyName("debug_log")]
        public List<string> DebugLog { get; set; }

        public StateMessage() {
            Type = "state";
            Agent = new AgentState();
            View = new ViewData();
            DebugLog = new List<string>();
        }
    }

    // Action request from client
    public class ActionMessage : BaseMessage {
        [JsonPropertyName("action")]
        public string Action { get; set; }

        [JsonPropertyName("params")]
        public Dictionary<string, string> Params { get; set; }

        public ActionMessage() {
            Type = "action";
            Params = new Dictionary<string, string>();
        }
    }

    // Result response for actions
    public class ResultMessage : BaseMessage {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("action")]
        public string Action { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }

        [JsonPropertyName("data")]
        public Dictionary<string, object> Data { get; set; }

        public ResultMessage() {
            Type = "result";
        }
    }

    // Server-pushed pathfinding event
    public class PathfindEventMessage : BaseMessage {
        [JsonPropertyName("event")]
        public string Event { get; set; }

        [JsonPropertyName("data")]
        public Dictionary<string, object> Data { get; set; }

        public PathfindEventMessage() {
            Type = "pathfind_event";
        }
    }

    public class BuildingObjectInfo {
        [JsonPropertyName("name")]
        public string Name { get; set; }
        [JsonPropertyName("x")]
        public int X { get; set; }
        [JsonPropertyName("y")]
        public int Y { get; set; }
    }

    public class BuildingInfo {
        [JsonPropertyName("id")]
        public string Id { get; set; }
        [JsonPropertyName("name")]
        public string Name { get; set; }
        [JsonPropertyName("entrance")]
        public Dictionary<string, int> Entrance { get; set; }
        [JsonPropertyName("objects")]
        public List<BuildingObjectInfo> Objects { get; set; }
    }

    // Protocol handler for serialization/deserialization
    public static class Protocol {
        private static readonly JsonSerializerOptions _options = new JsonSerializerOptions {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public static string Serialize<T>(T message) {
            return JsonSerializer.Serialize(message, _options);
        }

        public static T Deserialize<T>(string json) {
            return JsonSerializer.Deserialize<T>(json, _options);
        }

        public static BaseMessage ParseMessage(string json) {
            try {
                using (JsonDocument doc = JsonDocument.Parse(json)) {
                    string type = doc.RootElement.GetProperty("type").GetString();

                    switch (type) {
                        case "ping":
                            return new PingMessage();

                        case "get_state":
                            return new GetStateMessage();

                        case "action":
                            return JsonSerializer.Deserialize<ActionMessage>(json, _options);

                        default:
                            ServerLog.Log($"[Protocol] Unknown message type: {type}");
                            return null;
                    }
                }
            }
            catch (Exception ex) {
                ServerLog.Log($"[Protocol] Parse error: {ex.Message}");
                return null;
            }
        }

        // Create a state message from current game state
        public static StateMessage CreateStateMessage(int tick, int agentX, int agentY, char[,] worldGrid, World world, WorldTime worldTime, string[] availableActions = null) {
            var state = new StateMessage {
                Tick = tick,
                Agent = new AgentState { X = agentX, Y = agentY },
                View = new ViewData(),
                AvailableActions = availableActions ?? new string[0],
                Score = Globals.Score,
                StarsCollected = Globals.StarsCollected
            };

            // Drain buffered debug messages
            state.DebugLog = ServerLog.Drain();

            // World time (12-hour format for better LLM understanding)
            state.WorldTime = worldTime.TimeString12Hr;
            state.WorldDay = worldTime.Day;
            state.TimePeriod = worldTime.Period;

            // Agent state
            state.AgentMode = Globals.AgentMode;

            // Current building
            var currentBuilding = world.GetBuildingAt(agentX, agentY);
            state.CurrentBuilding = currentBuilding?.Id;
            Globals.CurrentBuilding = currentBuilding?.Id ?? "";

            // Building data
            state.Buildings = new List<BuildingInfo>();
            foreach (var b in world.GetAllBuildings()) {
                var info = new BuildingInfo {
                    Id = b.Id,
                    Name = b.Name,
                    Entrance = new Dictionary<string, int> { { "x", b.EntranceX }, { "y", b.EntranceY } },
                    Objects = new List<BuildingObjectInfo>()
                };
                foreach (var obj in b.Objects) {
                    info.Objects.Add(new BuildingObjectInfo {
                        Name = obj.Name,
                        X = obj.WorldX,
                        Y = obj.WorldY
                    });
                }
                state.Buildings.Add(info);
            }

            // Create a view around the agent (5x5 grid centered on agent)
            int viewRadius = 2;
            for (int dy = -viewRadius; dy <= viewRadius; dy++) {
                var row = new List<string>();
                for (int dx = -viewRadius; dx <= viewRadius; dx++) {
                    int wx = agentX + dx;
                    int wy = agentY + dy;

                    if (wx >= 0 && wx < Globals.WorldLength && wy >= 0 && wy < Globals.WorldHeight) {
                        char cell = worldGrid[wx, wy];
                        if (dx == 0 && dy == 0) {
                            row.Add("@"); // Agent position
                        }
                        else if (cell == '\0' || cell == ' ') {
                            row.Add("."); // Empty space
                        }
                        else {
                            row.Add(cell.ToString());
                        }
                    }
                    else {
                        row.Add("#"); // Out of bounds
                    }
                }
                state.View.Grid.Add(row);
            }

            return state;
        }

        // Create a pathfind event message
        public static PathfindEventMessage CreatePathfindEvent(string eventName, Dictionary<string, object> data) {
            return new PathfindEventMessage {
                Event = eventName,
                Data = data
            };
        }

        // Create a result message
        public static ResultMessage CreateResultMessage(bool success, string action, string message, Dictionary<string, object> data = null) {
            return new ResultMessage {
                Success = success,
                Action = action,
                Message = message,
                Data = data
            };
        }
    }
}
