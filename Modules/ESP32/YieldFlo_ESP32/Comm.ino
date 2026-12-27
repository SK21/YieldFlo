
// ── Shared 8-byte data body ──────────────────────────────────────────────
// Both SendComm() and SendCAN() build this body from the same sensor state.
// Layout:
//   [0]   status_flags  bit0=SensorOK, bit1=RPMPresent, bit2=MoistureOK,
//                       bit3=CompFault, bit4=work switch fitted,
//                       bit5=work switch on
//   [1-2] sensor_ratio  uint16 LE  (ratio × 1000, 0–1000 = 0.0–100.0%)
//   [3-4] moisture_raw  uint16 LE  (value × 10 = tenths %)
//   [5-6] module_rpm    uint16 LE
//   [7]   noise_count   uint8  (ISR-rejected edges this window, capped at 255)

static void BuildDataBody(byte body[8])
{
	static uint32_t lastMs = 0;

	noInterrupts();
	uint32_t pulses = RPMpulseCount;  RPMpulseCount = 0;
	uint16_t noise = NoiseCount;     NoiseCount = 0;
	interrupts();

	uint32_t now = millis();
	uint32_t elapsed = now - lastMs;
	lastMs = now;

	// RPM: 1 magnet/rev, normalized by the ACTUAL elapsed time since the last
	// call rather than an assumed fixed 200ms window — a skipped send (e.g.
	// CAN Bus Off recovery) lets pulses accumulate over a longer window, and
	// the old fixed-300 multiplier would report a spurious RPM spike on the
	// next send. Same fix TakePaddleHz() already applies to paddle Hz.
	// Fixed reference 200 when no RPM sensor — app uses this to detect absence.
	uint16_t rpm;
	if (RpmInUse())
	{
		uint32_t rpmCalc = (elapsed == 0) ? 0
			: (uint32_t)(((uint64_t)pulses * 60000 + elapsed / 2) / elapsed);
		rpm = (rpmCalc > 65535) ? 65535 : (uint16_t)rpmCalc;
	}
	else
	{
		rpm = 200;
	}

	byte flags = 0;
	if (SensorOK)        flags |= 0x01;  // bit 0 — SensorOK
	if (RpmInUse())      flags |= 0x02;  // bit 1 — RPM sensor present
	if (ADSFresh())      flags |= 0x04;  // bit 2 — MoistureOK
	// bit 3 — comp cross-check is discarding every edge; Comp is enabled but not
	// wired. Rides both transports for free: this body is memcpy'd whole into the
	// CAN frame and copied byte-for-byte into the UDP packet, and an app that
	// predates the bit simply ignores it.
	if (CompFault)       flags |= 0x08;
	if (MDL.UseWorkSwitch)
	{
		flags |= 0x10;                   // bit 4 — work switch fitted
		if (WorkSwitchOn) flags |= 0x20; // bit 5 — work switch on
	}

	body[0] = flags;
	body[1] = SensorRatio & 0xFF;
	body[2] = SensorRatio >> 8;
	body[3] = MoistureReading & 0xFF;            // moisture lo 
	body[4] = MoistureReading >> 8;              // moisture hi
	body[5] = rpm & 0xFF;
	body[6] = rpm >> 8;
	body[7] = (noise > 255) ? 255 : (uint8_t)noise;
}

// ── CAN bus health monitoring ─────────────────────────────────────────────
static uint32_t LastBusOffMs = 0;
static uint8_t  BusOffCount = 0;

