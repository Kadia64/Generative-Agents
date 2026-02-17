using System;
using System.Threading;
using OpenWorld.Actions;

namespace OpenWorld {
    class Program {
        private static TcpServer _server;
        private static ActionRegistry _actions;
        private static PathfindingState _pathfindingState;
        private static int _tick = 0;
        private static WorldTime _worldTime;

        static void Main(string[] args) {

            Screen.ConsoleConfig();

            // Initialize world time (starts at 5:00 AM, 1 real second = 1 game minute)
            _worldTime = new WorldTime(startHour: 5, startMinute: 0);

            // Initialize action registry and pathfinding
            _actions = new ActionRegistry();
            _pathfindingState = new PathfindingState();
            PathfindAction.State = _pathfindingState;
            GoToAction.State = _pathfindingState;

            // Start TCP server
            _server = new TcpServer();
            _server.Start(5000);

            var world = new World(Globals.WorldLength, Globals.WorldHeight);
            world.SetWorldObjects();

            int startPositionX = 13;
            int startPositionY = 7;
            Agent agent1 = new Agent(startPositionX, startPositionY);

            // Initialize global position
            Globals.posX = startPositionX;
            Globals.posY = startPositionY;

            // Draw initial frame
            world.DrawBorders();
            world.Draw();
            agent1.Draw();
            DisplayMessage("Waiting for client connection...");

            while (true) {

                // Handle TCP messages
                HandleTcpMessages(world, agent1);

                // Step pathfinding (moves agent along A* path)
                if (_pathfindingState.IsActive) {
                    var pfEvent = _pathfindingState.Step(agent1, world);
                    if (pfEvent != null) {
                        // Update agent mode on pathfind events
                        if (pfEvent.Event == "arrived" || pfEvent.Event == "stopped_door") {
                            Globals.AgentMode = "arrived";
                        } else if (pfEvent.Event == "halted") {
                            Globals.AgentMode = "thinking";
                        }

                        var eventMsg = Protocol.CreatePathfindEvent(pfEvent.Event, pfEvent.Data);
                        _server.SendMessage(Protocol.Serialize(eventMsg));
                        DisplayMessage($"Pathfind: {pfEvent.Event}");
                    }
                }

                DisplayConnectionStatus();
                DisplayWorldTime();

                // Frame rate limit (~60 fps)
                Thread.Sleep(16);

                // update

                var userInput = Input.GetUserInput();
                if (userInput == Direction.Interact) {
                    if (world.TryToggleDoor(Globals.posX, Globals.posY)) {
                        DisplayMessage("Door toggled");
                    }
                } else {
                    agent1.Update(userInput, world.GetWorld());
                    world.TryCollectStar(Globals.posX, Globals.posY);
                }

                world.Update();

                // draw

                world.DrawBorders();
                world.Draw();
                agent1.Draw();

                _tick++;
            }
        }

        static void HandleTcpMessages(World world, Agent agent) {
            string message = _server.ReceiveMessage();
            if (message == null) return;

            var parsed = Protocol.ParseMessage(message);
            if (parsed == null) return;

            switch (parsed) {
                case PingMessage _:
                    // Respond with pong
                    var pongMsg = new PongMessage { Tick = _tick };
                    _server.SendMessage(Protocol.Serialize(pongMsg));
                    DisplayMessage("Ping received, pong sent");
                    break;

                case GetStateMessage _:
                    // Transition arrived -> thinking when state is requested
                    if (Globals.AgentMode == "arrived") {
                        Globals.AgentMode = "thinking";
                    }

                    // Send current state
                    var stateMsg = Protocol.CreateStateMessage(
                        _tick,
                        Globals.posX,
                        Globals.posY,
                        world.GetWorld(),
                        world,
                        _worldTime,
                        _actions.GetAvailableActions()
                    );
                    _server.SendMessage(Protocol.Serialize(stateMsg));
                    break;

                case ActionMessage actionMsg:
                    DisplayMessage($"Action: {actionMsg.Action}");

                    // Execute through action registry
                    var result = _actions.Execute(
                        actionMsg.Action,
                        agent,
                        world,
                        actionMsg.Params
                    );

                    // Send result
                    var resultMsg = Protocol.CreateResultMessage(
                        result.Success,
                        actionMsg.Action,
                        result.Message,
                        result.Data
                    );
                    _server.SendMessage(Protocol.Serialize(resultMsg));
                    break;
            }
        }

        static void DisplayMessage(string text) {
            ServerLog.Log($"[Server] {text}");
        }

        static void DisplayConnectionStatus() {
            if (Globals.ClientConnected) {
                Screen.WriteLine("[Connected]    ", 0, 0);
            } else {
                Screen.WriteLine("[Waiting...]   ", 0, 0);
            }
        }

        static void DisplayWorldTime() {
            Screen.WriteLine($"  {_worldTime.FullTimeString12Hr} ({_worldTime.Period})    ", 20, 0);
        }
    }
}
