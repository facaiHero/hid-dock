# hid-dock

OpenClaw skill + C# CLI to control the Acasis Flow HID dock (VID=0x35e6 PID=0xa4ac).

Connects to the dock over USB HID, switches the screen view (dataSync / shortcuts / video / pcRemote), reads input reports, and sends raw payloads using the 64-byte protocol.

## Install (OpenClaw)

```bash
openclaw skills install @facaiHero/hid-dock
```

## Commands

```
hid-dock.exe info              # open device, print capabilities
hid-dock.exe list              # list all HID devices
hid-dock.exe view shortcuts    # switch to 快捷操作
hid-dock.exe view dataSync     # switch to 数据同步
hid-dock.exe read 1 2000       # read input reports
hid-dock.exe send 01020304     # send output report
```

## Protocol

64-byte binary packet: `[0]action [1]widgetType [2]row [3]col [4]width [5]height [6-7]payload [8-63]name(UTF-8)`.

`view` sends `SET_DASHBOARD_VIEW` (action=4): view byte at offset 6 — dataSync=0, shortcuts=1, video=2, pcRemote=3.

## Build

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```