// Called every loop() when CAN mode is active.
// Handles Bus Off recovery and falls back to WiFi after repeated failures.
void CheckCanBus()
{
	twai_status_info_t st;
	if (twai_get_status_info(&st) != ESP_OK) return;

	if (st.state == TWAI_STATE_BUS_OFF)
	{
		if (millis() - LastBusOffMs > 3000)
		{
			LastBusOffMs = millis();
			BusOffCount++;
			Serial.print("CAN Bus Off. Recovery attempt ");
			Serial.println(BusOffCount);
			twai_initiate_recovery();   // waits for 128 × 11 recessive bits, then auto-starts
		}

		if (BusOffCount > 5)
		{
			Serial.println("CAN Bus Off: persistent. Falling back to WiFi.");
			MDL.CommMode = CommModeWifi;     // session only — EEPROM unchanged, reverts on restart
			BusOffCount = 0;
			SendLastPK1 = 0;         // send WiFi immediately on next loop
		}
	}
	else if (st.state == TWAI_STATE_STOPPED)
	{
		twai_start();
	}

	// Status line — the controller's own account of what is wrong:
	//   msgs_to_tx growing + no errors = RX line stuck dominant (bus "always busy")
	//   tx_error_counter pinned high   = frames going out but never ACKed
	//   bus_error_count climbing       = bit/form errors (TXD/RXD wiring)
	// Checked every 5 s but printed only when something changed, so a healthy
	// steady bus is silent and a developing fault still logs every 5 s.
	static uint32_t LastStatusMs = 0;
	static twai_status_info_t PrevSt;
	static bool StatusPrinted = false;
	if (millis() - LastStatusMs > 5000)
	{
		LastStatusMs = millis();

		if (StatusPrinted
			&& st.state == PrevSt.state
			&& st.msgs_to_tx == PrevSt.msgs_to_tx
			&& st.tx_error_counter == PrevSt.tx_error_counter
			&& st.rx_error_counter == PrevSt.rx_error_counter
			&& st.tx_failed_count == PrevSt.tx_failed_count
			&& st.bus_error_count == PrevSt.bus_error_count
			&& st.arb_lost_count == PrevSt.arb_lost_count) return;

		PrevSt = st;
		StatusPrinted = true;

		Serial.print("CAN state=");
		Serial.print((int)st.state);
		Serial.print(" txq=");
		Serial.print(st.msgs_to_tx);
		Serial.print(" TEC=");
		Serial.print(st.tx_error_counter);
		Serial.print(" REC=");
		Serial.print(st.rx_error_counter);
		Serial.print(" txFailed=");
		Serial.print(st.tx_failed_count);
		Serial.print(" busErr=");
		Serial.print(st.bus_error_count);
		Serial.print(" arbLost=");
		Serial.println(st.arb_lost_count);
	}
}

void SendCAN()
{
	SendCANPK1();
	SendCANPK2();
}

// ── CAN bus send (5 Hz) ──────────────────────────────────────────────────
// Frame ID: 0x18FF00F8 (Extended, Priority=6, PF=0xFF ProprietaryB, PS=0x00, SA=0xF8)
void SendCANPK1()
{
	if (millis() - SendLastPK1 < SendTimePK1) return;

	// Skip transmit only if controller is stopped. Do NOT gate on tx_error_counter:
	// with no ACKing node on the bus (app not open yet) TEC rises to error-passive,
	// and TEC only falls on successful TX — a TEC guard here would block transmit
	// forever. ACK errors at error-passive cannot reach Bus Off (CAN spec), so
	// transmitting in that state is safe; CheckCanBus handles recovery if it stops.
	twai_status_info_t st;
	if (twai_get_status_info(&st) != ESP_OK)           return;
	if (st.state != TWAI_STATE_RUNNING)                return;

	SendLastPK1 = millis();

	byte body[8];
	BuildDataBody(body);

	twai_message_t msg;
	memset(&msg, 0, sizeof(msg));
	msg.extd = 1;
	msg.identifier = 0x18FF00F8;
	msg.data_length_code = 8;
	memcpy(msg.data, body, 8);

	twai_transmit(&msg, pdMS_TO_TICKS(10));
}

void SendCANPK2()
{
	if (millis() - SendLastPK2 > SendTimePK2)
	{
		SendLastPK2 = millis();
		twai_status_info_t st;
		if (twai_get_status_info(&st) != ESP_OK) return;
		if (st.state != TWAI_STATE_RUNNING)      return;

		byte flags = ADSFresh() ? 0x01 : 0x00;
		flags |= 0x02;		// bit 1 — paddle_hz field present
		flags |= 0x04;		// bit 2 — min_cycle_ms field present
		flags |= 0x08;		// bit 3 — gate_rejects field present
		flags |= 0x10;		// bit 4 — median_cycle_ms field present
		int16_t temp = TemperatureReading;

		twai_message_t msg;
		memset(&msg, 0, sizeof(msg));
		msg.extd = 1;
		msg.identifier = 0x18FF01F8;
		msg.data_length_code = 8;
		msg.data[0] = flags;
		msg.data[1] = (byte)(temp & 0xFF);
		msg.data[2] = (byte)((temp >> 8) & 0xFF);
		msg.data[3] = TakePaddleHz();
		msg.data[4] = TakeMinCycleMs();
		msg.data[5] = TakeGateRejects();
		msg.data[6] = GetMedianCycleMs();

		twai_transmit(&msg, pdMS_TO_TICKS(10));
	}
}

void SendUdp()
{
	SendUdpPK1();
	SendUdpPK2();
	SendUdpPK3();
	SendUdpStatus();
}

