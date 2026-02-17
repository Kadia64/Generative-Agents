using System;
using System.Collections.Generic;

namespace OpenWorld {
    /// <summary>
    /// Thread-safe debug log buffer. Replaces Console.WriteLine for debug output.
    /// Messages are drained into StateMessage.debug_log and sent to the Python GUI.
    /// </summary>
    public static class ServerLog {
        private static readonly Queue<string> _messages = new Queue<string>();
        private static readonly object _lock = new object();
        private const int MaxMessages = 500;

        public static void Log(string message) {
            lock (_lock) {
                _messages.Enqueue($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
                while (_messages.Count > MaxMessages) {
                    _messages.Dequeue();
                }
            }
        }

        /// <summary>
        /// Returns all buffered messages and clears the buffer.
        /// Called once per state send so messages are delivered to the GUI.
        /// </summary>
        public static List<string> Drain() {
            lock (_lock) {
                var result = new List<string>(_messages);
                _messages.Clear();
                return result;
            }
        }
    }
}
