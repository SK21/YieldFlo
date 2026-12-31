# YieldFlo_ESP32

YieldFlo module firmware for the ESP32 (DOIT ESP32 DEVKIT V1). Reads the
optical grain-flow sensor, the Moisture1 daughter board (ADS1115) and an
optional RPM sensor, and sends the data to the PC app over **WiFi UDP,
wired Ethernet UDP (W5500) or CAN bus** — selectable at runtime in the
web portal.

Settings are stored in EEPROM and edited through the module's web portal;
nothing needs to be recompiled to reconfigure. (For the CAN-only STM32 port
with compile-time settings, see `Modules/STM32F1`.)

## Web portal

The module always runs a WiFi access point, even in CAN mode:

- AP name: `YieldFlo_ESP32_<8 hex digits of the MAC>`; open network unless an
  AP password of 8+ characters is set in the portal.
- Portal address: `192.168.<200 + module ID>.1` (default ID 0 → `192.168.200.1`).
  A captive-portal DNS redirects any address, and mDNS answers at `yieldflo`.
- Firmware update page: `/update` (ESP2SOTA). Prebuilt images live one folder
  up (`YieldFlo_ESP32.ino.bin`).

Portal settings:

| Setting | Meaning |
|---|---|
| Comm mode | WiFi UDP, CAN bus, or Ethernet UDP (W5500) |
| Ethernet subnet | First three octets of the wired network (default `192.168.1`). Module IP is `subnet.(50 + ID)`, /24, broadcast to `subnet.255`. In Ethernet mode the portal shows W5500/link status |
| Signals | *Main only* (default), or *Main + Comp* noise rejection — only with Comp wired, without it nothing is recorded |
| Network / Password + Connect | Optional station mode: also join an existing WiFi network (default `Tractor`). If the network is out of reach the module keeps retrying, and its own hotspot stays on |
| AP password | Password for the module's own access point |
| Work switch | *Off* (default) or *On*. A switch on the header turns recording on and off in the app |
| Work switch pin | GPIO 35 (default, J7 pin 2, replaces RPM), 17, 25, 26, 34, 36 or 39. 34 and up have no internal pull-up |
| Work switch reverse | *No* (default): pin high = on. On J7 pin 2 that is the switch closed to ground. Use *Yes* for a switch wired from another pin straight to ground |

Calibration page: `/cal`. Off: set `ShowCalPage` to 1 in `YieldFlo_ESP32.ino` to show it. The app doesn't need it.

The module works out mass flow, moisture and
total mass itself, with the app's formula. It keeps up to 12 crops (yield factor, moisture
offset and scale, delay) and one baseline for all of them. The page has:

- *Set Empty*: baseline from 10 seconds with the elevator running empty.
- *Calibration run*: start, stop, enter the scale weight, and the module saves the new factor. A run goes
  on after a restart, and the page tells that there was one.

While the app is connected over WiFi or Ethernet its calibration counts, and the page can't
change it. The app still records its own values; the module's are only compared with them, in
the diagnostic log. Total mass is saved once a minute while
grain flows. The calibration is stored apart from the settings below.

Settings are validated against an EEPROM layout version (`StructVersion`, now 7).
Settings from versions 4, 5 and 6 are imported; any other version resets to defaults.

## Hardware / pins (defaults)

| Signal | GPIO | Notes |
|---|---|---|
| Optical sensor Main | 33 | 3.3 V logic — condition/divide on the board (YF1) |
| Optical sensor Comp | 32 | Same. Unused in Main-only mode |
| RPM sensor or work switch | 35 | Optional. RPM is not currently used; the app only records the value. Input-only pin, no internal pull-up |
| ADS1115 SDA | 21 | Through PCA9306 level shifter on the YF1 board |
| ADS1115 SCL | 22 | Same |
| ADS1115 ALERT/RDY | 16 | Open-drain active-low, conversion-ready interrupt |
| CAN TX | 14 | → MCP2562 TXD |
| CAN RX | 27 | ← MCP2562 RXD |
| W5500 SS | 5 | Ethernet board chip select (same wiring as AOG_RC). On the YF1, use a MIKROE ETH WIZ Click (MIKROE-1718) in the mikroBUS socket (not tested yet) |
| W5500 SCK / MISO / MOSI | 18 / 19 / 23 | VSPI defaults; W5500 also needs 3.3 V + GND |
| Debug UART | USB serial | 38400 baud, boot messages + CAN warnings |

Pin assignments live in `ModuleConfig` (EEPROM) but are not exposed on the
portal — change the defaults in the source if a board revision moves them.

## Building

