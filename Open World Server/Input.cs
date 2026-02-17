using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenWorld {
    public static class Input {


        public static Direction GetUserInput() {
            if (Console.KeyAvailable) {
                ConsoleKeyInfo key = Console.ReadKey(true);
                switch (key.Key) {
                    case ConsoleKey.A:
                        return Direction.Left;
                    case ConsoleKey.D:
                        return Direction.Right;
                    case ConsoleKey.W:
                        return Direction.Up;
                    case ConsoleKey.S:
                        return Direction.Down;
                    case ConsoleKey.Spacebar:
                        return Direction.Interact;
                    default:
                        return Direction.None;
                }
            }
            return Direction.None;
        }

        public static Direction GetAgentInput() {
            return Direction.None;
        }


    }
    public enum Direction {
        Left, Right, Up, Down, Interact, None
    }

}
