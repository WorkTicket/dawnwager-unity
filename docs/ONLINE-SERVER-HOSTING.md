# Hosting the Dawnwager matchmaking server

The server is a small .NET 8 console app (`Server/DawnwagerServer`) that links the Core engine and Net layer. It pairs queued players, runs the authoritative turn clock and relays moves in deterministic lockstep.

## Build and test
```
cd Server/DawnwagerServer
dotnet publish -c Release -o /opt/dawnwager
dotnet /opt/dawnwager/DawnwagerServer.dll --selftest 40
dotnet /opt/dawnwager/DawnwagerServer.dll --clienttest
```

## Run
`dotnet /opt/dawnwager/DawnwagerServer.dll 7777` (default port 7777, TCP).

systemd unit `/etc/systemd/system/dawnwager.service`:
```
[Unit]
Description=Dawnwager server
After=network.target
[Service]
ExecStart=/usr/bin/dotnet /opt/dawnwager/DawnwagerServer.dll 7777
Restart=always
User=dawnwager
[Install]
WantedBy=multi-user.target
```
Then `systemctl enable --now dawnwager`. Open the port: `ufw allow 7777/tcp` (and the cloud provider's firewall).

## Point the client at it
Set `OnlineServerDefault` in `Assets/Scripts/Client/Online.cs` to `"your.host:7777"` before building. For testing, set the PlayerPrefs key `wolfsun.server` to the same value. With no server set, the queue falls back to an AI opponent.

## Limits
Plain TCP, no TLS or accounts yet: put it behind a firewall rule or add auth before a public launch. The turn clock is 90 s (30 s for the opening). A dropped player concedes.
