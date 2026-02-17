using System;
using System.Collections.Generic;

namespace OpenWorld {

    public class PathfindingEvent {
        public string Event { get; set; }
        public Dictionary<string, object> Data { get; set; }

        public PathfindingEvent(string eventName, Dictionary<string, object> data) {
            Event = eventName;
            Data = data;
        }
    }

    public class PathfindingState {
        public bool IsActive { get; private set; }
        public List<Vector> CurrentPath { get; private set; }
        public int PathIndex { get; private set; }
        public Vector Destination { get; private set; }

        private int _tickCounter = 0;
        private const int TicksPerStep = 5;  // 80ms per tile at 16ms/tick
        private int _stepsCompleted = 0;
        private List<string> _itemsCollected = new List<string>();
        private int _doorsOpened = 0;

        /// <summary>
        /// Called every tick from the main loop.
        /// Returns a PathfindingEvent if something notable happened, null otherwise.
        /// </summary>
        public PathfindingEvent Step(Agent agent, World world) {
            if (!IsActive) return null;

            _tickCounter++;
            if (_tickCounter < TicksPerStep) return null;
            _tickCounter = 0;

            // Get next position
            if (PathIndex >= CurrentPath.Count) {
                // Shouldn't happen, but handle gracefully
                return Stop("completed");
            }

            Vector next = CurrentPath[PathIndex];
            char[,] grid = world.GetWorld();
            char cell = grid[next.X, next.Y];

            // Check what's at the next position
            if (cell == World.DoorClosed) {
                // Stop one tile before the door — agent is already at current position
                IsActive = false;
                int stepsRemaining = CurrentPath.Count - PathIndex;

                return new PathfindingEvent("stopped_door", new Dictionary<string, object> {
                    { "position", new Dictionary<string, object> { { "x", Globals.posX }, { "y", Globals.posY } } },
                    { "door_position", new Dictionary<string, object> { { "x", next.X }, { "y", next.Y } } },
                    { "steps_completed", _stepsCompleted },
                    { "steps_remaining", stepsRemaining },
                    { "items_collected", _itemsCollected },
                    { "doors_opened", _doorsOpened }
                });
            }

            if (cell == '#' || cell == '\u2261') {
                // Path is blocked (shouldn't happen with A* but be safe)
                return Stop("path_blocked");
            }

            // Note: interior object symbols (B, C, D, F) are passable - agent walks onto them

            // Move agent to next position
            agent.SetPosition(next.X, next.Y);
            _stepsCompleted++;

            // Auto-collect stars
            if (cell == World.Star) {
                if (world.TryCollectStar(next.X, next.Y)) {
                    _itemsCollected.Add("star");
                }
            }

            PathIndex++;

            // Check if arrived at destination
            if (PathIndex >= CurrentPath.Count) {
                IsActive = false;
                return new PathfindingEvent("arrived", new Dictionary<string, object> {
                    { "position", new Dictionary<string, object> { { "x", Globals.posX }, { "y", Globals.posY } } },
                    { "steps_completed", _stepsCompleted },
                    { "items_collected", _itemsCollected },
                    { "doors_opened", _doorsOpened },
                    { "score", Globals.Score }
                });
            }

            // Normal move, no event
            return null;
        }

        /// <summary>
        /// Start a new pathfinding operation.
        /// </summary>
        public void StartPath(List<Vector> path, Vector destination) {
            CurrentPath = path;
            Destination = destination;
            PathIndex = 0;
            IsActive = true;
            _tickCounter = 0;
            _stepsCompleted = 0;
            _itemsCollected = new List<string>();
            _doorsOpened = 0;
        }

        /// <summary>
        /// Halt current pathfinding and go idle.
        /// </summary>
        public PathfindingEvent Stop(string reason) {
            if (!IsActive) return null;

            IsActive = false;
            int stepsRemaining = CurrentPath != null ? CurrentPath.Count - PathIndex : 0;

            return new PathfindingEvent("halted", new Dictionary<string, object> {
                { "position", new Dictionary<string, object> { { "x", Globals.posX }, { "y", Globals.posY } } },
                { "steps_completed", _stepsCompleted },
                { "steps_remaining", stepsRemaining },
                { "reason", reason },
                { "items_collected", _itemsCollected },
                { "doors_opened", _doorsOpened }
            });
        }
    }
}
