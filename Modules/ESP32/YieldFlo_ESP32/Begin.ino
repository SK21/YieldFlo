
// esp_reset_reason() → the shared code set (see ResetReasonCode in the main
// sketch). Brownout is the one worth catching: a module that dips and reboots
// mid-job otherwise leaves no trace at all.
static uint8_t MapResetReason()
{
	switch (esp_reset_reason())
	{
	case ESP_RST_POWERON:  return 1;
	case ESP_RST_EXT:      return 2;
	case ESP_RST_SW:       return 3;
	case ESP_RST_INT_WDT:
	case ESP_RST_TASK_WDT:
	case ESP_RST_WDT:      return 4;
	case ESP_RST_BROWNOUT: return 5;
	case ESP_RST_PANIC:    return 6;
	case ESP_RST_UNKNOWN:  return 0;
	default:               return 7;
	}
}

void DoSetup()
{
	uint8_t ErrorCount = 0;
	ResetReasonCode = MapResetReason();
	Serial.begin(38400);
	// Was 5 s, to give a serial monitor time to attach. Cut to 0.5 s (2026-11-01):
	// it delayed the first WiFi join after every reboot, which made module setup from
	// the app slow. A monitor opened later misses only the first few boot lines.
	delay(500);
	Serial.println();
	Serial.println();
	Serial.println(InoDescription);
	Serial.println();

	EEPROM.begin(256);
	LoadData();
	StartCal();


	Serial.println("");
	Serial.println(InoDescription);

	// version
	uint16_t yr = InoID % 10 + 2020;
	uint16_t rest = InoID / 10;
	uint8_t mn = rest % 100;
	uint16_t dy = rest / 100;

	String fwVer;
	if (mn <= 12 && dy <= 31)
	{
		fwVer = "Firmware Version: v";
		fwVer += String(yr);
		fwVer += ".";
		if (mn < 10) fwVer += "0";
		fwVer += String(mn);
		fwVer += ".";
		if (dy < 10) fwVer += "0";
		fwVer += String(dy);
	}
	else
	{
		fwVer = "Firmware Version: invalid";
	}
	Serial.println(fwVer);

	Serial.print("Module ID: ");
	Serial.println(MDL.ID);
	Serial.println("");

	// I2C
	Wire.begin();			// I2C on pins SCL 22, SDA 21
	Wire.setClock(400000);	//Increase I2C data rate to 400kHz
	Wire.setTimeOut(25);	// ms — a stuck bus must not hold up the yield data

	// ADS1115
	if (MDL.ADS1115Enabled)
	{
		Serial.print("Starting ADS1115 at address ");
		Serial.println(ADS1115_Address);
		while (!ADSfound)
		{
			Wire.beginTransmission(ADS1115_Address);
			Wire.write(0b00000000);	//Point to Conversion register
			Wire.endTransmission();
			ADSfound = (Wire.requestFrom(ADS1115_Address, 2) == 2);
			Serial.print(".");
			delay(500);
			if (ErrorCount++ > 10) break;
		}
		Serial.println("");
		if (ADSfound)
		{
			Serial.println("ADS1115 found.");
			Serial.println("");

			// Attach interrupt — ALERT/RDY is open-drain active-low
			pinMode(MDL.AlertPin, INPUT_PULLUP);
			attachInterrupt(digitalPinToInterrupt(MDL.AlertPin), onADSReady, FALLING);

			StartADS();		// first conversion
		}
		else
		{
			Serial.println("ADS1115 not found.");
			Serial.println("ADS1115 disabled.");
			Serial.println("");
		}
	}

	// Optical sensor
	Serial.print("Starting optical sensor ... ");
	if (MDL.MainPin < NC && (!MDL.UseCompSignal || MDL.CompPin < NC))
	{
		pinMode(MDL.MainPin, INPUT);
		attachInterrupt(digitalPinToInterrupt(MDL.MainPin), onSensorEdge, CHANGE);
		if (MDL.UseCompSignal)
		{
			pinMode(MDL.CompPin, INPUT);
			attachInterrupt(digitalPinToInterrupt(MDL.CompPin), onSensorEdge, CHANGE);
		}
		BeamBlocked = ((digitalRead(MDL.MainPin) == HIGH) == MDL.InvertSensor);	// PNP: HIGH = clear; NPN inverted
		LastEdgeUs = micros();
		SegStartUs = LastEdgeUs;
		Serial.println(MDL.UseCompSignal ? "OK (Main + Comp)." : "OK (Main only).");
	}
	else
	{
		Serial.println("pins not configured.");
	}

	// work switch — see Flow.ino
	StartWorkSwitch();

	// RPM sensor
	if (RpmInUse())
	{
		Serial.print("Starting RPM sensor ... ");
		pinMode(MDL.RPMpin, INPUT);
		attachInterrupt(digitalPinToInterrupt(MDL.RPMpin), onRPMedge, RISING);
		LastRPMedgeUs = micros();
		Serial.println("OK.");
	}

	// Wifi access point — see Wifi.ino
	StartWifiAP();

	// web server
	Serial.println();
	Serial.println("Starting Web Server");

	server.on("/", HandleRoot);
	server.on("/wifi", HandleWifiPage);		// all WiFi settings — see PgWifi.ino
	if (ShowCalPage) server.on("/cal", HandleCalPage);		// calibration — see PgCal.ino
	server.on("/caldata", HTTP_GET, HandleCalData);
	server.on("/app", HTTP_GET, []() { server.send(200, "text/plain; charset=utf-8", AppStatus()); });
	server.onNotFound(HandleRoot);

	server.on("/generate_204", []() {server.send(204, "text/plain", "");	});
	server.on("/fwlink", []() { server.send(200, "text/plain", "OK"); });
	server.on("/hotspot-detect.html", HTTP_GET, []() { server.send(200, "text/html", "<html><body>Portal</body></html>"); });
	server.on("/ncsi.txt", HTTP_GET, []() { server.send(200, "text/plain", "Microsoft NCSI"); });
	// Windows 10's probe — /ncsi.txt above is the Windows 7/8 one. Without this
	// the poll falls through to HandleRoot, Windows gets a page of HTML where it
	// expects this exact string, decides the hotspot is a captive portal and
	// launches the browser. It also polls for as long as a PC sits on the
	// hotspot, so answering here saves rebuilding the settings page every time.
	server.on("/connecttest.txt", HTTP_GET, []() { server.send(200, "text/plain", "Microsoft Connect Test"); });

	// Register custom update page BEFORE ESP2SOTA so it takes priority (first registration wins)
	server.on("/update", HTTP_GET, []() {
		NotePortalRequest();		// real page load — hold off station retries
		server.sendHeader("Connection", "close");
		server.send(200, "text/html", GetPageUpdate());
	});

	server.begin();

	MDNS.begin("yieldflo");

	/* INITIALIZE ESP2SOTA LIBRARY */
	ESP2SOTA.begin(&server);

	Serial.println("OTA started.");

	// CAN bus (TWAI) — only when configured; WiFi AP stays active for web portal regardless
	if (MDL.CommMode == CommModeCan)
	{
		Serial.print("Starting TWAI CAN (TX GPIO ");
		Serial.print(MDL.CanTxPin);
		Serial.print(", RX GPIO ");
		Serial.print(MDL.CanRxPin);
		Serial.println(") ...");
		twai_general_config_t g = TWAI_GENERAL_CONFIG_DEFAULT(
			(gpio_num_t)MDL.CanTxPin, (gpio_num_t)MDL.CanRxPin, TWAI_MODE_NORMAL);
		twai_timing_config_t  t = TWAI_TIMING_CONFIG_250KBITS();
		twai_filter_config_t  f = TWAI_FILTER_CONFIG_ACCEPT_ALL();
		if (twai_driver_install(&g, &t, &f) == ESP_OK && twai_start() == ESP_OK)
			Serial.println("TWAI CAN started at 250kbps.");
		else
			Serial.println("TWAI CAN failed to start.");
	}

	// Ethernet (W5500) — only when configured; WiFi AP stays active for web portal regardless
	if (MDL.CommMode == CommModeEth)
	{
		Serial.println("Starting Ethernet ...");
		uint8_t ip3 = 50 + MDL.ID;
		IPAddress LocalIP(MDL.EthIP0, MDL.EthIP1, MDL.EthIP2, ip3);
		static uint8_t LocalMac[] = { 0x0A, 0x0B, 0x59, 0x46, 0x0D, 0x00 };
		LocalMac[5] = ip3;

		Ethernet.init(W5500_SS);
		IPAddress Gateway(MDL.EthIP0, MDL.EthIP1, MDL.EthIP2, 1);
		IPAddress Mask(255, 255, 255, 0);
		Ethernet.begin(LocalMac, LocalIP, Gateway, Gateway, Mask);

		delay(1500);
		EthChipFound = (Ethernet.hardwareStatus() != EthernetNoHardware);
		if (EthChipFound)
		{
			if (Ethernet.linkStatus() == LinkON)
				Serial.println("Ethernet connected.");
			else
				Serial.println("Ethernet cable not connected.");
			Serial.print("Ethernet IP: ");
			Serial.println(Ethernet.localIP());
			UDP_Ethernet.begin(ListeningPort);
		}
		else
		{
			Serial.println("Ethernet hardware (W5500) not found.");
		}
		Ethernet_DestinationIP = IPAddress(MDL.EthIP0, MDL.EthIP1, MDL.EthIP2, 255);
	}

	// wifi client mode — see Wifi.ino
	StartWifiStation();

	delay(1500);

	Serial.println("");
	Serial.println("Finished setup.");
	Serial.println("");
}


