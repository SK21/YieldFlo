# YieldFlo User Manual

YieldFlo is a yield monitoring application that works alongside AgOpenGPS (AOG). It records yield rate, moisture, and GPS position continuously while harvesting, and produces spatial yield maps and job reports.

YieldFlo receives GPS and section control data from AOG over a local network (UDP). A YieldFlo hardware module connects to the combine's clean-grain elevator and moisture sensor and sends live readings to the PC application.

---

## Table of Contents

1. [Getting Started](#1-getting-started)
2. [Main Screen](#2-main-screen)
3. [Jobs](#3-jobs)
4. [Crops](#4-crops)
5. [Headers](#5-headers)
6. [Profiles](#6-profiles)
7. [Fields](#7-fields)
8. [Yield Calibration](#8-yield-calibration)
9. [Moisture Calibration](#9-moisture-calibration)
10. [Yield Map](#10-yield-map)
11. [Job Report](#11-job-report)
12. [Settings](#12-settings)
13. [Comm](#13-comm)
14. [Language](#14-language)
15. [Module Web Portal](#15-module-web-portal)
16. [Troubleshooting](#16-troubleshooting)

---

## 1. Getting Started

### Requirements

| Item | Requirement |
|------|-------------|
| Operating system | Windows 10 or Windows 11 |
| .NET Framework | 4.8 (pre-installed on Windows 10 May 2019 Update and later) |
| GPS | AgOpenGPS running on the same PC or local network, or a receiver with a serial NMEA output |

**No installer is required.** Extract the YieldFlo folder to any location and run `YieldFlo.exe`.

### Hardware module

- YieldFlo module (based on ESP32) mounted on the combine
- Connected to the clean-grain elevator optical sensor
- Connected to the capacitance moisture sensor (optional). With no temperature sensor, connect J7 pin 4 to ground. Left open, the app shows a false temperature.
- An RPM sensor is not needed. The module has an input for one, but it is not currently used.
- Communicates with the PC via WiFi, wired Ethernet or CAN bus

### Network

- **WiFi mode:** on new installs the tablet runs its own hotspot and the module joins it — see [Comm](#13-comm). The PC and module can also share an existing WiFi network.
- AOG must be running and broadcasting GPS/section data on the local network, unless GPS comes from a serial receiver — see [GPS tab](#gps-tab)

### Recommended first-run setup

On first launch YieldFlo creates a default crop, header, and profile. Before starting your first job:

1. Open **Menu → Settings** and select your preferred units (bu/ac or t/ha)
2. Power the module and open **Menu → Comm**. Answer **Yes** to any questions it asks, and wait for **Module: Connected**
3. Open **Menu → Profiles** and enter your combine ID
4. Open **Menu → Crops** and add or edit crops for your operation
5. Open **Menu → Headers** and enter the correct cutting width
6. Open **Menu → Fields** and add field names if desired

---

## 2. Main Screen

The main screen displays live harvest data and job status.

### Toolbar buttons

Left to right, as they appear on screen:

| Button | Action |
|--------|--------|
| **Exit** | Close YieldFlo |
| **─** | Switch to compact (mini) view — see below |
| **Menu** | Open the main menu |
| **Start** | Start a new job (opens Jobs menu) or resume the paused active job |
| **Pause** | Manually pause recording |
| **Stop** | Stop and close the current job (requires confirmation) |

The menu screen has a **?** button in its title bar that opens this manual.

### Data panels

| Panel | Description |
|-------|-------------|
| **YIELD** | Instantaneous yield rate (bu/ac or t/ha), smoothed over recent readings |
| **MOISTURE** | Live grain moisture percentage from the capacitance sensor |
| Totals area | Total area harvested, total mass, and average yield for the current job |

### Sensor bars

Two horizontal bar gauges below the data panels:

- **Elev Flow:** Grain obstruction percentage in the clean-grain elevator. Higher = more grain flowing.
- **Moisture:** Relative moisture sensor reading scaled to a 0–30% range.

### Status bar

| Indicator | Green | Orange | Red / Silver |
|-----------|-------|--------|---------------|
| **GPS** | Position received from AOG or the serial receiver | — | No position |
| **Module** | Module data received within 5 s | — | No module data |
| **Job name** | Job recording (active) | Job paused. Alternates with `NO SENSOR` or `NO COMP` when there is a sensor problem, or with `PRESS START` when moving without AgOpenGPS and **Start** has not been pressed | No active job (silver) |

When YieldFlo displays a notification (e.g. export complete, error), a full-width message overlays the status bar for 10 seconds then clears automatically. Yellow text = informational; red text = error.

### Compact (mini) view

Press **─** in the top-right corner of the main screen to switch to a small floating overlay that shows only the live yield reading. This is useful when running YieldFlo alongside AgOpenGPS on a single monitor.

The compact overlay can be dragged anywhere on screen. Press the restore button on the overlay to return to the full main screen. Its position is remembered between sessions.

---

## 3. Jobs

**Menu: Menu → Jobs**

A job records yield, moisture, GPS position, and area for a single harvest session. Each job is linked to a crop, header, and profile.

### Starting a job

1. Press **Menu** on the main screen, then **Jobs**
2. Press **New** — a draft job is prepared with a default name and the current Crop/Header/Profile, and the **Field** drop-down is focused
3. Select a **Field** (optional) — this replaces the default job name with the field name; the **Job Name** can still be edited afterward
4. Adjust **Crop**, **Header**, and **Profile** if needed
5. Enter any **Notes** for the job (optional)
6. Press **Save** — this creates the job and starts it immediately (prompts for confirmation if another job is currently active)

Recording begins automatically when AOG sections are on.

### Managing jobs

The jobs list shows all saved jobs with their status, date, area, and linked field. Click a column header to sort by that column.

| Action | Description |
|--------|-------------|
| **Resume** | Continue the last job that was stopped. Available when no job is active |
| **Load** | Continue any job in the list (prompts if another job is already active) |
| **Delete** | Permanently remove a job and all its recorded data — cannot be undone |

Only one job can be active at a time.

### Choosing a year

With jobs of more than one year, a year list appears above the Jobs list. The year chosen on one page is used on the Jobs page, the map, the Job Report, Scale Weights and Group Jobs until it is changed, also after a restart. The small map always shows the current job.

A job you start or change is always shown. If the chosen year would hide it, the lists go back to all years.

### Correcting the crop of a job

1. In **Menu → Jobs**, select the job, change **Crop** and press **Save**
2. Choose the job on the full-screen map and press **Recalculate**, or enter its scale weight in **Scale Weights**

Step 1 only changes the bushel weight. Step 2 applies the calibration of the right crop. If the combine has no calibration for that crop, Recalculate asks for a Yield Factor, which is kept with this job only.

### Splitting a job

If a job was not changed at the next field, its last acres belong to another field, and perhaps another crop. Move them to a job of their own. Stop the active job first.

1. In **Menu → Jobs**, select the job and press **Split Job**
2. The parts of the job are listed, oldest first. A new part starts after a stop of 30 minutes or more, or on ground that is not connected. **Separate** means it is not connected to the first part
3. Tick the parts to move. They turn orange on the map
4. Enter the name, field and crop of the new job, press **Split** and confirm

The first part always stays. The two jobs add up to the area and total of the original. A scale weight of the original job is removed, because it was for the whole job.

To undo a split, select the job that was split off, press **Split Job**, then **Join Back**.

If a split job is replaced by a later import, it comes back whole and the parts split off are removed.

### Scale weights

Press **Scale Weights** on the Jobs page to correct finished jobs to what the scale said, for example in the office after harvest. The active job is not listed; use Whole Field Calibration for that one.

1. Choose the combine, crop and year
2. Touch a job and enter its scale weight. The button at the top right changes between bu and lbs; in metric it is kg
3. Check the **Factor** column. A job in orange is more than 15% from the combined factor
4. Tick the jobs to correct, press **Apply** and confirm

The weight must be everything hauled off that job and nothing else, as weighed at harvest, before drying or cleaning. Weights are saved as they are entered, so tickets can be added over time.

Each ticked job with a weight is corrected to that weight. A ticked job without one is corrected with the combined factor. Jobs that are not ticked are not changed and don't count in the factor. The map, report and exports follow. Area and sensor readings don't change.

The **Yield Factor** at the bottom comes from all ticked weights together. It can be entered in **Yield Cal** on that combine for next season, if its baseline is close to the one shown. After the sensor is cleaned or zeroed again, check it with a new scale weight.

Leave a job out of the factor if the sensor cut out for long, or if it contains part of another field. Its factor would be wrong.

A corrected job keeps its own factor, so **Recalculate** on the map does not undo it. To remove the correction, enter 0 as its weight. The job is then recalculated with the calibration of its harvest, which is not always what it was recorded with.

### Grouping jobs

Press **Group Jobs** on the Jobs page to see the jobs of one field as one, for example when two combines cut it. The jobs are not changed.

1. Choose the crop and year
2. Choose a suggestion, shown in orange, or **New group**. Jobs are suggested when they were cut within two weeks of each other on mostly the same ground
3. Check the ticks and the group name
4. Press **Group**

The map draws all jobs of the group on one colour scale. The Job Report gives one total and one average, with ground cut by more than one of the jobs counted once, and a line for each job. **Export CSV** puts them in one file, with the combine in the last column.

In the lists on the map and the Job Report, a group comes after the jobs of its first day and shows the number of jobs instead of the combine. **Recalculate** works on one job at a time.

To change a group, choose it, change the ticks or the name and press **Group**. **Ungroup** removes the group and keeps the jobs. A job can be in one group. The active job is not listed. If a job also covers another field, split it first.

### Importing jobs from another combine

Press **Import Jobs** to copy jobs from another YieldFlo, for example to a computer in the office. Stop the active job first.

1. Copy the other combine's **YieldFlo.db** to a USB stick. It is in the **YieldFlo** folder in **Documents**. Close YieldFlo on that combine first, so the file is complete
2. Press **Import Jobs** and choose the file
3. Tick the jobs to accept, and untick the ones to reject. Touch a column heading to sort by it. With more than one year in the file, a year can be chosen
4. Press **Import** and confirm

| Status | Meaning |
|--------|---------|
| **New** | Not here yet. Ticked |
| **Imported** | Imported before. Can't be ticked |
| **Existing** | Recorded on this computer. Can't be ticked |
| **Changed** | Changed on the other combine since it was imported. Tick it to replace the copy here; changes made here to that job are lost |
| **Rejected** | Left out of an earlier import. Tick it to import it after all |
| **No data** | Nothing was recorded |

The date is the first day with recorded data. The other file is not changed, and the same file can be imported every year without making copies. A year that is not shown is left as it is.

In the Jobs list, imported jobs show the name of their combine instead of a status. They can be viewed, exported and recalculated, but not loaded or resumed. Each combine keeps its own profile and calibrations. Change its name in **Profiles**. Scale weights entered here are kept when a changed job is replaced, but have to be applied again.

Start the office computer with a new YieldFlo, not with a copy of a combine's database. Jobs in such a copy count as recorded there, and are never replaced.

### Continuing a job the next day

If YieldFlo was closed with the job still active, the job reloads at the next start (see **Resume Job on Start** in Settings).

If the job was stopped, press **Menu → Jobs → Resume**. For an older job, select it and press **Load**. New area and grain are added to the job's totals and map.

### Wrong field

If cutting starts more than 800 m (half a mile) from the job's earlier ground, YieldFlo asks **This job is in another field. Continue?** Recording carries on until you answer. **Yes** keeps recording in this job. **No** stops the job and opens the Jobs page, to start or load the right one. Closer fields are not noticed, so check the job name at each new field.

### Auto-pause

The job automatically pauses when AOG turns all header sections off (e.g. turning on headland, travelling over harvested ground).

When auto-paused the job name turns orange in the status bar. Recording resumes automatically when sections turn back on.

With a work switch fitted, the sections and the switch must both be on to record. Raising the header then pauses the job.

### Sensor fault pause

Recording also stops if the yield sensor stops reading for more than 2 seconds — the module reports a sensor error, module data stops arriving, or the sensor reads nothing at all for 30 seconds while harvesting. `NO SENSOR` flashes in the job field, and a red message appears if this interrupts a pass.

`NO COMP` means the module is set to Main + Comp but the comp wire has no signal. Set **Signals** to **Main only** in the module web portal.

Clean the sensor lens and check its wiring. Recording resumes automatically once the sensor reads again. If it happens often, see [Sensor cuts out in heavy crop](#sensor-cuts-out-in-heavy-crop).

The pass in progress is ended at the last good position, so the map shows a gap over the ground crossed while the sensor was down rather than filling it in with a yield that was never measured. That ground is not counted in the job's acres or bushels.

### Without AgOpenGPS

Without AgOpenGPS there are no sections. Press **Start** when the header enters the crop and **Pause** when it leaves. After **Pause**, the grain still in the combine is counted before the job pauses.

A new or reopened job waits for **Start**. With a work switch fitted, the switch does this instead and the buttons are not needed.

### Manual pause and resume

Press **Pause** on the main screen to manually pause recording. Press **Start** to resume.

### Stopping a job

Press **Stop** → confirm. The job is saved and closed. All totals are written to the database. The job remains in the list and can be viewed in the Job Report.

### Resume on start

If **Resume Job on Start** is enabled in Settings, the active job is automatically reloaded when YieldFlo restarts. Useful if the PC is rebooted during a harvest day.

---

## 4. Crops

**Menu: Menu → Crops**

Crops store the grain-specific parameters used in yield calculations and reporting.

### Crop settings

| Field | Description |
|-------|-------------|
| **Name** | Crop name (e.g. Wheat, Corn, Canola) |
| **Category** | Grain type category |
| **Bushel Wt** | Only for **bu/ac**; not shown in metric. The fixed bushel weight for the crop in lb/bu — wheat 60, barley 48, oats 34. Converts harvested mass to bushels. |
| **Market Moisture** | Standard moisture for yield reporting (e.g. 14.5% for wheat) |

### Adding a crop

1. Press **New** and enter a crop name
2. Set the market moisture, and the bushel weight when units are **bu/ac**
3. Press **Save**

Select a crop from the list to edit it. At least one crop must exist at all times.

Select a crop and press **Delete** to remove it — you will be asked to confirm. A crop used by a saved job cannot be deleted.

---

## 5. Headers

**Menu: Menu → Headers**

Headers define the cutting width of the front attachment. Width is used to calculate the area harvested per data point and to draw swath polygons on the yield map.

### Header settings

| Field | Description |
|-------|-------------|
| **Name** | Header name (e.g. 30ft Draper, 8-row Corn Head) |
| **Type** | Header type category |
| **Width** | Cutting width in feet or metres, following your **Units** setting |
| **Ahead of Pivot** | Distance the header sits ahead of the position AOG broadcasts. Enter AOG's **pivot-to-header** distance (from the AOG implement setup). This shifts the recorded coverage to the header, so pass boundaries on the yield map land where the header actually crossed them. |

### Adding a header

1. Press **New** and enter a header name
2. Enter the cutting width
3. Enter the pivot-to-header distance from your AOG implement setup
4. Press **Save**

At least one header must exist at all times. Changes to a header take effect when a job is started or loaded.

Select a header and press **Delete** to remove it — you will be asked to confirm. A header used by a saved job cannot be deleted.

> **Note — coverage painted slightly before AOG's:** AOG turns its section bits on *early* by its turn-on look-ahead (anticipating valve opening time) but paints its own coverage only where product actually applies. YieldFlo records from the section bits, so each pass start on the yield map can begin a metre or two before AOG's painted coverage. Pass *ends* match exactly. This is normal and harmless for harvest — there is no valve delay on a header — and can be removed in testing by setting AOG's section look-ahead to zero.

---

## 6. Profiles

**Menu: Menu → Profiles**

Profiles store combine-specific and calibration settings. Use a separate profile for each combine if running YieldFlo on multiple machines.

### Profile settings

| Field | Description |
|-------|-------------|
| **Name** | Profile name (e.g. JD 9600, Case 2388) |
| **Combine ID** | Identifier for the module — must match the module configuration |
| **Temperature offset** | Temperature offset (°C) |
| **Temperature scale** | °C/count scale factor for the temperature sensor |

> **Note:** The temperature offset and scale are set in **Menu → Moisture Cal**. The moisture offset and scale are set there too, but are kept for each crop.

### Adding a profile

1. Press **New** and enter a profile name
2. Enter the Combine ID to match your module
3. Press **Save**

At least one profile must exist at all times.

Select a profile and press **Delete** to remove it — you will be asked to confirm. A profile used by a saved job cannot be deleted.

---

## 7. Fields

**Menu: Menu → Fields**

Fields are optional location labels that can be assigned to jobs for organisation and reporting.

### Adding a field

1. Press **New** and enter a field name
2. Press **Save**

Fields are not required. A job can be created without a field selected.

Select a field and press **Delete** to remove it — you will be asked to confirm. A field used by a saved job cannot be deleted.

### Importing fields from AgOpenGPS

Press **Import** to open a checklist of field names found in AgOpenGPS's and TWOL's field folders (`Documents\AgOpenGPS\Fields` and `Documents\TWOL\Fields`). Fields already present in YieldFlo are shown but cannot be re-checked. Tick the fields to bring in (or press **Select All**), then press **Import** to add them as new field records — only the field name is imported, not boundary data.

---

## 8. Yield Calibration

**Menu: Menu → Yield Cal**

Yield calibration corrects the elevator sensor reading to match the actual mass of grain harvested. Two parameters are set here:

- **Sensor Baseline** — the obstruction reading with paddles running but no grain. It belongs to the machine, not the crop: it is stored on the active **profile** and stays put when you change crops.
- **Yield Factor** — a multiplier that scales the sensor reading to match a weighed reference

### Setting the baseline

1. Start the clean-grain elevator with no grain
2. Open **Menu → Yield Cal**
3. Press **Set Baseline** — it samples for 5 seconds and enters the result in the **Sensor Baseline** field
4. Press **Save**

Nothing takes effect, and nothing is saved, until **Save** is pressed — this applies to both Set Baseline and Calculate.

> **Tip:** Run the empty elevator for at least 10 seconds before setting the baseline so the reading stabilises.

A baseline above 0.25 turns the **Sensor Baseline** field orange, and **Save** asks for confirmation. An empty elevator should read well below this — check for grain or dirt in the elevator and run **Set Baseline** again. You can save the high value if you know it is correct.

### Noise readout

Next to the **Set Baseline** button, the **Noise** readout shows how many electrical glitches per second the module is rejecting on the optical sensor signal, averaged over the last 5 seconds. On a healthy installation it reads **0**; the value turns orange when glitches are being rejected, and shows **--** when no module is connected.

A rising noise value — especially one that climbs with elevator speed — indicates electrical interference on the sensor wire (static discharge from the elevator, a chafed or loose wire shaken by vibration, or pickup from nearby wiring). The module filters these glitches out of the yield reading automatically, but persistent noise is worth fixing at the source: check the sensor wire's routing and shielding, connector condition, and the ground path from the sensor bracket and elevator housing to the chassis. The readout works in both sensor signal modes, including Main only.

On module firmware that supports it, a second figure appears next to Noise: **G:n/s**, the rate at which the module is discarding false paddle signals caused by grain crossing the beam between paddles. Unlike Noise this is not an electrical fault — a low rate that rises with flow is normal and needs no action. It shows on both WiFi and CAN connections, and is hidden when the module firmware predates the feature.

### Paddle rate readout

Below the **Set Baseline** button, the **Paddles** readout shows how many elevator paddles per second the sensor is seeing, averaged over the last 5 seconds. It shows **--** when no module is connected or the module firmware predates the feature.

Use it to verify the sensor is catching every paddle: the value should match the paddle rate calculated from elevator speed and paddle spacing, and should scale directly with elevator rpm. A reading at half the expected rate means the sensor is missing paddles (alignment or sensing-range problem). On combines with another optical yield monitor sharing the sensor, the value can be compared directly against that monitor's own sensor calibration result — these are usually reported on the monitor's sensor calibration screen as an obstruction percentage at a given frequency in Hz.

### Processing delay

The processing delay accounts for the travel time of grain from the header to the elevator sensor. Set this value (in seconds) to match your combine. Typical range is 4–12 seconds.

### Two ways to calibrate

The lower half of the Yield Cal screen has two tabs. Both work out a new Yield Factor the same way — comparing what the sensor measured against a real weight — and differ only in where the measured figure comes from.

| Tab | Measured figure | Use when |
|-----|-----------------|----------|
| **Calibration Run** | A pass you start and stop by hand | You can weigh one cart or tank on its own |
| **Whole Field Calibration** | The active job's running total | Grain has crossed a scale and you know the total for the job |

### Weight units

In imperial, the button beside the weight box switches entry between **bu** and **lbs** — press it to change. Enter whichever unit the ticket is in; there is no need to convert by hand.

The choice applies to both tabs and is remembered between sessions. Switching converts whatever is already in the box, so the amount itself does not change. In metric the button reads **kg** and is inactive.

### Running a calibration pass

A calibration pass measures the actual mass of grain harvested during a known run, then adjusts the Yield Factor to match.

**Preparation:** Position a weigh wagon or grain cart to catch grain from the unloading auger and record start and end weights.

1. Open **Menu → Yield Cal** and select the **Calibration Run** tab
2. Press **Start Run** — the app begins accumulating sensor data
3. Harvest a suitable area (at least one full tank is recommended)
4. Press **Stop Run**
5. Weigh the harvested grain
6. Enter the actual weight in the **Actual weight** field
7. Press **Calculate**

YieldFlo calculates a new Yield Factor and enters it in the **Yield Factor** field. Press **Save** to store it against the active profile.

Below the **Save** button, a **Baseline last saved** line shows when this profile's Sensor Baseline was last changed. Saving a Yield Factor on its own does not move it — the date answers how long ago the sensor was zeroed. It shows **--** until a baseline has been set.

### Entering the weight later

**Stop Run** freezes the measured total. Harvesting after that does not add to it, so you can carry on combining and enter the weight whenever the grain is next weighed — later the same day, or days later.

The **Measured** line carries the date and time the run was stopped, so a total left standing can be told apart from a fresh one.

While a run is waiting for its weight:

- Pressing **Start Run** again discards it. You are asked first, and the prompt shows the standing total and its date.
- The run is saved, so it survives closing YieldFlo. If the app was closed while a run was still going, it comes back marked **(interrupted)** in orange — grain harvested after the time shown is missing from its total, so a factor fitted to it reads high. **Calculate** warns before using it.
- Changing crop or profile before the weight is entered blocks **Calculate**. The run was measured under one crop, and that is the crop its factor belongs to. Switch back to apply it.

Once the factor has been saved with **Save** the run is spent, and is cleared — the **Measured** line returns to blank. The Yield Factor stays as saved.

### Whole Field Calibration

Instead of a dedicated pass, this fits the Yield Factor to the total the active job has already recorded. There is no separate procedure to run: the weight comes from scale tickets you have anyway.

It is not only an end-of-field operation. The job total accumulates continuously, so it can be applied whenever grain has been weighed — after the first few loads, part way through, or when the field is finished.

1. Open **Menu → Yield Cal** and select the **Whole Field Calibration** tab
2. Check the **Job** line — it names the job and the crop it was started under
3. Enter the running total in **Total harvested**
4. Press **Calculate**, then **Save**

> **Enter the cumulative total** — everything hauled off this job so far, not just the latest load. A single load fits a factor several times too small, and nothing in the result would reveal it.

After saving, YieldFlo offers to recalculate the job. Accepting rewrites the job's recorded points and total using the new factor, so the map and the job total agree with the weight entered. Declining leaves the job as recorded and changes only the factor used from here on.

Applying more than once is normal. Each recalculation puts the whole job onto the factor being saved, so a later, larger ticket simply supersedes the earlier fit.

**Check the yield figure before saving.** As the weight is typed, the tab shows the yield it implies over the acres the job recorded, alongside what was actually recorded. If the implied figure is not one the field could have grown, suspect the acres: ground the app did not record — an auto-pause, or a sensor fault — still crossed the scale, so the recorded total reads short and the factor comes out high. The figure turns orange when it exceeds the recorded yield by half.

The tab is inactive when no job is recording, and says so if the crop has been changed since the job started.

### Manual factor adjustment

The Yield Factor can also be adjusted manually in the **Yield Factor** field. Increase to raise yield readings; decrease to lower them.

### Daily check

1. Before cutting, run the empty elevator for 30 seconds
2. Note the **Elev Flow** and the **Paddles** rate. They should be about the same each day
3. If Elev Flow is higher than usual, clean the lenses and check again

Write anything unusual in the job's **Notes**, with the time: lens cleaned, weedy or tough crop, elevator plugged, weighed loads.

YieldFlo keeps the last 100 diagnostic logs in `Documents\YieldFlo\DiagLogs`. Copy them somewhere else if you want to keep them. They include field positions, so share them only with people you trust.

---

## 9. Moisture Calibration

**Menu: Menu → Moisture Cal**

Moisture and temperature readings are both calculated the same way:

```
Value = raw_count × scale  +  offset
```

Both support single-point calibration. With **Offset** at 0, work out the scale from one reference reading:

```
new scale = old scale × meter reading ÷ app reading
```

For example: the scale is 0.001, the app reads 13.2% and the meter 14.5%. The new scale is 0.001 × 14.5 ÷ 13.2 = 0.001098.

### Quick calibration — Calculate

1. Take a grain sample and measure it with a certified grain moisture meter
2. Open **Menu → Moisture Cal**
3. With the module connected and grain flowing, note the **App reads:** value
4. Enter the meter's reading in **Meter:**
5. Press **Calculate** — the **Offset** field is filled in for you
6. Press **Save**

Temperature works the same way: enter a thermometer reading in the Temperature section's **Meter:** field and press its **Calculate**.

### Full calibration — scale

Calculate shifts every reading by the same amount. If the reading is correct at one moisture but wrong at another, set the scale instead. Crops respond differently, so each crop has its own:

1. Choose the **Crop** and set **Offset** to 0
2. With grain flowing, adjust **%/count** until the displayed reading matches the meter
3. Press **Save**

### Moisture calibration fields

| Field | Saved to | Description |
|-------|----------|--------------|
| **%** | Chosen crop | Moisture offset — set to 0 for single-point scale calibration |
| **%/count** | Chosen crop | Scale factor converting raw ADS1115 counts to moisture percent |

### Temperature calibration

Same principle as moisture. The default scale of 0.0125 assumes an LM35 sensor (10 mV/°C at PGA = 4.096 V). With offset at 0, adjust **°C/count** until the reading matches a thermometer.

| Field | Saved to | Description |
|-------|----------|--------------|
| **°C** | Active profile | Temperature offset — set to 0 for single-point scale calibration |
| **°C/count** | Active profile | Scale factor converting raw ADS1115 counts to degrees Celsius |

> **Note:** Temperature calibration is optional. Temperature does not appear directly on the main screen.

### Flow line

The **Flow** line at the bottom shows the flow worked out by the module beside the app's own. In steady flow they should agree within about 1%.

| Flow line | Meaning |
|-----------|---------|
| Orange | The module does not have the app's calibration yet. It should take a few seconds |
| Dash | The module is on CAN, or its firmware is older than 2026.12.27 |

The app records its own values, so yield is not affected.

---

## 10. Yield Map

**Menu: Menu → Yield Map**

The yield map displays a colour-coded spatial plot of yield rate across the harvested area. Each data point is drawn as a filled swath polygon sized to the header width and oriented to the GPS heading at that point.

### Colour scale

The yield range is split into five bands:

| Colour | Yield |
|--------|-------|
| Dark red | Lowest |
| Red | Low |
| Red-orange | Mid |
| Orange | High |
| Yellow | Highest |

The legend at the top right of the full-screen map shows the crop, the unit and the range of each colour. The colours match the yield map in Rate Controller.

### Mini mode

When opened from the menu, the yield map starts as a small floating 300×300 overlay (mini mode). The title bar shows the active job name and zoom controls.

| Control | Action |
|---------|--------|
| **─** / **+** | Zoom out / in |
| **×** | Close the map overlay |
| Click the map | Expand to full-screen mode |
| Drag the title bar | Move the overlay |

The arrow shows the combine. The yield strip starts some distance behind it because of the processing delay, so it can be off the map when zoomed in.

The mini map position is remembered between sessions.

### Full-screen mode

Click the map to expand to full screen. The toolbar at the top provides:

| Control | Action |
|---------|--------|
| Job selector (drop-down) | Choose which job to display. The map zooms to fit it. With more than one year of jobs, a year list appears beside it |
| **▲** | Follow the combine: the map stays centred on it and turns with its direction. Press again for north-up. Remembered for next time. Dragging the map turns it off for now |
| **─** / **+** | Zoom out / in. The mouse wheel zooms in smaller steps |
| **Recalculate** | Re-derives every point's yield for the selected job from its stored raw sensor reading using the crop's latest calibration for that harvest, then repaints the map and updates the job total — see below |
| **Print** | Export the map as a PNG image — see below |
| **Close** | Close the map |

Click the map again to return to mini mode. The map can be dragged in both mini and full-screen modes.

### Live update during harvest

When the yield map is open and a job is actively recording, the map updates automatically every 2 seconds. New swath polygons are added without re-centering the view.

### Recalculating yield

If you change a crop's calibration (Sensor Baseline or Yield Factor) *after* a job was recorded, the job's existing points still reflect the old calibration. Press **Recalculate** in the full-screen toolbar, then confirm the prompt, to re-derive every point's yield from its stored raw sensor reading and repaint the map with the corrected values. The job's total in the Job Report is updated to match. This only affects the selected job and does not change the raw sensor data.

The calibration used is the last one saved for the crop and profile up to six months after the job, so a later year's calibration does not change an old job. A corrected job (see Scale weights in section 3) keeps the factor of its scale weight.

### Exporting the map as a PNG

Press **Print** in the full-screen toolbar to export the current map view (including the legend) as a PNG image.

1. A save dialog opens with a default filename of `JobName_Date.png`
2. Choose a folder and confirm
3. The image is saved and a confirmation appears in the status bar

The export folder is remembered for subsequent exports.

---

## 11. Job Report

**Menu: Menu → Reports**

The job report shows a summary of a completed or active job. Select a job from the list to view its details. With more than one year of jobs, a year list appears above it.

### Report contents

| Field | Description |
|-------|-------------|
| **Job name** | Name entered when the job was created |
| **Field** | Field name assigned to the job (if set) |
| **Crop** | Crop assigned to the job (if set) |
| **Area** | Total area harvested (ac or ha) |
| **Total** | Total mass harvested (bu or tonnes) |
| **Avg Yield** | Average yield rate across all data points |
| **Avg Moisture** | Average grain moisture across all data points |
| **Data Points** | Number of recorded GPS data points |

### Printing a report

Press **Print** to send the job summary to the system print dialog. The report is formatted as plain text suitable for any printer.

### CSV export

Press **Export CSV** to save all raw data points for the selected job.

1. A save dialog opens with a default filename of `JobName_Date.csv`
2. Choose a folder and confirm
3. The file is saved and a confirmation appears in the status bar

The export folder is remembered for subsequent exports. The CSV format is compatible with the AgOpenGPS Rate Controller yield overlay.

| Column | Description |
|--------|-------------|
| Timestamp | Date and time of the reading |
| Latitude | GPS latitude (decimal degrees) |
| Longitude | GPS longitude (decimal degrees) |
| WidthMeters | Header cutting width (metres) |
| Yield_kgha | Yield rate in kg/ha |
| ElevationMeters | GPS elevation (metres) |
| Speed_kmh | Ground speed (km/h) |
| Heading | GPS heading (degrees) |
| Moisture_pct | Grain moisture (%) |
| HaAccumulated | Cumulative area at this point (ha) |
| Sensor1Raw | Raw elevator sensor ratio |
| BushelWeight_kg | Weight of one bushel of the crop (kg) |
| Crop | Crop name |

---

## 12. Settings

**Menu: Menu → Settings**

### Units

| Units setting | bu/ac | t/ha |
|---------------|-------|------|
| **Yield rate** | bu/ac | t/ha |
| **Area** | acres | hectares |
| **Speed** | mph | km/h |
| **Mass** | bushels | tonnes |
| **Header width** | feet | metres |
| **Bushel weight** | lb/bu | Not used |

Changing units takes effect immediately. Data is stored in metric and converted for display.

Versions up to 1.1.1 stored bushels and acres. The first start of a newer version converts the saved jobs, and keeps a copy of the old data beside it: **YieldFlo before metric** and the date. An older version can't open the converted data. To go back to one, close YieldFlo, delete **YieldFlo.db** and rename the copy to **YieldFlo.db**. Jobs recorded since are lost.

### Resume Job on Start

When enabled, YieldFlo automatically reloads the active job when the app starts. Useful if the PC is rebooted during a harvest day.

### Sensor Warning

When on, a message appears if the yield sensor cuts out often. See [Sensor cuts out in heavy crop](#sensor-cuts-out-in-heavy-crop).

### Saving settings

Press **Save** to store all settings and put them into effect immediately.

Module communication is on its own page — see [Comm](#13-comm).

---

## 13. Comm

**Menu: Menu → Comm**

Sets how the module talks to the app. There is a tab for each connection type: **WiFi / Ethernet** and **CAN**. Tick **Enabled** on the tab you use — only one can be enabled. Press **Save** to apply. Changing the connection type, CAN driver or COM port asks to restart the app.

Each tab shows **Module: Connected** (green) when module data is arriving, **Not Connected** (red) when it is not, or **Not in use** on the tab that is not enabled.

If something is stopping module data from reaching the app, the page tells you when it opens — answer the question, or follow the steps it shows.

### WiFi / Ethernet tab

| Item | Description |
|------|-------------|
| **Enabled** | The module sends its data over WiFi or wired Ethernet. |
| **Module** | Connection status, with the module's IP address when connected. |
| **Firmware** | The module's firmware version. Shows `--` if the module's firmware is too old to report it. |
| **Set Up Module WiFi** | Sends the network name and password to a module. See [Setting up a module's WiFi](#setting-up-a-modules-wifi). |
| **Tablet Hotspot** | **On** (default on new installs): the tablet runs its own WiFi hotspot and the module joins it. **Off**: the module and tablet share an existing WiFi network instead. After updating from an older version it starts Off; turn it on here. |
| **Hotspot** status | The hotspot's name and state. Red text explains a problem and what to do. |

### Tablet hotspot

With **Tablet Hotspot** on, the app starts the Windows Mobile Hotspot on 2.4 GHz and keeps it on while the app runs. The module joins it like any WiFi network. Nothing depends on a phone or router being nearby.

The tablet can still get its internet (for GPS corrections) from Ethernet or from WiFi — the hotspot shares it.

The first time, the app may ask:

- **Windows Firewall is blocking module data** — press **Yes**, then **Yes** again in the Windows prompt.
- **A module is in range but not sending data** — press **Yes** to set up its WiFi.

### Setting up a module's WiFi

1. Power the module and press **Set Up Module WiFi**.
2. Select the module in the list. Press **Scan** if it is not there.
3. Without the tablet hotspot, enter the password of the WiFi network the PC is on. With the hotspot, nothing needs typing.
4. Press **Set Up Module** and confirm.

If the module is on CAN or Ethernet, setup changes it to WiFi. This needs module firmware v2026.12.23 or later. In the app, enable **WiFi / Ethernet** and press **Save** first.

Setup takes about a minute. The PC's WiFi leaves its network during that time, so do it when not harvesting — it cannot run while a job is recording. It is finished when the module's data arrives; if it fails, the message says why.

### PC WiFi on 5 GHz

The module only works on 2.4 GHz. If the tablet gets its internet from a WiFi network on 5 GHz, the hotspot may not be able to run on 2.4 GHz, and the Comm page says so in red. Set the phone or router to 2.4 GHz if it has that setting, or set the tablet:

1. Press **Windows+R**, type `ncpa.cpl` and press **Enter**.
2. Right-click **Wi-Fi** and choose **Properties**, then **Configure**, then the **Advanced** tab.
3. Set **Preferred Band** to **Prefer 2.4GHz band**. On some PCs it is called **Band** or **Wireless Mode**.
4. Press **OK** and wait for the PC to reconnect.

### Wired Ethernet

The module can also send its data over **wired Ethernet**. This needs a MIKROE **ETH WIZ Click** (MIKROE-1718) in the module's mikroBUS socket. It has not been tested yet. Other W5500 boards have a different pin layout and don't plug in. The moisture board uses the same socket, so a module can't have both.

Leave **WiFi / Ethernet** enabled, select Ethernet mode in the module's web portal, and give the PC's wired adapter a static IP on the module's subnet (default `192.168.1.x`).

> **Module setup page:** the module's own settings (communication mode, sensor signals, WiFi credentials, firmware update) are configured on its built-in web page at `http://192.168.200.1`, reached while connected to the module's WiFi hotspot — see [Module Web Portal](#15-module-web-portal).

### CAN tab

| Item | Description |
|------|-------------|
| **Enabled** | The module sends its data over CAN bus through a USB CAN adapter. |
| **CAN Driver** | The adapter's driver (SLCAN, InnoMaker, or PCAN). |
| **COM Port** | Serial/USB port for the adapter (SLCAN driver only). The button beside it refreshes the list. |
| **Adapter** | **Connected** / **Not Connected** — for the saved driver and port. |

#### Supported CAN adapters

| Driver | Adapters | Notes |
|--------|----------|-------|
| **SLCAN** | CANable (slcan firmware), SH-C30A, other SLCAN adapters | Appears as a COM port — select it under **COM Port**. |
| **InnoMaker** | InnoMaker USB2CAN | Requires the vendor's driver and SDK files: copy `InnoMakerUsb2CanLib.dll` and `LibUsbDotNet.dll` from the InnoMaker USB2CAN C# SDK (`Lib` folder) into the YieldFlo application folder. Download them as raw binaries, not from a GitHub web page. The COM Port setting is ignored — the first adapter found is used. |
| **PCAN** | Peak PCAN-USB | Install the PEAK device driver package (includes PCAN-Basic) from peak-system.com — no files need to be copied. The COM Port setting is ignored — the first adapter found on PCAN USB channels 1–8 is used. |

If CAN fails to start, the reason is written to the error log in `Documents\YieldFlo\Logs`.

### GPS tab

Sets where position and speed come from. Press **Save** to apply; no restart is needed.

| Item | Description |
|------|-------------|
| **GPS Source** | **AgOpenGPS** (default), or **Serial (NMEA)** for a receiver connected to a COM port. |
| **COM Port** | The receiver's port. The button beside it refreshes the list. |
| **Baud Rate** | Must match the receiver. |
| **Status** | Fix type, updates per second and speed. Red text explains a problem. |

The receiver must send GGA, and VTG or RMC, 5 times a second or more. Check its signal level before connecting it: a normal USB serial adapter is RS232.

With a serial receiver, measure the header's **Ahead of Pivot** distance from the GPS antenna.

---

## 14. Language

**Menu: Menu → Language**

YieldFlo supports the following languages:

| Code | Language |
|------|----------|
| en | English |
| bg | Bulgarian |
| de | German |
| fr | French |
| hu | Hungarian |
| nl | Dutch |
| pl | Polish |
| ru | Russian |
| lt | Lithuanian |

### Changing language

1. Press **Menu → Language**
2. Select the desired language from the list
3. Press **Save & Restart**

YieldFlo will restart automatically with the new language applied.

> **Note:** If AgOpenGPS is already installed, YieldFlo will automatically use the same language on first launch.

---

## 15. Module Web Portal

The YieldFlo module has a built-in settings page served from its own WiFi hotspot. Use it to configure the communication mode, the optical sensor signals, and WiFi credentials, and to update the module firmware.

### Opening the portal

1. Power the module. It broadcasts a WiFi hotspot named `YieldFlo_ESP32_XXXXXXXX` (the suffix is unique to each module).
2. Connect the PC, tablet, or phone to that hotspot.
3. Browse to `http://192.168.200.1` (with the default module ID 0 — the address is 192.168.(200 + module ID).1).

### Settings

| Setting | Description |
|---------|-------------|
| **Communication — Mode** | WiFi (UDP), CAN bus, or Ethernet (UDP over a wired ETH WIZ Click board). WiFi/Ethernet and CAN must match the tab enabled on the app's [Comm](#13-comm) page — the app treats WiFi and Ethernet identically. |
| **Communication — Ethernet subnet** | First three octets of the wired network (default `192.168.1`). The module takes IP `subnet.(50 + module ID)`; give the PC's wired adapter a static IP on the same subnet (e.g. `192.168.1.10`). In Ethernet mode the portal shows whether the Ethernet board and cable link are detected. |
| **Optical Sensor — Signals** | **Main only** (default): only the main signal wire is used. Short glitches are still filtered; only the comparison with the comp wire is off. **Main + Comp**: both receiver outputs are wired to the module. The module compares them on every edge and rejects electrical noise glitches. Use only if the comp wire is connected. Without it nothing is recorded. |
| **Optical Sensor — Polarity** | **PNP** (default — output HIGH with beam clear, the common choice for this kind of sensor) or **NPN** (inverted logic). Select NPN if flow reads high with no grain and low with grain. |
| **Work Switch** | **Off** (default) or **On**. A switch on the header that turns recording on and off. Connect it between J7 pin 2 and ground, closed when the header is down. Do not connect 12 V to it. |
| **Work Switch — Pin** | Leave at **35 (RPM, J7 pin 2)**. The other pins are not on J7. |
| **Work Switch — Reverse** | **Yes** if the switch is open when the header is down. |

Press **Save / Restart** to store the settings in the module and restart it.

WiFi settings and calibration are on their own pages — follow the **WiFi Network** and **Calibration** links at the bottom of the portal.

The bottom of the portal also shows whether the app is connected: **YieldFlo connected on** and the network, or **YieldFlo not connected**. It updates by itself. In CAN mode it shows nothing.

### WiFi network

The **WiFi Network** page joins the module to an existing network and sets the password for the module's own hotspot. The module keeps its hotspot running whether or not it joins a network, so the portal stays reachable either way.

The top of the page shows the current connection.

To join a network:

1. Press **Scan for Networks**. The list appears after a few seconds, strongest first, with a padlock on networks that need a password.
2. Tap a network name to fill it in.
3. Enter the password.
4. Tick **Use this Network**.
5. Press **Save / Restart**.

| Setting | Description |
|---------|-------------|
| **Network** | Name of the network to join. Tap a scan result to fill this in, or type it in for a hidden network. |
| **Password** | Password for that network. |
| **Use this Network** | Joins the network. Stays on until you turn it off. |
| **Hotspot — Password** | Password for the module's own hotspot. Use 8–10 characters, or leave empty for an open hotspot. |

If the module cannot join, it keeps trying in the background and the page shows the reason. **It refused the password** means the password is wrong — correct it and press **Save / Restart**. Press **Retry Connection Now** to try again straight away after changing something at the router.

### Calibration

The **Calibration** page is for using the module without the app. With the app connected over WiFi or Ethernet you don't need it: the app sends its own calibration, and the page can't change it.

The app's calibration replaces the module's for the same crop. To keep a factor made on this page, enter it in the app under **Menu → Yield Cal**.

| Setting | Description |
|---------|-------------|
| **Crop** | Choose a crop and press **Use**, or type a new one and press **Add**. The module keeps 12 crops. After that, a new one replaces the crop not used for the longest time |
| **Yield factor** | Set by the calibration run, or typed in |
| **Moisture offset**, **Moisture scale** | As in [Moisture Calibration](#9-moisture-calibration), for this crop |
| **Delay** | Processing delay in seconds |
| **Baseline** | What the sensor reads with an empty elevator. The same for all crops |

Press **Save** below the values to keep them.

To set the baseline, run the elevator empty at harvest speed and press **Set Empty**. It takes 10 seconds. **Beam blocked now** shows the sensor's reading.

To calibrate against a scale:

1. Choose the crop and set the baseline
2. Press **Start Run** and harvest at least one full tank
3. Press **Stop Run** and weigh the grain
4. Enter the **Scale weight** and its unit, and press **Save New Factor**

The run goes on if the module is turned off and on again, for example at lunch. Let the elevator run empty for 10 seconds before turning it off. The page then says the module restarted during the run. If grain was flowing when the power went off, stop the run and start a new one. **Clear Run** removes a stopped run you don't want.

### Firmware update

The **Update Firmware** link at the bottom of the portal opens the over-the-air update page. Select the compiled firmware file (`.bin`) and upload it — the module flashes itself and restarts. The installed firmware version is shown at the top of the portal page.

> **Note:** Updates normally keep the module's settings. Check them in the portal afterwards.

---

## 16. Troubleshooting

### GPS indicator stays red

- Confirm AgOpenGPS is running on the same PC or local network
- Check that both apps are on the same subnet

### Module indicator stays off

- Open **Menu → Comm** — it shows the module status and explains common problems when it opens
- Check the module is powered and the WiFi or CAN connection is active
- In WiFi mode, confirm the PC is connected to the correct network
- Check the module LED for status indication
- Restart the module and wait 10–15 seconds for it to connect

### Module will not join the tablet hotspot

- On **Menu → Comm**, check the hotspot status reads **On**
- If the status says the PC is on 5 GHz, follow [PC WiFi on 5 GHz](#pc-wifi-on-5-ghz)
- If asked about the firewall, press **Yes** and allow the Windows prompt
- Press **Set Up Module WiFi** to send the hotspot details to the module again — needed after a firmware update that resets the module

### Module will not join a WiFi network

- Open the module portal and follow the **WiFi Network** link — the page shows the current state
- **It refused the password** means the password is wrong; correct it and press **Save / Restart**
- Press **Scan for Networks** to confirm the network is in range
- Press **Retry Connection Now** after changing anything at the router

### Yield reads zero or very low

- Check the elevator optical sensor alignment and wiring
- Verify the Sensor Baseline is set correctly (set with elevator running empty)
- Confirm the processing delay is appropriate for your combine
- If the sensor's complementary wire is not connected, set **Signals** to **Main only** in the module web portal — in Main + Comp mode without it, nothing is recorded and the app shows `NO COMP`

### Sensor cuts out in heavy crop

The sensor needs a clear gap between paddles. If grain or dirt fills the gap, **Elev Flow** stays near 100%, the **Paddles** rate falls and the sensor cuts out. Up to 2 seconds is filled in with the last good reading. Longer than that, recording pauses.

**Sensor blocked often. Check lens and flow.** appears after 5 cut-outs in 5 minutes, at most every 30 minutes. It can be turned off in [Settings](#12-settings).

- Clean both sensor lenses
- Slow down and see if the paddle rate recovers
- Check the elevator chain, paddles and sensor position
- Don't calibrate while this is happening. Ground and grain are missing, so the factor will be too high

### Moisture reads incorrectly

- Verify the moisture sensor is installed and wired correctly
- Check that the moisture calibration (offset and scale) is set for the crop in **Menu → Moisture Cal**
- Compare against a certified grain moisture meter and adjust the calibration

### App crashes on start

- Check `YieldFlo_Crash.log` in the application folder for details

### Job does not resume after restart

- Ensure **Resume Job on Start** is enabled in Settings
- The job must have been active (not stopped) when YieldFlo was closed

### AOG UDP failed to start

- If AgOpenGPS Rate Controller (RC) is running, both RC and YieldFlo must be built from current source for UDP port sharing to work
- YieldFlo will still function for module data — only GPS reception will be affected

---

*YieldFlo is designed for use with AgOpenGPS. It is not a certified weighing system and should not be used as the sole basis for grain settlement.*
