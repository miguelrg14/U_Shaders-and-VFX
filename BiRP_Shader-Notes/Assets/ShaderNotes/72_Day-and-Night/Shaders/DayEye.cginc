// How much the picture is brightened for a mean brightness. The lamps ask too, so that they never burn out
#ifndef DAY_EYE
#define DAY_EYE
// The eye makes up for part of the dark, not all: night stays night
float DayExposure(float mean) { return clamp(0.19 * pow(max(mean, 0.0005), -0.75), 0.15, 30.0); }
#endif
