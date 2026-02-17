using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenWorld {
    public static class Screen {


        public static void ConsoleConfig() {
            Console.SetWindowSize(200, 50);
            Console.CursorVisible = false;
        }

        public static void Write(object text, int x = -1, int y = -1) {
            if (x != -1 && y != -1) {
                Console.SetCursorPosition(x, y);
            }
            Console.WriteLine(text);
        }
        public static void WriteLine(object text, int x, int y) {
            if (x != -1 && y != -1) {
                Console.SetCursorPosition(x, y);
            }
            Console.Write(text);
        }
        public static void SetPosition(int x, int y) {
            Console.SetCursorPosition(x, y);
        }
    }
}