// Send one packet on the configured UDP transport (WiFi or W5500 ethernet)
void UdpSend(byte pkt[], int len)
{
	if (MDL.CommMode == CommModeEth)
	{
		if (!EthChipFound || Ethernet.linkStatus() != LinkON) return;
		UDP_Ethernet.beginPacket(Ethernet_DestinationIP, ModuleSendPort);
		UDP_Ethernet.write(pkt, len);
		UDP_Ethernet.endPacket();
	}
	else
	{
		UDP_Wifi.beginPacket(Wifi_DestinationIP, ModuleSendPort);
		UDP_Wifi.write(pkt, len);
		UDP_Wifi.endPacket();
	}
}

// ── UDP send (5 Hz) ──────────────────────────────────────────────────────
void SendUdpPK1()
{
	if (millis() - SendLastPK1 < SendTimePK1) return;
	SendLastPK1 = millis();

	byte body[8];
	BuildDataBody(body);

	// Build 11-byte UDP packet (PGN 40001)
	byte pkt[11];
	pkt[0] = 0x41;		// PGN 40001 low byte
	pkt[1] = 0x9C;		// PGN 40001 high byte
	pkt[2] = body[0];	// status_flags
	pkt[3] = body[1];	// sensor_ratio lo
	pkt[4] = body[2];	// sensor_ratio hi
	pkt[5] = body[3];	// moisture_raw lo
	pkt[6] = body[4];	// moisture_raw hi
	pkt[7] = body[5];	// module_rpm lo
	pkt[8] = body[6];	// module_rpm hi
	pkt[9] = body[7];	// noise_count
	pkt[10] = CRC(pkt, 10, 0);

	UdpSend(pkt, 11);
}

// ── Second packet: temperature + paddle rate (1 Hz) ─────────────────────
// UDP  — 10 bytes, PGN 40002  (was 9 before median_cycle_ms; 8 before
//        gate_rejects, 7 before min_cycle_ms, 6 before paddle_hz — the app
//        reads by flag bit and length, so a module on older firmware still
//        parses correctly)
//   [0-1] PGN 40002 LE  (0x42 0x9C)
//   [2]   flags  bit0=TempOK, bit1=PaddleHzPresent, bit2=MinCycleMsPresent,
//                bit3=GateRejectsPresent, bit4=MedianCycleMsPresent
//   [3-4] temp_raw int16 LE  (raw ADS1115 AIN0 reading)
//   [5]   paddle_hz uint8  (completed paddle cycles per second)
//   [6]   min_cycle_ms uint8  (shortest completed paddle cycle this window, ms; 255=none/clipped)
//   [7]   gate_rejects uint8  (leading edges the period gate rejected this window)
//   [8]   median_cycle_ms uint8  (gate's period estimate, ms; 0=gate unarmed, 255=clipped)
//   [9]   CRC8
// CAN  — ID 0x18FF01F8, DLC=8, [0]=flags, [1-2]=temp_raw, [3]=paddle_hz,
//        [4]=min_cycle_ms, [5]=gate_rejects, [6]=median_cycle_ms, [7]=0
//
// The CRC is always the last byte and is computed over everything before it, so
// growing the packet needs no change on either side beyond the length.

void SendUdpPK2()
{
	if (millis() - SendLastPK2 > SendTimePK2)
	{
		SendLastPK2 = millis();
		byte flags = ADSFresh() ? 0x01 : 0x00;
		flags |= 0x02;		// bit 1 — paddle_hz field present
		flags |= 0x04;		// bit 2 — min_cycle_ms field present
		flags |= 0x08;		// bit 3 — gate_rejects field present
		flags |= 0x10;		// bit 4 — median_cycle_ms field present
		int16_t temp = TemperatureReading;

		byte pkt[10];
		pkt[0] = 0x42;
		pkt[1] = 0x9C;
		pkt[2] = flags;
		pkt[3] = (byte)(temp & 0xFF);
		pkt[4] = (byte)((temp >> 8) & 0xFF);
		pkt[5] = TakePaddleHz();
		pkt[6] = TakeMinCycleMs();
		pkt[7] = TakeGateRejects();
		pkt[8] = GetMedianCycleMs();
		pkt[9] = CRC(pkt, 9, 0);

		UdpSend(pkt, 10);
	}
}

