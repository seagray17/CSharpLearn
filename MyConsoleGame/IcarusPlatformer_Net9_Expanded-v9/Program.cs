using System;
using System.Text;

namespace IcarusPlatformer
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "ICARUS - 2D Action Platformer (.NET 9.0 - 5 Min Expansion)";

            var engine = new GameEngine();
            engine.Run();
        }
    }
}
