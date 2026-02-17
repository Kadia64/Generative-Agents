using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace OpenWorld {
    public class TcpServer {
        private TcpListener _listener;
        private TcpClient _client;
        private NetworkStream _stream;
        private StreamReader _reader;
        private StreamWriter _writer;
        private Thread _listenerThread;
        private Thread _receiveThread;
        private volatile bool _running;
        private readonly ConcurrentQueue<string> _incomingMessages;
        private readonly object _clientLock = new object();

        public bool IsClientConnected {
            get {
                lock (_clientLock) {
                    return _client != null && _client.Connected;
                }
            }
        }

        public TcpServer() {
            _incomingMessages = new ConcurrentQueue<string>();
        }

        public void Start(int port) {
            _running = true;
            _listener = new TcpListener(IPAddress.Loopback, port);
            _listener.Start();
            ServerLog.Log($"[TcpServer] Listening on 127.0.0.1:{port}");

            _listenerThread = new Thread(ListenForClients);
            _listenerThread.IsBackground = true;
            _listenerThread.Start();
        }

        public void Stop() {
            _running = false;

            lock (_clientLock) {
                _reader?.Close();
                _writer?.Close();
                _stream?.Close();
                _client?.Close();
                _client = null;
            }

            _listener?.Stop();
            ServerLog.Log("[TcpServer] Server stopped");
        }

        private void ListenForClients() {
            while (_running) {
                try {
                    var client = _listener.AcceptTcpClient();

                    lock (_clientLock) {
                        // Close existing client if any
                        _reader?.Close();
                        _writer?.Close();
                        _stream?.Close();
                        _client?.Close();

                        _client = client;
                        _stream = _client.GetStream();
                        _reader = new StreamReader(_stream, Encoding.UTF8);
                        _writer = new StreamWriter(_stream, new UTF8Encoding(false)) { AutoFlush = true };
                    }

                    Globals.ClientConnected = true;

                    // Start receiving messages from this client
                    _receiveThread = new Thread(ReceiveMessages);
                    _receiveThread.IsBackground = true;
                    _receiveThread.Start();

                    // Wait for receive thread to finish (client disconnected)
                    _receiveThread.Join();

                    Globals.ClientConnected = false;
                }
                catch (SocketException) {
                    // Server stopped
                    break;
                }
                catch (Exception) {
                    // Error accepting client, continue listening
                }
            }
        }

        private void ReceiveMessages() {
            // Get a local reference to the reader (so we don't hold lock during blocking read)
            StreamReader reader;
            lock (_clientLock) {
                reader = _reader;
            }

            if (reader == null) return;

            while (_running) {
                try {
                    // Read WITHOUT holding the lock - this is a blocking call
                    string line = reader.ReadLine();

                    if (line == null) {
                        // Client disconnected
                        break;
                    }

                    if (!string.IsNullOrWhiteSpace(line)) {
                        _incomingMessages.Enqueue(line);
                    }
                }
                catch (IOException) {
                    // Connection closed
                    break;
                }
                catch (Exception) {
                    // Receive error
                    break;
                }
            }

            lock (_clientLock) {
                _reader?.Close();
                _writer?.Close();
                _stream?.Close();
                _client?.Close();
                _client = null;
            }
        }

        public string ReceiveMessage() {
            if (_incomingMessages.TryDequeue(out string message)) {
                return message;
            }
            return null;
        }

        public void SendMessage(string json) {
            lock (_clientLock) {
                if (_writer != null && _client != null && _client.Connected) {
                    try {
                        _writer.WriteLine(json);
                    }
                    catch (Exception) {
                        // Connection lost - will be handled by receive thread
                    }
                }
            }
        }
    }
}
