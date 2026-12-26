# Yield Monitor Interface (YMI)

Connects a combine's factory yield sensor to the YF1, so no optical sensor has to be added to the elevator. Designed for the light barrier receiver (**B059**) on a CLAAS LEXION 770. The factory yield monitor stays connected.

![Built board](YMI.jpg)

**Status:** one built, bench tested and used on a LEXION 770 in the 2026 harvest.

## Will it work on my combine?

Measure your sensor first, at its plug, with the key on and the elevator empty. This board needs:

| | LEXION 770 (B059), measured | Needed |
|---|---|---|
| Supply | 12.6 V | 12 V |
| Beam clear | 6.2 V | Steady, at least 1 V above the threshold |
| Beam blocked | 1.3 V | Steady, at least 1 V below the threshold |
| In between | Jumps from one to the other | Best if it jumps. A sensor that changes gradually may work if every paddle takes it well above and well below the threshold, but this hasn't been tested |

Block the beam by unplugging the emitter (B060 on the LEXION). Set the threshold halfway between the two voltages.

Don't wire this sensor straight to the YF1. The YF1 input loads it enough to upset the factory yield monitor.

## Files

| File | Use |
|---|---|
| `YieldMonitorInterface.kicad_pcb` | Board, for changes or for ordering somewhere other than OSH Park |
| `YieldMonitorInterface.kicad_sch`, `.pdf` | Schematic |
| `BOM-YieldMonitorInterface.csv` | Parts list |

Board: 2 layers, 58 x 55 mm, 1.6 mm thick, 4 mm mounting holes. All parts are through-hole.

