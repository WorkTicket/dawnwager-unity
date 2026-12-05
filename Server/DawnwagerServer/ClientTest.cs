using System;
using System.Text.Json;
using System.Threading;
using Wolfsun;
using Wolfsun.Net;

namespace DawnwagerServer
{
    /// <summary>Drives two OnlineClient instances (the class the game uses) through connect, queue, match and concede.</summary>
    public static class ClientTest
    {
        public static int Run()
        {
            var json = new JsonSerializerOptions { IncludeFields = true };
            OnlineClient.Serialize = m => JsonSerializer.Serialize(m, json);
            OnlineClient.Deserialize = l => JsonSerializer.Deserialize<NetMsg>(l, json);
            var server = new GameServer();
            server.Start(0);
            int port = server.Port;
            using var a = new OnlineClient();
            using var b = new OnlineClient();
            a.Connect("127.0.0.1", port, "alice", "Alice");
            b.Connect("127.0.0.1", port, "bob", "Bob");
            foreach (var c in new[] { a, b })
            {
                var queue = NetMsg.Of("queue");
                queue.mode = "Casual"; queue.mmr = 1500; queue.rd = 200;
                queue.hero0 = Hero.All[0].Id; queue.deck = Campaign.Starter;
                c.Send(queue);
            }
            string Wait(OnlineClient c, string type, int ms)
            {
                var end = DateTime.UtcNow.AddMilliseconds(ms);
                while (DateTime.UtcNow < end)
                {
                    var m = c.Poll();
                    if (m == null) { Thread.Sleep(10); continue; }
                    if (m.type == "error") return "error: " + m.reason;
                    if (m.type == type) return type;
                }
                return "timeout waiting for " + type + " (state " + c.State + " " + c.Failure + ")";
            }
            var results = new[] { Wait(a, "matched", 8000), Wait(b, "matched", 8000) };
            Console.WriteLine("alice: " + results[0] + " | bob: " + results[1]);
            a.Send(NetMsg.Of("concede"));
            var ra = Wait(a, "result", 4000);
            var rb = Wait(b, "result", 4000);
            Console.WriteLine("result alice: " + ra + " | bob: " + rb);
            using var dead = new OnlineClient();
            dead.Connect("127.0.0.1", 1, "x", "X", 1500);
            for (int i = 0; i < 100 && dead.State == OnlineClient.LinkState.Connecting; i++) Thread.Sleep(50);
            Console.WriteLine("unreachable server -> " + dead.State + " (" + dead.Failure + ")");
            server.Stop();
            bool ok = results[0] == "matched" && results[1] == "matched" && ra == "result" && rb == "result" && dead.State == OnlineClient.LinkState.Failed;
            Console.WriteLine(ok ? "CLIENT TEST PASSED" : "CLIENT TEST FAILED");
            return ok ? 0 : 1;
        }
    }
}
