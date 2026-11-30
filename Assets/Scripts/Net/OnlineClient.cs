using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Wolfsun.Net
{
    /// <summary>
    /// The game's connection to a match server: one JSON object per line over TCP. It is free of Unity types, so the same
    /// class runs in the game and in the server's self-test. All network work happens on background threads; the game
    /// calls <see cref="Poll"/> from its Update loop to receive messages on the main thread.
    /// </summary>
    public sealed class OnlineClient : IDisposable
    {
        /// <summary>Set once by the host: Unity uses JsonUtility, the server tests use System.Text.Json.</summary>
        public static Func<NetMsg, string> Serialize;
        public static Func<string, NetMsg> Deserialize;

        public enum LinkState { Idle, Connecting, Connected, Failed, Closed }

        private readonly ConcurrentQueue<NetMsg> inbox = new ConcurrentQueue<NetMsg>();
        private readonly ConcurrentQueue<string> outbox = new ConcurrentQueue<string>();
        private readonly ManualResetEventSlim wake = new ManualResetEventSlim(false);
        private TcpClient tcp;
        private volatile bool disposed;
        private volatile int state = (int)LinkState.Idle;
        private volatile string failure = "";

        public LinkState State => (LinkState)state;
        public string Failure => failure;

        /// <summary>Starts connecting in the background and sends the hello as soon as the link is up.</summary>
        public void Connect(string host, int port, string playerId, string name, int timeoutMs = 4000)
        {
            if (State == LinkState.Connecting || State == LinkState.Connected) return;
            state = (int)LinkState.Connecting;
            failure = "";
            var thread = new Thread(() => Run(host, port, playerId, name, timeoutMs)) { IsBackground = true, Name = "Dawnwager online" };
            thread.Start();
        }

        private void Run(string host, int port, string playerId, string name, int timeoutMs)
        {
            try
            {
                tcp = new TcpClient { NoDelay = true };
                var connect = tcp.ConnectAsync(host, port);
                if (!connect.Wait(timeoutMs)) throw new TimeoutException("The server did not answer.");
                var stream = tcp.GetStream();
                var reader = new StreamReader(stream, new UTF8Encoding(false));
                var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
                state = (int)LinkState.Connected;
                var hello = NetMsg.Of("hello");
                hello.protocol = NetMsg.ProtocolVersion;
                hello.playerId = playerId;
                hello.name = name;
                writer.WriteLine(Serialize(hello));

                var readThread = new Thread(() => ReadLoop(reader)) { IsBackground = true, Name = "Dawnwager online read" };
                readThread.Start();
                while (!disposed && State == LinkState.Connected)
                {
                    wake.Wait(250);
                    wake.Reset();
                    while (outbox.TryDequeue(out var line)) writer.WriteLine(line);
                }
            }
            catch (Exception e)
            {
                if (!disposed && State != LinkState.Closed) Fail(e.InnerException != null ? e.InnerException.Message : e.Message);
            }
        }

        private void ReadLoop(StreamReader reader)
        {
            try
            {
                string line;
                while (!disposed && (line = reader.ReadLine()) != null)
                {
                    NetMsg msg = null;
                    try { msg = Deserialize(line); } catch (Exception) { }
                    if (msg != null) inbox.Enqueue(msg);
                }
                if (!disposed && State == LinkState.Connected) { state = (int)LinkState.Closed; failure = "The connection to the server closed."; }
            }
            catch (Exception e)
            {
                if (!disposed) Fail(e.Message);
            }
        }

        private void Fail(string reason)
        {
            failure = string.IsNullOrEmpty(reason) ? "Could not reach the server." : reason;
            state = (int)LinkState.Failed;
        }

        /// <summary>Queues a message; it is sent from the network thread.</summary>
        public void Send(NetMsg msg)
        {
            if (disposed || msg == null) return;
            outbox.Enqueue(Serialize(msg));
            wake.Set();
        }

        /// <summary>Returns the next received message, or null. Call from the main thread.</summary>
        public NetMsg Poll() => inbox.TryDequeue(out var msg) ? msg : null;

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            state = (int)LinkState.Closed;
            wake.Set();
            try { tcp?.Close(); } catch (Exception) { }
        }
    }
}
