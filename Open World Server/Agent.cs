using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenWorld {
    public class Agent {


        public char AgentCharacter = '@';
        private int PositionX, PositionY;
        private Direction agentLastDirection = Direction.None;

        public Agent(int startX, int startY) {
            this.PositionX = startX;
            this.PositionY = startY;
        }

        public void Update(Direction input, char[,] world) {
            agentLastDirection = input;            

            if (input == Direction.Right) {
                ++PositionX;
                Erase(PositionX - 1, PositionY);
                CheckBoundaries();
                if (IsBlocked(world[PositionX, PositionY])) {
                    --PositionX;
                }
            }
            if (input == Direction.Left) {
                --PositionX;
                Erase(PositionX + 1, PositionY);
                CheckBoundaries();
                if (IsBlocked(world[PositionX, PositionY])) {
                    ++PositionX;
                }
            }
            if (input == Direction.Up) {
                --PositionY;
                Erase(PositionX, PositionY + 1);
                CheckBoundaries();
                if (IsBlocked(world[PositionX, PositionY])) {
                    ++PositionY;
                }
            }
            if (input == Direction.Down) {
                ++PositionY;
                Erase(PositionX, PositionY - 1);
                CheckBoundaries();
                if (IsBlocked(world[PositionX, PositionY])) {
                    --PositionY;
                }
            }

            Globals.posX = PositionX;
            Globals.posY = PositionY;

        }    
        private void Erase(int x, int y) {
            Screen.WriteLine(' ', x + Globals.WorldStartX, y + Globals.WorldStartY);
        }
        private void CheckBoundaries() {
            if (PositionX < 0) {
                PositionX = 0;
            }
            if (PositionX >= Globals.WorldLength - 1) {
                PositionX = Globals.WorldLength - 1;
            }
            if (PositionY < 0) {
                PositionY = 0;
            }
            if (PositionY >= Globals.WorldHeight - 1) {
                PositionY = Globals.WorldHeight - 1;
            }            
        }
        private bool IsBlocked(char cell) {
            return cell == '#' || cell == '≡' || cell == World.DoorClosed;
        }

        public void SetPosition(int x, int y) {
            Erase(PositionX, PositionY);
            PositionX = x;
            PositionY = y;
            Globals.posX = x;
            Globals.posY = y;
        }

        public void Draw() {
            Screen.WriteLine(AgentCharacter, PositionX + Globals.WorldStartX, PositionY + Globals.WorldStartY);
        }

    }
}
