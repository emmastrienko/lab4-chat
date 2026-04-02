using System;
using System.IO.MemoryMappedFiles;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Lab4_Receiver
{
    public partial class Form1 : Form
    {
        private const string MmfName = "Lab4_Chat_MMF";
        private const string EventName = "Lab4_Chat_Event";
        private const int BufferSize = 1024;

        private EventWaitHandle _event = null!;
        private Thread _listenerThread = null!;
        private volatile bool _running = true;

        private ListBox _log = null!;

        public Form1()
        {
            Text = "Чат – Отримувач";
            Size = new System.Drawing.Size(500, 400);

            BuildUI();
            StartListener();
        }

        private void BuildUI()
        {
            var label = new Label
            {
                Text = "Отримані повідомлення:",
                Dock = DockStyle.Top,
                Height = 24,
                Font = new System.Drawing.Font("Consolas", 10)
            };

            _log = new ListBox
            {
                Dock = DockStyle.Fill,
                Font = new System.Drawing.Font("Consolas", 11)
            };

            Controls.Add(_log);
            Controls.Add(label);
        }

        private void StartListener()
        {
            // Create or open the event (won't crash if Sender isn't running)
            _event = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);

            _listenerThread = new Thread(() =>
            {
                while (_running)
                {
                    if (!_event.WaitOne(500)) continue;
                    if (!_running) break;

                    string msg = ReadMessage();
                    if (!string.IsNullOrEmpty(msg))
                    {
                        Invoke(() => _log.Items.Add($"[Відправник]: {msg}"));
                    }
                }
            })
            { IsBackground = true };

            _listenerThread.Start();
        }

        private string ReadMessage()
        {
            try
            {
                // Create or open the MMF
                using var mmf = MemoryMappedFile.CreateOrOpen(MmfName, BufferSize);
                using var accessor = mmf.CreateViewAccessor(0, BufferSize);

                int length = accessor.ReadInt32(0);
                if (length <= 0 || length > BufferSize - 4) return string.Empty;

                byte[] bytes = new byte[length];
                accessor.ReadArray(4, bytes, 0, length);
                return Encoding.Unicode.GetString(bytes);
            }
            catch
            {
                return string.Empty;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _running = false;
            _event?.Dispose();
            base.OnFormClosing(e);
        }
    }
}