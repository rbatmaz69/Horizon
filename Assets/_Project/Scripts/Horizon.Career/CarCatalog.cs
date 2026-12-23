namespace Horizon.Career
{
    /// <summary>How a car is come by.</summary>
    public enum CarSource
    {
        /// <summary>Bought, once the driver level allows it.</summary>
        Dealer = 0,

        /// <summary>Given for discoveries in the journal, once the driver level allows it as well.</summary>
        Journal = 1,

        /// <summary>Won from the last boss.</summary>
        Boss = 2,
    }

    /// <summary>What every car costs and asks for. The order is the order of the bodies: append only.</summary>
    public readonly struct CarOffer
    {
        public readonly string Name;
        public readonly int Price;
        public readonly int Level;
        public readonly CarSource Source;

        /// <summary>Discoveries needed, for a car out of the journal.</summary>
        public readonly int Finds;

        /// <summary>What the bench made of it, for the simulator. The game computes it from the car.</summary>
        public readonly int Index;

        public CarOffer(string name, int index, int price, int level, CarSource source = CarSource.Dealer, int finds = 0)
        {
            Name = name;
            Index = index;
            Price = price;
            Level = level;
            Source = source;
            Finds = finds;
        }

        public CarClass Class => CarClasses.Of(Index);
    }

    public static class CarCatalog
    {
        public static readonly CarOffer[] All =
        {
            new CarOffer("Fastback", 537, 46000, 17),
            new CarOffer("Estate", 383, 14000, 4),
            new CarOffer("Van", 163, 9000, 3),
            new CarOffer("Pickup", 256, 15000, 5),
            new CarOffer("Hatchback", 376, 12000, 1),
            new CarOffer("Coupe", 590, 92000, 28),
            new CarOffer("Liftback", 570, 78000, 25),
            new CarOffer("Saloon", 409, 13000, 1),
            new CarOffer("Notchback", 432, 16000, 1),
            new CarOffer("Offroader", 210, 17000, 6),
            new CarOffer("Camper", 150, 0, 3, CarSource.Journal, 10),
            new CarOffer("Rally", 451, 0, 12, CarSource.Journal, 23),
            new CarOffer("Roadster", 395, 0, 8, CarSource.Journal, 40),
            new CarOffer("Compact", 455, 28000, 10),
            new CarOffer("Rotary", 565, 84000, 26),
            new CarOffer("Rear Engine", 665, 165000, 34),
            new CarOffer("Supersport", 790, 320000, 42),
            new CarOffer("Prototype", 860, 0, 50, CarSource.Boss),
        };

        /// <summary>One of these is given away at the very beginning.</summary>
        public static readonly int[] Starters = { 4, 7, 8 };

        public static bool IsStarter(int car) => System.Array.IndexOf(Starters, car) >= 0;
    }
}