void SaveData()
{
	EEPROM.put(0, (int16_t)StructVersion);
	EEPROM.put(10, MDL);
	EEPROM.commit();

	// Long enough for the page already sent to reach the browser (or the app's POST
	// to read its response) before the restart drops the connection. Was 3 s.
	delay(1000);

	ESP.restart();
}

// Settings layout of versions 4 (firmware 1.0.0) and 5. Version 4 is the same
// without the last field. Never change this — it describes what is already
// stored in modules in the field.
struct OldModuleConfig
{
	uint8_t ID;
	char APname[15];
	char APpassword[15];
	bool WifiModeUseStation;
	char SSID[15];
	char Password[15];
	bool ADS1115Enabled;
	uint8_t RPMpin;
	uint8_t CompPin;
	uint8_t MainPin;
	bool UseCompSignal;
	bool InvertSensor;
	uint8_t AlertPin;
	uint8_t AnalogPin;
	uint8_t CommMode;
	uint8_t CanTxPin;
	uint8_t CanRxPin;
	uint8_t EthIP0;
	uint8_t EthIP1;
	uint8_t EthIP2;
	uint8_t StaChannelCache;	// version 5 only
};

void DefaultWorkSwitch()
{
	MDL.UseWorkSwitch = false;
	MDL.WorkSwitchPin = 35;
	MDL.InvertSwitch = false;
}