Arduino IDE (or arduino-cli) with the **esp32 core** (tested with 3.3.7),
board **DOIT ESP32 DEVKIT V1**. One external library: **Ethernet_Generic**
(install via Library Manager — the same library AOG_RC uses for the W5500).
The modified ESP2SOTA OTA library is bundled in `src/ESP2SOTA_RC/` (it must
stay under `src/` so Arduino builds compile it). The `.vcxproj` / `__vm`
files are a Visual Micro project for building from Visual Studio; plain
Arduino IDE users can ignore them.

### Partition layout

`partitions.csv` gives the program 1,920 KB instead of the default 1,280 KB, by making the
unused file storage smaller. The build picks it up by itself. The settings stay in the same place.

- An update at `/update` doesn't change the layout. Loading the bootloader, partitions and program by
  USB does, and keeps the settings, unless the flash is erased.
- Modules flashed before 2026-12-27 have the default layout. They refuse firmware over 1,310,720 bytes
  and keep running the old one.
- Keep the firmware under 1,310,720 bytes so it fits every module. arduino-cli stops there, but
  Visual Micro allows 1,966,080: check the size it reports. For a larger build with arduino-cli use
  `--build-property upload.maximum_size=1966080`.

## Protocol

Both transports carry the same 8-byte data body:

| Bytes | Field |
|---|---|
| 0 | status_flags: bit0=SensorOK, bit1=RPMPresent, bit2=MoistureOK, bit3=CompFault, bit4=work switch fitted, bit5=work switch on |
| 1-2 | sensor_ratio uint16 LE (ratio × 1000) |
| 3-4 | moisture_raw uint16 LE (ADS1115 counts, AIN2 - AIN1) |
| 5-6 | module_rpm uint16 LE (0 when nothing is connected; 200 if the work switch uses the RPM pin, or the pin is turned off in the source) |
| 7 | noise_count (ISR-rejected edges per 200 ms window, capped 255) |

**WiFi / Ethernet UDP** — module listens on port 28001, sends broadcast to
port 30100 (Ethernet mode broadcasts to `subnet.255` on the wired network;
packet format is identical):

- Data packet, 5 Hz: 11 bytes — PGN 40001 LE, 8-byte body, CRC8 (byte sum)
- Temperature packet, 1 Hz: 10 bytes — PGN 40002 LE, flags, temp_raw int16 LE
  (raw ADS1115 AIN0), paddle_hz uint8 (paddles/s), min_cycle_ms uint8,
  gate_rejects uint8, median_cycle_ms uint8, CRC8
- Identity packet, 1 Hz: 13 bytes — PGN 40003 LE, `YF`, format version (1),
  module ID, InoID uint16 LE, reset reason, mode flags (bits 0-1 comm mode,
  bit 2 Main + Comp, bit 3 NPN, bit 4 ADS found), running time uint16 LE
  (seconds, stops at 65535), CRC8. Not sent on CAN.
- Calibrated values, 1 Hz: 27 bytes — PGN 40005 LE: mass flow, moisture, total mass, the check
  number of the calibration in use, longest time blocked, shortest gap, and whether the beam was
  blocked or clear when a dropout began. Not sent on CAN.

From the app to the module, port 28001:

- Calibration — PGN 40006 LE. Sent when the module's check number differs from the app's, and
  about every 10 s.

`YieldCal.h` has the layout of both. It has no hardware code, so it can be tested on a PC.

**CAN bus** — 250 kbps, extended IDs, DLC 8:

- Data frame, 5 Hz: `0x18FF00F8`, 8-byte body (no CRC byte — CAN has its own)
- Temperature frame, 1 Hz: `0x18FF01F8`, [0]=flags, [1-2]=temp_raw,
  [3]=paddle_hz, [4]=min_cycle_ms, [5]=gate_rejects, [6]=median_cycle_ms, [7]=0

Temperature-packet flags: bit0=TempOK, bit1=PaddleHzPresent,
bit2=MinCycleMsPresent, bit3=GateRejectsPresent, bit4=MedianCycleMsPresent.
Each field was added at the end of the packet with its own flag bit, and the
CRC is always the final byte over everything before it, so the app parses any
firmware vintage by checking flag and length together.

The last three are the period gate's diagnostics: `gate_rejects` counts what it
caught, `min_cycle_ms` what got through, and `median_cycle_ms` the period
estimate its threshold is `GatePercent` of — 0 there means the estimator is
unarmed and the gate is passing everything.

CAN Bus Off is retried every 3 s; after 5 failed recoveries the module falls
back to WiFi for the session (EEPROM unchanged — CAN returns on restart).

## Firmware version

`InoID` encodes the build date as DDMMY (e.g. 4076 → 2026-07-04). Update it
with every build; the boot banner prints it decoded.
