using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Lab4_Sender
{
    public partial class Form1 : Form
    {
        // Shared MMF name and a named EventWaitHandle so Receiver gets notified
        private const string MmfName = "Lab4_Chat_MMF";
        private const string EventName = "Lab4_Chat_Event";
        private const int BufferSize = 1024;

        private MemoryMappedFile _mmf = null!;
        private EventWaitHandle _event = null!;

        private TextBox _inputBox = null!;
        private Button _sendBtn = null!;
        private ListBox _log = null!;

        public Form1()
        {
            Text = "Чат – Відправник";
            Size = new System.Drawing.Size(500, 400);

            // Create the shared MMF (persists as long as this process is alive)
            _mmf = MemoryMappedFile.CreateOrOpen(MmfName, BufferSize);
            _event = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);

            BuildUI();
        }

        private void BuildUI()
        {
            _log = new ListBox { Dock = DockStyle.Fill };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 40 };

            _inputBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new System.Drawing.Font("Consolas", 11)
            };
            _inputBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) Send(); };

            _sendBtn = new Button
            {
                Text = "Надіслати",
                Dock = DockStyle.Right,
                Width = 100
            };
            _sendBtn.Click += (s, e) => Send();

            bottom.Controls.Add(_inputBox);
            bottom.Controls.Add(_sendBtn);

            Controls.Add(_log);
            Controls.Add(bottom);
        }

        private void Send()
        {
            string msg = _inputBox.Text.Trim();
            if (string.IsNullOrEmpty(msg)) return;

            // Write message into MMF
            using (var accessor = _mmf.CreateViewAccessor(0, BufferSize))
            {
                byte[] bytes = Encoding.Unicode.GetBytes(msg);
                // First 4 bytes = length, then data
                accessor.Write(0, bytes.Length);
                accessor.WriteArray(4, bytes, 0, bytes.Length);
            }

            // Signal the receiver
            _event.Set();

            _log.Items.Add($"[Ви]: {msg}");
            _inputBox.Clear();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _event?.Dispose();
            _mmf?.Dispose();
            base.OnFormClosing(e);
        }
    }
}