void ImportOldSettings(int16_t Version)
{
	OldModuleConfig Old;
	EEPROM.get(10, Old);

	MDL.ID = Old.ID;
	strlcpy(MDL.APname, Old.APname, sizeof(Old.APname));
	strlcpy(MDL.APpassword, Old.APpassword, sizeof(Old.APpassword));
	MDL.WifiModeUseStation = Old.WifiModeUseStation;
	strlcpy(MDL.SSID, Old.SSID, sizeof(Old.SSID));
	strlcpy(MDL.Password, Old.Password, sizeof(Old.Password));
	MDL.ADS1115Enabled = Old.ADS1115Enabled;
	MDL.RPMpin = Old.RPMpin;
	MDL.CompPin = Old.CompPin;
	MDL.MainPin = Old.MainPin;
	MDL.UseCompSignal = Old.UseCompSignal;
	MDL.InvertSensor = Old.InvertSensor;
	MDL.AlertPin = Old.AlertPin;
	MDL.AnalogPin = Old.AnalogPin;
	MDL.CommMode = Old.CommMode;
	MDL.CanTxPin = Old.CanTxPin;
	MDL.CanRxPin = Old.CanRxPin;
	MDL.EthIP0 = Old.EthIP0;
	MDL.EthIP1 = Old.EthIP1;
	MDL.EthIP2 = Old.EthIP2;
	MDL.StaChannelCache = (Version == 5) ? Old.StaChannelCache : 0;
	DefaultWorkSwitch();
}

