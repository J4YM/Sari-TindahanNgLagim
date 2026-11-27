# SQLite plugin (save data)

The game saves to a SQLite file at `Application.persistentDataPath/save.db` using sqlite-net.
Game code: `Assets/Scripts/Save/` (`SaveService`, `SaveMapper`, `SaveCoordinator`).

## What is in this folder

| File | What it is | Used on |
| --- | --- | --- |
| `Windows/x86_64/sqlite3.dll` | Native SQLite, 64-bit Windows | Unity Editor and Windows builds |
| `Android/arm64-v8a/libsqlite3.so` | Native SQLite, ARM64 | Android phones (64-bit) |

The managed side is `Assets/Scripts/Save/ThirdParty/SQLite.cs` (sqlite-net 1.9.172, one source file).
It calls the native library by the name `sqlite3`, which is why the two files above have that name.

## Where the files came from (all from nuget.org, unmodified apart from the rename)

| Part | Package | Version | License |
| --- | --- | --- | --- |
| `SQLite.cs` | sqlite-net (praeclarum/sqlite-net, tag v1.9.172) | 1.9.172 | MIT |
| Windows DLL | `SQLitePCLRaw.lib.e_sqlite3`, `runtimes/win-x64/native/e_sqlite3.dll` | 2.1.10 | Apache-2.0 |
| Android library | `SQLitePCLRaw.lib.e_sqlite3.android`, `.aar` > `jni/arm64-v8a/libe_sqlite3.so` | 2.1.10 | Apache-2.0 |

SQLite itself is public domain. Credit these in the project documentation.

## Setting up the Android (ARM64) plugin

1. Check `Assets/Plugins/SQLite/Android/arm64-v8a/libsqlite3.so` exists.
2. Run the menu **Tindahan > Fix SQLite Plugin Settings**. It marks the file as Android only, CPU ARM64
   (and the DLL as Windows x64 only). You can check it in the Inspector: select the file and read
   "Select platforms for plugin".
3. **Project Settings > Player > Android > Other Settings**:
   - Scripting Backend: **IL2CPP**
   - Target Architectures: tick **ARM64** (untick ARMv7 unless you also add its library, see below)
4. Build. Nothing else is needed: the file is copied into the APK under `lib/arm64-v8a/`.

To test on a phone, press a few buttons in a night, then check `save.db` appears in the app's data folder
(`adb shell run-as <package> ls files`).

### Supporting old 32-bit phones (ARMv7), optional

Add `jni/armeabi-v7a/libe_sqlite3.so` from the same `.aar` as
`Assets/Plugins/SQLite/Android/armeabi-v7a/libsqlite3.so`, set it to Android, CPU ARMv7, and tick ARMv7
in Target Architectures. Most phones from the last several years are ARM64, so this is usually not needed.

## Troubleshooting

- `DllNotFoundException: sqlite3` in the Editor: run **Tindahan > Fix SQLite Plugin Settings**, then restart Unity
  (Unity keeps a loaded native DLL locked until it closes).
- Want to start fresh while testing: **Tindahan > Delete Save File**.
