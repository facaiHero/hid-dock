---
name: hid-dock
description: "Connect to and control the Acasis Flow HID dock hardware (VID=0x35e6 PID=0xa4ac, 64-byte reports). Use when: the user asks to connect, check, switch view/page, read from, or send to the HID dock / 扩展坞 / Flow View device. Switches the dock screen between 数据同步(dataSync) and 快捷操作(shortcuts), inspects connection, reads reports, and sends raw payloads. NOT for: generic mouse/keyboard automation or other vendors' HID devices."
metadata:
  openclaw:
    emoji: "🔌"
    requires:
      bins: []
---

# HID Dock Skill

Connect to and control the Acasis Flow HID dock (VID `0x35e6` / PID `0xa4ac`, 64-byte reports).

## When to Use

✅ **USE this skill when:**

- "连一下我的 HID 扩展坞" / "connect the dock" / "连上设备" → run `info`
- "切换到数据同步" / "切到数据同步页" → run `view dataSync`
- "切换到快捷操作" / "切到快捷页" → run `view shortcuts`
- "切换到视频" → `view video` ; "切换到PC遥控" → `view pcRemote`
- "检查扩展坞连接状态" / "check connection" → run `info`
- "读扩展坞数据" → run `read`
- "发送指令到扩展坞" → run `send`

## When NOT to Use

❌ **DON'T use this skill when:**

- Generic mouse/keyboard automation → use a desktop-control skill
- Other vendors' HID devices → VID/PID will not match

## Commands

All commands target the fixed device VID=0x35e6 PID=0xa4ac.

### Switch dock view (切页面)

```bash
"C:\Users\Administrator\Documents\Codex\2026-07-06\ai-hid-app-c-a-hid\hid-dock\publish\hid-dock.exe" view dataSync
"C:\Users\Administrator\Documents\Codex\2026-07-06\ai-hid-app-c-a-hid\hid-dock\publish\hid-dock.exe" view shortcuts
```

Sends a 64-byte SET_DASHBOARD_VIEW packet (action=4, view byte at offset 6):
`dataSync`=数据同步(0), `shortcuts`=快捷操作(1), `video`=视频(2), `pcRemote`=PC遥控(3).
On success prints `SENT view='<name>' (viewByte=<n>). 64-byte packet: ...`.

### Verify connection

```bash
"C:\Users\Administrator\Documents\Codex\2026-07-06\ai-hid-app-c-a-hid\hid-dock\publish\hid-dock.exe" info
```

Opens the device; on success ends with `CONNECTED. Device is open and ready.`.
If `OpenDevice() failed`, another app holds the HID — tell the user to close AcasisFlowDeskAi and retry.

### List all HID devices

```bash
"C:\Users\Administrator\Documents\Codex\2026-07-06\ai-hid-app-c-a-hid\hid-dock\publish\hid-dock.exe" list
```

Marks the target with `<== TARGET`. Use if `info` can't find the device (check it's plugged/powered).

### Read input reports

```bash
"C:\Users\Administrator\Documents\Codex\2026-07-06\ai-hid-app-c-a-hid\hid-dock\publish\hid-dock.exe" read 1 2000
```

### Send raw payload

```bash
"C:\Users\Administrator\Documents\Codex\2026-07-06\ai-hid-app-c-a-hid\hid-dock\publish\hid-dock.exe" send 01020304
```

## Notes

- Device must be physically connected and powered. Run `list` first if `info`/`view` say "not found".
- HID is exclusive: only one program may hold the device open at a time. Close AcasisFlowDeskAi before using.
- 64-byte protocol: [0]=action [1]widgetType [2]row [3]col [4]width [5]height [6-7]payload [8-63]name(UTF-8).