void LoadData()
{
	bool IsValid = false;
	int16_t StoredStructVersion;
	EEPROM.get(0, StoredStructVersion);
	if (StoredStructVersion == StructVersion)
	{
		Serial.println("Loading stored settings.");
		EEPROM.get(10, MDL);
		IsValid = ValidData();
	}
	else if (StoredStructVersion == 6)
	{
		// The same layout without the work switch fields at the end.
		Serial.println("Importing settings from version 6.");
		EEPROM.get(10, MDL);
		DefaultWorkSwitch();
		IsValid = ValidData();
		if (IsValid) SaveData();	// store in the current layout, then restart
	}
	else if (StoredStructVersion == 4 || StoredStructVersion == 5)
	{
		Serial.println("Importing settings from older firmware.");
		ImportOldSettings(StoredStructVersion);
		IsValid = ValidData();
		if (IsValid) SaveData();	// store in the current layout, then restart
	}

	if (!IsValid)
	{
		Serial.println("Stored settings not valid.");
		LoadDefaults();
		SaveData();
	}
}

// valid pins for each processor
uint8_t ValidPins0[] = { 0,2,4,5,13,14,15,16,17,18,19,21,22,23,25,26,27,32,33,34,35,36,39 };

bool PinValid(uint8_t pin)
{
	for (int i = 0; i < sizeof(ValidPins0); i++)
	{
		if (pin == ValidPins0[i]) return true;
	}
	return false;
}

// Pins offered for the work switch. Leaves out the ones the module uses and the
// ones that can stop the ESP32 from starting. PgMain.ino builds its list from this.
const uint8_t WorkSwitchPins[] = { 35,17,25,26,34,36,39 };

bool WorkSwitchPinValid(int pin)
{
	for (uint8_t p : WorkSwitchPins)
	{
		if (pin == p) return true;
	}
	return false;
}

bool ValidData()
{
	// optional pins: NC allowed, otherwise must be in the valid list
	if (MDL.RPMpin != NC && !PinValid(MDL.RPMpin)) return false;
	if (MDL.CompPin != NC && !PinValid(MDL.CompPin)) return false;
	if (MDL.MainPin != NC && !PinValid(MDL.MainPin)) return false;
	if (MDL.AlertPin != NC && !PinValid(MDL.AlertPin)) return false;
	if (MDL.AnalogPin != NC && !PinValid(MDL.AnalogPin)) return false;

	// CAN pins are fixed by the PCB and never NC. A corrupt value here makes
	// TWAI start on the wrong GPIO: the controller reads permanent dominant,
	// never joins the bus, and hangs silently with ALL error counters at zero.
	if (!PinValid(MDL.CanTxPin)) return false;
	if (!PinValid(MDL.CanRxPin)) return false;

	if (MDL.CommMode > CommModeEth) return false;

	// 0 = none cached. A corrupt value would put the softAP on a channel the
	// radio cannot use, so fail validation rather than start a broken hotspot.
	if (MDL.StaChannelCache > 13) return false;

	if (!WorkSwitchPinValid(MDL.WorkSwitchPin)) return false;

	return true;
}

void LoadDefaults()
{
	Serial.println("Loading default settings.");

	// sizeof rather than a named length: the station fields and the AP fields no
	// longer share one size, and a constant named here that does not match the
	// field it fills is how a buffer gets overrun on the next widening.
	strncpy(MDL.APname, "YieldFlo_ESP32", sizeof(MDL.APname));
	strncpy(MDL.APpassword, "", sizeof(MDL.APpassword));
	MDL.WifiModeUseStation = false;
	strncpy(MDL.SSID, "Tractor", sizeof(MDL.SSID));
	strncpy(MDL.Password, "111222333", sizeof(MDL.Password));
	MDL.ADS1115Enabled = true;
	MDL.RPMpin = 35;
	MDL.CompPin = 32;
	MDL.MainPin = 33;
	MDL.UseCompSignal = false;	// safe side — see the note on the struct field
	MDL.InvertSensor = false;
	MDL.AlertPin = 16;
	MDL.AnalogPin = NC;
	MDL.CommMode = CommModeWifi;
	MDL.CanTxPin = 14;
	MDL.CanRxPin = 27;
	MDL.EthIP0 = 192;
	MDL.EthIP1 = 168;
	MDL.EthIP2 = 1;
	MDL.StaChannelCache = 0;
	DefaultWorkSwitch();
}