**Order the board:** [shared project on OSH Park](https://oshpark.com/shared_projects/R9ZnyCPQ).

## Parts

| Ref | Part | Notes |
|---|---|---|
| U1 | LM4040CIZ-5.0 | The **5.0 V** version |
| U2 | LM2903P | LM393 also fits, but is only rated 0 to 70 °C |
| RV1 | 10k multiturn trimpot | 3 pins in line, 2.5 mm pitch (3296W style) |
| R1 | 3.9k, 1/4 W | |
| R2 | 10k, 1/4 W | |
| R3 | 47 Ω, **1/2 W** | |
| R4 | 2.2k, 1/4 W | |
| R5 | **Leave empty** | 2.2k, only for the Comp output |
| C1, C4 | 100 nF, 50 V | |
| C2 | 10 nF, 50 V, C0G | |
| C3 | 10 µF, **50 V** | |
| D1 | 1N4007 | |
| D2 | 1.5KE22A | One-direction type, not CA |
| J1, J2, J3 | 3-way screw terminal, 5 mm pitch | |

The schematic shows LM393 and LM4040DIZ-5.0. The parts above are the ones used, and are better.

Also needed: a sealed enclosure with cable glands, shielded 2-wire cable to the YF1, and one pair of 3-pin connectors for the sensor.

**Connectors:** the factory plug on the LEXION 770 sensor is a 3-pin sealed type with a red front and a yellow seal. This [pre-wired 3-pin set on Amazon](https://www.amazon.ca/dp/B071DV5TNB) is the same style. You need one pair; the set has five. Compare it with your factory plug before ordering.

To make your own instead, the TE AMP Superseal 1.5 parts are 282087-1 (yellow seal) and 282105-1 (pins). Terminals and wire seals are separate.

**Check the direction of** D1 and D2 (band to the pad marked K), C3 (+), U1 (flat side) and U2 (pin 1).

## Wiring

| Terminal | Pin 1 | Pin 2 | Pin 3 |
|---|---|---|---|
| **J1 Sensor** | Sensor ground | Sensor signal | Sensor 12 V |
| **J2 Harness** | Factory harness ground | Factory harness signal | Factory harness 12 V |
| **J3 Monitor** | YF1 J7 pin 7 (ground) | YF1 J7 pin 11 (Comp), not used | YF1 J7 pin 3 (Main) |

### Connecting to the sensor

Use one pre-wired pair. Don't cut any of the combine's wires.

1. Separate the pair. One connector has the yellow seal, the other has the pins.
2. Wire the connector with the **yellow seal** to **J1 Sensor**, and the connector with the **pins** to **J2 Harness**. On both, housing pin 1 goes to terminal 1, 2 to 2 and 3 to 3.
3. Key off. Unplug the wiring harness from the sensor.
4. Plug the **J1** connector (yellow seal) into the **sensor**.
5. Plug the **J2** connector (pins) into the **wiring harness**.

**Don't go by the wire colours.** In this set red is the middle wire, so it is the signal (pin 2), not 12 V. Find the pin numbers on the housings and check each wire with a meter.

If the wires are too short, extend them with shielded 3-wire cable.

To go back to stock, unplug both connectors and plug the wiring harness back into the sensor.

### Connecting to the YF1

Use shielded 2-wire cable from **J3 Monitor** to the YF1's 12-pin connector (J7).

| J3 | YF1 J7 | |
|---|---|---|
| Pin 1, GND | Pin 7 | Ground |
| Pin 2, Comp Signal | Not connected | Leave empty |
| Pin 3, Main Signal | Pin 3 | Signal |

Connect the cable's shield to J3 pin 1 only. Leave it unconnected at the YF1.

This replaces the optical sensor, so don't connect both to the YF1. The YF1 still needs its own 12 V supply.

### Notes

- On the LEXION, B059 pin 1 is ground, pin 2 signal and pin 3 12 V, the same numbers as on J1 and J2.
- J1 and J2 are joined pin for pin, so the factory sensor and monitor stay connected through the board.
- The board gets its power from the sensor's 12 V. Don't power it from the YF1.
- Mount the board close to the sensor and protect the cables. The factory signal runs through them, so a damaged wire can stop the factory yield monitor too.
- If you extend the sensor wires with shielded cable, connect its shield to ground (pin 1) at the sensor end only.

## Test on the bench

Use a 12.6 V supply limited to 50 mA, on J2 pin 3 (+) and pin 1 (−). Measure to TP8 (ground).

| Check | Expect |
|---|---|
| U2 pin 8 | About 12 V. Below 11 V is a fault |
| U1 | 4.98 to 5.03 V |
| TP7 | 3.75 V, after setting RV1 (next section) |
| J1 pin 2 at 0 V: J3 pin 3 | Under 0.5 V |
| J1 pin 2 at 5 V: J3 pin 3 | About the same as U2 pin 8 |
| Current | Under 20 mA |

Don't connect a second supply to J1 pin 3; it is joined to J2 pin 3.

## Set the threshold (RV1)

The blue trimpot, RV1, sets the voltage where the board switches between beam clear and beam blocked. Set it before the board goes on the combine.

1. Power the board with 12 V on J2: pin 3 is +, pin 1 is ground.
2. Set a meter to DC volts. Put the red lead on **TP7** and the black lead on **TP8** (GND).
3. Turn the screw on RV1 until the meter reads **3.75 V**. It takes many turns to go from one end to the other.

3.75 V is for the LEXION 770: halfway between 1.3 V (blocked) and 6.2 V (clear). For another sensor, add its two voltages and divide by 2. RV1 can be set from 0 to 5 V.

It doesn't calibrate the yield; that is done in YieldFlo.

### If the sensor cuts out in heavy crop

The threshold may be too high. Short gaps between paddles may not bring the signal all the way up, so the board misses them.

1. Clean both sensor lenses.
2. Check the factory monitor during the cut-outs. If it still shows yield, it is seeing gaps that this board misses.
3. On a LEXION 770, try **2.5 V** at TP7 instead of 3.75 V. This hasn't been tested yet.
4. Set the baseline and calibrate again in YieldFlo. Changing the threshold changes the yield reading.

If the cut-outs don't change, the beam is probably really blocked. Set RV1 back to 3.75 V and calibrate again.

## On the combine

1. Key off. Plug the board in between the sensor and the harness, with nothing on J3. Run the combine and check that the factory yield monitor works as before.
2. Connect the YF1 to J3 and check again. If the factory monitor changes at either step, unplug the adapter, reconnect the factory plug and find out why.
3. On the YF1's web page choose **Main only** and **PNP**.
4. In YieldFlo, set the empty-elevator baseline again and calibrate against a weighed load. Values from another sensor don't carry over.
