using System;
using System.Threading;

namespace DawnwagerServer
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--clienttest") return ClientTest.Run();
            if (args.Length > 0 && args[0] == "--balance") { BalanceSim.CurveDecks = args.Length > 2 && args[2] == "curve"; BalanceSim.Tuned = args.Length > 2 && args[2] == "tuned"; return BalanceSim.Run(args.Length > 1 ? int.Parse(args[1]) : 150); }
            if (args.Length > 0 && args[0] == "--selftest") return SelfTest.Run(args.Length > 1 ? int.Parse(args[1]) : 40);
            int port = args.Length > 0 ? int.Parse(args[0]) : 7777;
            var server = new GameServer();
            server.Start(port);
            Console.WriteLine("Dawnwager server listening on port " + server.Port);
            var done = new ManualResetEventSlim();
            Console.CancelKeyPress += (_, e) => { e.Cancel = true; done.Set(); };
            while (!done.Wait(60000))
                Console.WriteLine(DateTime.UtcNow.ToString("u") + " rooms " + server.ActiveRooms + " queued " + server.QueuedPlayers + " finished " + server.Completed);
            server.Stop();
            return 0;
        }
    }
}
