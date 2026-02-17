using System;
using System.Collections.Generic;

namespace OpenWorld.WorldObjects {

    public static class BuildingFactory {

        public static Building CreateHome() {
            return new Building {
                Id = "home",
                Name = "Home",
                StartX = 10,
                StartY = 4,
                EntranceRelX = 4,
                EntranceRelY = 6,
                Grid = new char[,] {
                    { '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡' },
                    { '≡', ' ', ' ', ' ', ' ', ' ', ' ', ' ', '≡' },
                    { '≡', ' ', ' ', ' ', ' ', ' ', ' ', ' ', '≡' },
                    { '≡', ' ', ' ', ' ', ' ', ' ', ' ', ' ', '≡' },
                    { '≡', ' ', ' ', ' ', ' ', ' ', ' ', ' ', '≡' },
                    { '≡', ' ', ' ', ' ', ' ', ' ', ' ', ' ', '≡' },
                    { '≡', '≡', '≡', '≡', ' ', '≡', '≡', '≡', '≡' },
                },
                Objects = new List<InteriorObject> {
                    new InteriorObject { Name = "bed", RelX = 2, RelY = 2, Symbol = 'B' },
                    new InteriorObject { Name = "desk", RelX = 6, RelY = 2, Symbol = 'D' },
                }
            };
        }

        public static Building CreateShop() {
            return new Building {
                Id = "shop",
                Name = "Shop",
                StartX = 25,
                StartY = 4,
                EntranceRelX = 11,
                EntranceRelY = 6,
                Grid = new char[,] {
                    { '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡' },
                    { '≡', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', '≡' },
                    { '≡', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', '≡' },
                    { '≡', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', '≡' },
                    { '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡', '≡', ' ', ' ', ' ', '≡' },
                    { ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', '≡', ' ', ' ', ' ', '≡' },
                    { ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', '≡', '≡', ' ', '≡', '≡' },
                },
                Objects = new List<InteriorObject> {
                    new InteriorObject { Name = "computer", RelX = 2, RelY = 2, Symbol = 'C' },
                    new InteriorObject { Name = "filing_cabinet", RelX = 5, RelY = 2, Symbol = 'F' },
                }
            };
        }
    }
}
