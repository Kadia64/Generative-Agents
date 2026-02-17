using System;
using System.Diagnostics;

namespace OpenWorld {
    /// <summary>
    /// Tracks in-game world time. Starts at a configurable hour and advances
    /// at a configurable rate relative to real time.
    ///
    /// Default: 1 real second = 1 game minute. A full day takes 24 real minutes.
    /// </summary>
    public class WorldTime {
        private readonly Stopwatch _stopwatch;
        private readonly double _gameMinutesPerRealSecond;
        private readonly double _startMinutes; // starting time in minutes since midnight

        public WorldTime(int startHour = 5, int startMinute = 0, double gameMinutesPerRealSecond = 1.0) {
            _startMinutes = startHour * 60 + startMinute;
            _gameMinutesPerRealSecond = gameMinutesPerRealSecond;
            _stopwatch = Stopwatch.StartNew();
        }

        /// <summary>Total game minutes since midnight (wraps at 1440).</summary>
        public double TotalMinutes {
            get {
                double elapsed = _stopwatch.Elapsed.TotalSeconds * _gameMinutesPerRealSecond;
                return (_startMinutes + elapsed) % 1440.0;
            }
        }

        public int Hour => (int)(TotalMinutes / 60) % 24;
        public int Minute => (int)(TotalMinutes % 60);
        public int Day => (int)((_startMinutes + _stopwatch.Elapsed.TotalSeconds * _gameMinutesPerRealSecond) / 1440) + 1;

        /// <summary>Formatted time string like "05:00" (24-hour format).</summary>
        public string TimeString => $"{Hour:D2}:{Minute:D2}";

        /// <summary>Formatted time string like "5:00 AM" or "4:00 PM" (12-hour format).</summary>
        public string TimeString12Hr {
            get {
                int hour12 = Hour % 12;
                if (hour12 == 0) hour12 = 12;
                string ampm = Hour >= 12 ? "PM" : "AM";
                return $"{hour12}:{Minute:D2} {ampm}";
            }
        }

        /// <summary>Formatted with day, like "Day 1 - 05:00".</summary>
        public string FullTimeString => $"Day {Day} - {TimeString}";

        /// <summary>Formatted with day in 12-hour format, like "Day 1 - 5:00 AM".</summary>
        public string FullTimeString12Hr => $"Day {Day} - {TimeString12Hr}";

        /// <summary>Period of day: "morning", "afternoon", "evening", "night".</summary>
        public string Period {
            get {
                int h = Hour;
                if (h >= 5 && h < 12) return "morning";
                if (h >= 12 && h < 17) return "afternoon";
                if (h >= 17 && h < 21) return "evening";
                return "night";
            }
        }
    }
}
