using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenWorld {
    public static class Globals {

        public static bool ClientConnected = false;

        public static int WorldLength = 100;
        public static int WorldHeight = 30;

        public static int WorldStartX = 20;
        public static int WorldStartY = 8;


        public static int posX;
        public static int posY;

        public static int Score = 0;
        public static int StarsCollected = 0;

        public static string AgentMode = "thinking";  // thinking, moving, arrived, interacting
        public static string CurrentBuilding = "";      // building id or empty
        public static string MovingTo = "";             // destination description
    }
}
