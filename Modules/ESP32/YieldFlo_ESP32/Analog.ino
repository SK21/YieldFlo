
// Writes an ADS1115 register. Retries a transient I2C NACK before giving up —
// a lost write must not be assumed to have succeeded, or the local ADSstate
// desyncs from the ADC's actual channel and moisture/temperature silently swap.
static bool WriteADS(byte reg, byte hi, byte lo)
{
	for (uint8_t attempt = 0; attempt < 3; attempt++)
	{
		Wire.beginTransmission(ADS1115_Address);
		Wire.write(reg);
		Wire.write(hi);
		Wire.write(lo);
		if (Wire.endTransmission() == 0) return true;
	}
	return false;
}

static uint8_t ADSstate = 0;		// result pending: 0 = Moisture A, 1 = Moisture B, 2 = temperature
static int16_t MoistureA = 0;
static uint32_t LastADSStartMs = 0;

// Starts the conversion for a state. ADSstate only advances if the write took —
// otherwise the ADC is still on the old channel and its next result would be
// labelled as the wrong one.
// OS=1, MODE=1 (single shot) / DR=001 (16 SPS), COMP_QUE=00
static bool StartConversion(uint8_t state)
{
	byte hi;
	switch (state)
	{
	case 0:  hi = 0b11100001; break;	// MUX=110 (AIN2), PGA=000 (6.144V)
	case 1:  hi = 0b11010001; break;	// MUX=101 (AIN1), PGA=000 (6.144V)
	default: hi = 0b11000011; break;	// MUX=100 (AIN0), PGA=001 (4.096V)
	}
	if (!WriteADS(0x01, hi, 0b00100000)) return false;
	ADSstate = state;
	return true;
}

// Sets up the ADS1115 and starts a moisture conversion. Used at boot, and again
// by ReadAnalog() when readings stop. The thresholds are rewritten every time
// because an ADS1115 that lost power has forgotten them, and without them
// ALERT/RDY never signals. Stops at the first failed write.
bool StartADS()
{
	LastADSStartMs = millis();
	ADSconversionReady = false;
	ADSstate = 0;

	// Lo_thresh (0x02) MSB=0 and Hi_thresh (0x03) MSB=1 put ALERT/RDY into conversion-ready mode
	if (!WriteADS(0x02, 0x00, 0x00)) return false;
	if (!WriteADS(0x03, 0x80, 0x00)) return false;

	return StartConversion(0);
}

void ReadAnalog()
{
	// ADS1115 channel assignments (Moisture1 daughter board):
	//   AIN2  Moisture A    (YF1 J7 pin 6)
	//   AIN1  Moisture B    (YF1 J7 pin 5)
	//   AIN0  temperature   (YF1 J7 pin 4)
	//
	// Moisture is A - B. The ADS1115 has no AIN2-AIN1 mode, so they are read one
	// after the other and subtracted. They use the 6.144V range so a 5V signal
	// isn't cut off; the result is scaled to 4.096V counts, the units the app's
	// calibration uses.
	//
	// Conversion-ready interrupt (MDL.AlertPin) sets ADSconversionReady.
	// ADSstate tracks which channel result is pending.

	if (ADSfound)
	{
		// Each conversion is started by reading the one before, so one missed
		// read or interrupt stops them all. Start again after 1 s without any.
		if (millis() - LastADSReadMs > 1000 && millis() - LastADSStartMs > 1000) StartADS();

		if (ADSconversionReady)
		{
			ADSconversionReady = false;

			// Read result from conversion register
			Wire.beginTransmission(ADS1115_Address);
			Wire.write(0x00);	// Conversion register
			// If this fails, the read below would return the config register instead
			if (Wire.endTransmission() != 0) return;

			if (Wire.requestFrom(ADS1115_Address, 2) == 2)
			{
				uint8_t hiByte = Wire.read();
				uint8_t loByte = Wire.read();
				int16_t raw = (int16_t)((uint16_t)hiByte << 8 | loByte);
				LastADSReadMs = millis();

				if (ADSstate == 0)
				{
					MoistureA = raw;
					StartConversion(1);
				}
				else if (ADSstate == 1)
				{
					int32_t moisture = ((int32_t)MoistureA - raw) * 3 / 2;	// 6.144V to 4.096V counts
					MoistureReading = (int16_t)constrain(moisture, 0, 32767);
					StartConversion(2);
				}
				else
				{
					TemperatureReading = raw;
					StartConversion(0);
				}
			}
		}
	}
	else
	{
		// Fallback: ESP32 native ADC
		if (MDL.AnalogPin < NC) MoistureReading = (int16_t)analogRead(MDL.AnalogPin);
	}
}

// ADS1115 is only "OK" if it was actually found AND has produced a
// conversion recently — a dropped I2C connection stops ADSconversionReady
// from firing without ever clearing ADSfound, which would otherwise report
// stale/frozen moisture+temperature as good indefinitely.
const uint32_t ADS_STALE_MS = 1000;
bool ADSFresh()
{
	return ADSfound && (millis() - LastADSReadMs) < ADS_STALE_MS;
}