// ── Third packet: module identity (1 Hz, WiFi and Ethernet only) ─────────
// UDP  — 13 bytes, PGN 40003
//   [0-1]   PGN 40003 LE  (0x43 0x9C)
//   [2-3]   'Y' 'F'
//   [4]     format version, 1
//   [5]     module ID
//   [6-7]   InoID uint16 LE  (firmware date, DDMMY)
//   [8]     reset reason  (see ResetReasonCode)
//   [9]     bits 0-1 comm mode, bit 2 Main + Comp, bit 3 NPN, bit 4 ADS found
//   [10-11] running time uint16 LE, seconds, stops at 65535
//   [12]    CRC8
void SendUdpPK3()
{
	if (millis() - SendLastPK3 < SendTimePK3) return;
	SendLastPK3 = millis();

	uint32_t secs = millis() / 1000;
	if (secs > 65535) secs = 65535;

	byte mode = MDL.CommMode & 0x03;
	if (MDL.UseCompSignal) mode |= 0x04;
	if (MDL.InvertSensor) mode |= 0x08;
	if (ADSfound) mode |= 0x10;

	byte pkt[13];
	pkt[0] = 0x43;		// PGN 40003 low byte
	pkt[1] = 0x9C;		// PGN 40003 high byte
	pkt[2] = 'Y';
	pkt[3] = 'F';
	pkt[4] = 1;
	pkt[5] = MDL.ID;
	pkt[6] = (byte)((uint16_t)InoID & 0xFF);
	pkt[7] = (byte)((uint16_t)InoID >> 8);
	pkt[8] = ResetReasonCode;
	pkt[9] = mode;
	pkt[10] = (byte)(secs & 0xFF);
	pkt[11] = (byte)(secs >> 8);
	pkt[12] = CRC(pkt, 12, 0);

	UdpSend(pkt, 13);
}


// ── Calibrated values (1 Hz, WiFi and Ethernet only) ─────────────────────
// PGN 40005, layout in YieldCal.h. The app compares them with its own.
void SendUdpStatus()
{
	if (millis() - SendLastStatus < SendTimeStatus) return;
	SendLastStatus = millis();

	ModuleStatus s;
	bool blocked = TakeBeamTimes(s.LongestBlockedMs, s.ShortestGapMs);
	s.Flags = (Totals.Fault ? 0x01 : 0) | (Totals.Held ? 0x02 : 0) | (ADSFresh() ? 0x04 : 0)
		| (Totals.RunActive ? 0x08 : 0) | (blocked ? 0x10 : 0) | (DropoutBeam << 5);
	DropoutBeam = 0;
	s.FlowKgs = Totals.TakeAverage();
	s.Moisture = MoisturePercent(MoistureReading, Cal);
	s.TotalKg = Totals.TotalKg;
	s.RunKg = RunKg(Totals.RunUnits, Cal.Crop[RunCrop].Factor);
	s.Check = CalCheck(Cal);

	byte pkt[StatusMsgLen];
	BuildStatusMsg(s, pkt);
	UdpSend(pkt, StatusMsgLen);
}

// ── Receive ──────────────────────────────────────────────────────────────
// From the app: the calibration, PGN 40006, or that it is there, PGN 40007.
uint32_t LastAppMs = 0;
bool AppSeen = false;
String AppNetwork;					// where its last message came from

static void TakeMsg(const byte* msg, int sz, const String& network)
{
	if (!IsCalMsg(msg, sz) && !IsHereMsg(msg, sz)) return;
	LastAppMs = millis();
	AppSeen = true;
	AppNetwork = network;
	ReceiveCal(msg, sz);
}

// For the main page. Empty in CAN mode: the app sends nothing there, so the module can't tell.
String AppStatus()
{
	if (MDL.CommMode == CommModeCan) return "";
	if (!AppSeen || millis() - LastAppMs > 30000) return "YieldFlo not connected";
	return "YieldFlo connected on " + AppNetwork;
}

static String WifiNetworkOf(const IPAddress& from)
{
	IPAddress own = WiFi.softAPIP();
	bool hotspot = from[0] == own[0] && from[1] == own[1] && from[2] == own[2];
	return hotspot ? WiFi.softAPSSID() : String(MDL.SSID);
}

void ReceiveComm()
{
	byte msg[CalMsgMax + 1];
	int sz = UDP_Wifi.parsePacket();
	while (sz > 0)
	{
		if (sz <= (int)sizeof(msg) && UDP_Wifi.read(msg, sizeof(msg)) == sz) TakeMsg(msg, sz, WifiNetworkOf(UDP_Wifi.remoteIP()));
		UDP_Wifi.flush();
		sz = UDP_Wifi.parsePacket();
	}

	if (EthChipFound)
	{
		sz = UDP_Ethernet.parsePacket();
		while (sz > 0)
		{
			if (sz <= (int)sizeof(msg) && UDP_Ethernet.read(msg, sizeof(msg)) == sz) TakeMsg(msg, sz, "Ethernet");
			UDP_Ethernet.flush();
			sz = UDP_Ethernet.parsePacket();
		}
	}
}
