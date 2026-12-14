using System;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Net.Sockets;
using System.Text;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using Microsoft.Data.Sqlite;
using System.IO;
using System.Collections.Generic;
using System.Linq;
namespace COFCO
{
    public partial class Form1 : Form
    {
        public string option = "主界面",currentOption =  "";
        public Dictionary<string, TcpClient> sock = [];
        public Dictionary<int, Socket> clientSockets = [];
        public string host = string.Empty;
        public int port = 0, time = 0, err = 0, SCREEN_WIDTH, SCREEN_HEIGHT,nowErr = 0;
        public Dictionary<int, Socket> ip = [];
        public List<List<List<byte>>> datas = [];
        public Socket? serverSocket;
        public SqliteConnection? sqliteConn;
        public SqliteCommand? sqliteCmd;
        public Dictionary<string, Socket> clients = [];
        public List<(DateTime Time, int HeartBeat)> phb = [];
        public Color primary_color = ColorTranslator.FromHtml("#4bd9d9"),
        secondary_color = ColorTranslator.FromHtml("#68d3d3"),
        accent_color = ColorTranslator.FromHtml("#e0f0f0"),
        text_color = ColorTranslator.FromHtml("#333333");
        public Image? logoImage;
        public Panel? mainContentPanel;
        public List<Button> menuButtons = [];
        public Dictionary<string, Label> system0_labels = [], system1_labels = [], system2_labels = [], system3_labels = [], system4_labels = [];
        public Label? lblHeartbeat, lblStatus, lblAngle, lblWheelStopper, lblOilTemp, lblLiquidLevel;
        public class ConfigModel
        {
            public required ReceiveModel Receive { get; set; }
        }
        public class ReceiveModel
        {
            public required string Host { get; set; }
            public int Port { get; set; }
        }
        public Form1()
        {
            InitializeComponent(); 
            KeyPreview = true;
            KeyDown += Form1_KeyDown;
            ForceFullScreen();
            (SCREEN_WIDTH, SCREEN_HEIGHT) = Get_screen_width_and_height();
            Icon = new Icon("logo.ico");
            Text = "平房仓高效环保进出仓集中管控系统";
            Size = new Size(SCREEN_WIDTH, SCREEN_HEIGHT);
            StartPosition = FormStartPosition.Manual;
            Location = new Point(0, 0);
            BackColor = ColorTranslator.FromHtml("#f0f0f0");
            string configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.yaml");
            CreateHeader();
            CreateMainContainer();
            using (var reader = new StreamReader(configFilePath, Encoding.UTF8))
            {
                string yamlContent = reader.ReadToEnd();
                reader.BaseStream.Position = 0;
                reader.DiscardBufferedData();
                var deserializer = new DeserializerBuilder()
                    .WithNamingConvention(CamelCaseNamingConvention.Instance)
                    .IgnoreUnmatchedProperties()
                    .Build();
                ConfigModel config = deserializer.Deserialize<ConfigModel>(reader);
                host = config?.Receive?.Host ?? "127.0.0.1";
                port = config?.Receive?.Port ?? 25565;
            }
            datas = [.. Enumerable.Range(0, 5).Select(i => new List<List<byte>> { new(Enumerable.Repeat((byte)0, i == 3 ? 23 : 9)) })];
            Get();
            Thread sqlThread = new(SQ)
            {
                IsBackground = true
            };
            sqlThread.Start();
            Thread acceptThread = new(AcceptClients)
            {
                IsBackground = true
            };
            acceptThread.Start();
            MessageBox.Show($"程序启动成功！\r\n屏幕分辨率：{SCREEN_WIDTH}×{SCREEN_HEIGHT}\r\n服务端监听：{host}:{port}", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        public void Form1_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Application.Exit();
            }
        }
        private static void ForceFullScreen()
        {
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            Bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
            TopMost = true;
            MaximizeBox = false;
            MinimizeBox = false;
        }
        public void CreateMainContainer()
        {
            SplitContainer mainSplit = new()
            {
                Orientation = Orientation.Vertical,
                SplitterWidth = SCREEN_WIDTH / 2000,
                BorderStyle = BorderStyle.FixedSingle,
                Dock = DockStyle.Fill,
            };
            Controls.Add(mainSplit);
            Panel contentPanel = new()
            {
                BackColor = Color.White,
                Dock = DockStyle.Fill,
                MinimumSize = new Size(SCREEN_WIDTH / 2, 0)
            };
            mainSplit.Panel1.Controls.Add(contentPanel);
            mainSplit.Panel1MinSize = (int)(SCREEN_WIDTH / 1.5);
            mainContentPanel = contentPanel;
            Panel menuPanel = new()
            {
                BackColor = secondary_color,
                Width = (int)(SCREEN_WIDTH / 1.5),
                Height = SCREEN_HEIGHT * 9 / 10,
                AutoSize = false,
                Dock = DockStyle.Bottom,
                MinimumSize = new Size(SCREEN_WIDTH / 5, 50)
            };
            mainSplit.Panel2.Controls.Add(menuPanel);
            CreateMenu(menuPanel);
            mainSplit.Panel2MinSize = SCREEN_WIDTH / 5;
            mainSplit.FixedPanel = FixedPanel.Panel2;
            ShowMainInterface();
        }
        public void CreateHeader()
        {
            Panel headerPanel = new Panel();
            headerPanel.BackColor = primary_color;
            headerPanel.Height = SCREEN_HEIGHT / 10;                   
            headerPanel.Dock = DockStyle.Top;         
            headerPanel.Padding = new Padding(0, 0, 0, 0);
            headerPanel.AutoSize = false;              
            Controls.Add(headerPanel);
            if (File.Exists("logo.png"))
            {
                logoImage = Image.FromFile("logo.png");
                int newLogoWidth = SCREEN_WIDTH / 7;
                int newLogoHeight = SCREEN_HEIGHT / 10;
                logoImage = new Bitmap(logoImage, new Size(newLogoWidth, newLogoHeight));
            }
            PictureBox logoPic = new PictureBox();
            logoPic.Image = logoImage;
            logoPic.BackColor = primary_color;
            logoPic.SizeMode = PictureBoxSizeMode.StretchImage;
            logoPic.Margin = new Padding(20, 20, 20, 20);
            logoPic.AutoSize = true;
            headerPanel.Controls.Add(logoPic);
            Label titleLabel = new Label();
            titleLabel.Text = "平房仓高效环保进出仓集中管控系统";
            float fontSize = (float)SCREEN_WIDTH / 50;
            titleLabel.Font = new Font("微软雅黑", fontSize, FontStyle.Regular);
            titleLabel.ForeColor = Color.Black;
            titleLabel.BackColor = this.primary_color; 
            titleLabel.TextAlign = ContentAlignment.MiddleLeft;
            titleLabel.Margin = new Padding(20, 20, 20, 20);
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(SCREEN_WIDTH / 6, 0);
            headerPanel.Controls.Add(titleLabel);
        }
        public void CreateMenu(Panel menuPanel)
        {
            Label menuTitle = new()
            {
                Text = "系统菜单",
                Font = new Font("微软雅黑", (float)SCREEN_WIDTH / 100, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = secondary_color,
                //BackColor = ColorTranslator.FromHtml("#a0d0d0"),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                Height = SCREEN_HEIGHT / 10
            };
            menuPanel.Controls.Add(menuTitle);
            var menuOptions = new List<Tuple<string, string>>()
            {
                new("主界面", "📊"),
                new("翻板卸车系统", "🚚"),
                new("吸粮机", "🌾"),
                new("高效清理中心", "🧹"),
                new("带式输送机", "📦"),
                new("布料装仓机", "🏭"),
                new("数据查询统计", "📈")
            };
            menuButtons.Clear();
            for (int i = 0 ; i < menuOptions.Count; i++)
            {
                var item = menuOptions[i];
                string option = item.Item1;
                string icon = item.Item2;
                Panel btnFrame = new()
                {
                    BackColor = secondary_color,
                    Dock = DockStyle.Bottom,
                    Height = (int)(SCREEN_HEIGHT / 9),
                    Padding = new Padding(0, SCREEN_HEIGHT / 400, 0, SCREEN_HEIGHT / 400) 
                };
                menuPanel.Controls.Add(btnFrame);
                Button menuBtn = new()
                {
                    Text = $"{icon} {option}",
                    Font = new Font("微软雅黑", (float)(SCREEN_WIDTH / 100), FontStyle.Regular),
                    BackColor = accent_color,
                    ForeColor = text_color,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill,
                };
                menuBtn.FlatAppearance.BorderSize = 0;
                menuBtn.Click += (sender, e) =>     MenuClick(option);
                if (i == 0)
                {
                    menuBtn.BackColor = ColorTranslator.FromHtml("#a0d0d0");
                }
                btnFrame.Controls.Add(menuBtn);
                menuButtons.Add(menuBtn);
            }
        }
        public void MenuClick(string option)
        {
            currentOption = option;
            foreach (Button btn in menuButtons)
            {
                btn.BackColor = accent_color;
            }
            string[] options =
            [
                "主界面", 
                "翻板卸车系统", 
                "吸粮机", 
                "高效清理中心", 
                "带式输送机", 
                "布料装仓机", 
                "数据查询统计"
            ];
            int currentBtnIndex = Array.IndexOf(options, option);
            if (currentBtnIndex >= 0 && currentBtnIndex < menuButtons.Count)
            {
                menuButtons[currentBtnIndex].BackColor = ColorTranslator.FromHtml("#a0d0d0");
            }
            ChangeMenu(option);
        }
        public void ChangeMenu(string option)
        {
            if (mainContentPanel == null) return;
            foreach (Control ctrl in mainContentPanel.Controls)
            {
                ctrl.Dispose();
            }
            mainContentPanel.Controls.Clear();
            switch (option)
            {
                case "主界面":
                    ShowMainInterface();
                    break;
                case "翻板卸车系统":
                    ShowSystem0(option);
                    break;
                case "吸粮机":
                    ShowSystem1(option);
                    break;
                case "高效清理中心":
                    ShowSystem2(option);
                    break;
                case "带式输送机":
                    ShowSystem3(option);
                    break;
                case "布料装仓机":
                    ShowSystem4(option);
                    break;
                case "数据查询统计":
                    ShowTodo(option);
                    break;
            }
        }
        public void ShowMainInterface()
        {
            if (mainContentPanel == null) return;
            mainContentPanel.Controls.Clear();
            Panel canvasPanel = new()
            {
                //BackColor = Color.Beige,  
                BackColor = Color.White,       
                BorderStyle = BorderStyle.None,  
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT * 9 / 10,
                //Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,        
                AutoScroll = true,
                Padding = new Padding(0, 0, 0, 0),
                // Location = new Point(0, SCREEN_HEIGHT / 10),
                // Size = new Size(SCREEN_WIDTH, SCREEN_HEIGHT * 9 /10)
            };
            mainContentPanel.Controls.Add(canvasPanel);
            VScrollBar vScrollBar = new()
            {
                Dock = DockStyle.Right,
                Location = new Point(0, SCREEN_HEIGHT / 10),
                Width = SCREEN_WIDTH / 80,
                Minimum = 0
            };
            canvasPanel.Controls.Add(vScrollBar);   
            Panel scrollablePanel = new()
            {
                BackColor = Color.White,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowOnly,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Width = canvasPanel.Width - vScrollBar.Width
            };
            canvasPanel.Controls.Add(scrollablePanel);
            vScrollBar.ValueChanged += (sender, e) =>
            {
                scrollablePanel.Top = -vScrollBar.Value;
            };
            scrollablePanel.SizeChanged += (sender, e) =>
            {
                vScrollBar.Maximum = Math.Max(0, Math.Max(SCREEN_HEIGHT, scrollablePanel.Height - canvasPanel.ClientSize.Height));
                vScrollBar.LargeChange = canvasPanel.ClientSize.Height;
                vScrollBar.SmallChange = SCREEN_HEIGHT / 100;
            };
            canvasPanel.MouseWheel += (sender, e) =>
            {
                int scrollValue = -e.Delta * vScrollBar.SmallChange / 120;
                vScrollBar.Value = Math.Clamp(vScrollBar.Value + scrollValue, 0, vScrollBar.Maximum);
            };
            Label tipLabel = new()
            {
                Text = "点击右侧菜单选项，在此区域显示对应页面内容",
                Font = new Font("微软雅黑", (float)SCREEN_WIDTH / 150),
                ForeColor = ColorTranslator.FromHtml("#666666"),
                BackColor = Color.White,
                Dock = DockStyle.Top,
                AutoSize = true
            };
            scrollablePanel.Controls.Add(tipLabel);
            Label titleLabel = new()
            {
                Text = "平房仓高效环保进出仓集中管控系统",
                Font = new Font("微软雅黑", (float)SCREEN_WIDTH / 100, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = Color.White,
                Dock = DockStyle.Top,
                AutoSize = true,
                Width = scrollablePanel.Width

            };
            scrollablePanel.Controls.Add(titleLabel);
        }
        public void SendBytes(int id, byte[] data)
        {
            string dataHex = BitConverter.ToString(data).Replace("-", " ");
            if (!ip.TryGetValue(id, out Socket? clientSocket))
            {
                MessageBox.Show($"无法找到客户端{id}");
                return;
            }
            try
            {
                SendAll(clientSocket, data);
            }
            catch (Exception ex)
            {
                MessageBox.Show("发送数据错误！");
                MessageBox.Show(ex.ToString());
            }
        }
        public static void SendAll(Socket socket, byte[] data)
        {
            int totalSent = 0, remaining = data.Length;
            while (totalSent < data.Length)
            {
                int sent = socket.Send(data, totalSent, remaining, SocketFlags.None);
                if (sent == 0)
                {
                    throw new SocketException((int)SocketError.ConnectionReset);
                }
                totalSent += sent;
                remaining -= sent;
            }
        }
        public void ShowSystem0(string option)
        {
            if (mainContentPanel == null) return;
            mainContentPanel.Controls.Clear();
            Panel canvasPanel = new()
            {
                //BackColor = Color.Beige,  
                BackColor = Color.White,       
                BorderStyle = BorderStyle.None,  
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT * 9 / 10,
                //Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,        
                AutoScroll = true,
                Padding = new Padding(0, 0, 0, 0),
                // Location = new Point(0, SCREEN_HEIGHT / 10),
                // Size = new Size(SCREEN_WIDTH, SCREEN_HEIGHT * 9 /10)
            };
            mainContentPanel.Controls.Add(canvasPanel);
            VScrollBar vScrollBar = new()
            {
                Dock = DockStyle.Right,
                Location = new Point(0, SCREEN_HEIGHT / 10),
                Width = SCREEN_WIDTH / 80,
                Minimum = 0
            };
            canvasPanel.Controls.Add(vScrollBar);   
            Panel scrollablePanel = new()
            {
                BackColor = Color.White,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowOnly,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Width = canvasPanel.Width - vScrollBar.Width
            };
            canvasPanel.Controls.Add(scrollablePanel);
            vScrollBar.ValueChanged += (sender, e) =>
            {
                scrollablePanel.Top = -vScrollBar.Value;
            };
            scrollablePanel.SizeChanged += (sender, e) =>
            {
                vScrollBar.Maximum = Math.Max(0, Math.Max(SCREEN_HEIGHT, scrollablePanel.Height - canvasPanel.ClientSize.Height));
                vScrollBar.LargeChange = canvasPanel.ClientSize.Height;
                vScrollBar.SmallChange = SCREEN_HEIGHT / 100;
            };
            canvasPanel.MouseWheel += (sender, e) =>
            {
                int scrollValue = -e.Delta * vScrollBar.SmallChange / 120;
                vScrollBar.Value = Math.Clamp(vScrollBar.Value + scrollValue, 0, vScrollBar.Maximum);
            };
            Label titleLabel = new()
            {
                Text = option,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 100, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = Color.White,
                Padding = new Padding(0, 20, 0, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(titleLabel);
            system0_labels.Clear();
            string heartbeatText = "心跳: --";
            if (datas.Count > 0 && datas[0].Count > 0 && datas[0][datas[0].Count - 1].Count > 1)
            {
                heartbeatText = $"心跳: {datas[0][^1][1]}";
            }
            Label heartbeatLabel = new()
            {
                Text = heartbeatText,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(heartbeatLabel);
            system0_labels["heartbeat"] = heartbeatLabel;
            string statusTmp = "";
            if (datas.Count > 0 && datas[0].Count > 0 && datas[0][datas[0].Count - 1].Count > 2)
            {
                int statusCode = datas[0][^1][2];
                string[] statusTexts = ["运行 ", "停机 ", "上升 ", "下降 ", "人工 ", "自动 "];
                for (int i = 0; i < 6; i++)
                {
                    if ((statusCode >> i & 1) == 1)
                    {
                        statusTmp += statusTexts[i];
                    }
                }
            }
            statusTmp = string.IsNullOrEmpty(statusTmp) ? "未知状态" : statusTmp;
            Label statusLabel = new()
            {
                Text = $"运行状态: {statusTmp}",
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(statusLabel);
            system0_labels["status"] = statusLabel;
            string angleText = "角度: --";
            if (datas.Count > 0 && datas[0].Count > 0 && datas[0][datas[0].Count - 1].Count > 3)
            {
                angleText = $"角度: {datas[0][^1][3]}";
            }
            Label label3 = new()
            {
                Text = angleText,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(label3);
            system0_labels["3"] = label3;
            string wheelText = "挡轮器: --";
            if (datas.Count > 0 && datas[0].Count > 0 && datas[0][datas[0].Count - 1].Count > 4)
            {
                wheelText = $"挡轮器: {datas[0][^1][4]}";
            }
            Label label4 = new()
            {
                Text = wheelText,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(label4);
            system0_labels["4"] = label4;
            string oilTempText = "油温: --";
            if (datas.Count > 0 && datas[0].Count > 0 && datas[0][datas[0].Count - 1].Count > 5)
            {
                oilTempText = $"油温: {datas[0][^1][5]}";
            }
            Label label5 = new()
            {
                Text = oilTempText,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(label5);
            system0_labels["5"] = label5;
            string liquidText = "液位: --";
            if (datas.Count > 0 && datas[0].Count > 0 && datas[0][datas[0].Count - 1].Count > 6)
            {
                liquidText = $"液位: {datas[0][^1][6]}";
            }
            Label label6 = new()
            {
                Text = liquidText,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(label6);
            Panel btnPanel = new()
            {
                BackColor = Color.White,
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT / 8,
                Padding = new Padding(5, 10, 5, 10)
            };
            scrollablePanel.Controls.Add(btnPanel);
            system0_labels["6"] = label6;
            string[] btnNames = ["启动", "停止", "自动", "遥控"];
            byte[] btnVals = [0x01, 0x02, 0x05, 0x09];
            for (int i = 3; i >= 0; i--)
            {
                Button btn = new()
                {
                    Text = btnNames[i],
                    Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                    AutoSize = true,
                    BackColor = ColorTranslator.FromHtml("#2a7a7a"),
                    ForeColor = Color.White,
                    Padding = new Padding(SCREEN_WIDTH / 40, SCREEN_WIDTH / 80, SCREEN_WIDTH / 40, SCREEN_WIDTH / 80),
                    FlatStyle = FlatStyle.Flat,
                    Dock = DockStyle.Left,
                    Width = SCREEN_WIDTH / 8,
                    Margin = new Padding(5)
                };
                byte val = btnVals[i];
                btn.Click += (sender, e) =>
                {
                    byte[] sendData = new byte[8];
                    sendData[0] = val;
                    SendBytes(0, sendData);
                };
                btnPanel.Controls.Add(btn);
            }
        }
        public void ShowSystem1(string option)
        {
            if (mainContentPanel == null) return;
            mainContentPanel.Controls.Clear();
            Panel canvasPanel = new()
            {
                //BackColor = Color.Beige,  
                BackColor = Color.White,       
                BorderStyle = BorderStyle.None,  
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT * 9 / 10,
                //Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,        
                AutoScroll = true,
                Padding = new Padding(0, 0, 0, 0),
                // Location = new Point(0, SCREEN_HEIGHT / 10),
                // Size = new Size(SCREEN_WIDTH, SCREEN_HEIGHT * 9 /10)
            };
            mainContentPanel.Controls.Add(canvasPanel);
            VScrollBar vScrollBar = new()
            {
                Dock = DockStyle.Right,
                Location = new Point(0, SCREEN_HEIGHT / 10),
                Width = SCREEN_WIDTH / 80,
                Minimum = 0
            };
            canvasPanel.Controls.Add(vScrollBar);   
            Panel scrollablePanel = new()
            {
                BackColor = Color.White,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowOnly,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Width = canvasPanel.Width - vScrollBar.Width
            };
            canvasPanel.Controls.Add(scrollablePanel);
            vScrollBar.ValueChanged += (sender, e) =>
            {
                scrollablePanel.Top = -vScrollBar.Value;
            };
            scrollablePanel.SizeChanged += (sender, e) =>
            {
                vScrollBar.Maximum = Math.Max(0, Math.Max(SCREEN_HEIGHT, scrollablePanel.Height - canvasPanel.ClientSize.Height));
                vScrollBar.LargeChange = canvasPanel.ClientSize.Height;
                vScrollBar.SmallChange = SCREEN_HEIGHT / 100;
            };
            canvasPanel.MouseWheel += (sender, e) =>
            {
                int scrollValue = -e.Delta * vScrollBar.SmallChange / 120;
                vScrollBar.Value = Math.Clamp(vScrollBar.Value + scrollValue, 0, vScrollBar.Maximum);
            };
            Label titleLabel = new()
            {
                Text = option,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 100, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = Color.White,
                Padding = new Padding(0, 20, 0, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(titleLabel);
            system1_labels.Clear();
            string heartbeatText = "心跳: --";
            if (datas.Count > 1 && datas[1].Count > 0 && datas[1][^1].Count > 1)
            {
                heartbeatText = $"心跳: {datas[1][^1][1]}";
            }
            Label heartbeatLabel = new()
            {
                Text = heartbeatText,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(heartbeatLabel);
            system1_labels["heartbeat"] = heartbeatLabel;
            string statusTmp = "";
            if (datas.Count > 1 && datas[1].Count > 0 && datas[1][^1].Count > 2)
            {
                int statusCode = datas[1][^1][2];
                string[] statusTexts = { "运行 ", "停机 ", "自动 ", "遥控 " };
                for (int i = 0; i < 4; i++)
                {
                    if ((statusCode >> i & 1) == 1) statusTmp += statusTexts[i];
                }
            }
            statusTmp = string.IsNullOrEmpty(statusTmp) ? "未知状态" : statusTmp;
            Label statusLabel = new()
            {
                Text = $"运行状态: {statusTmp}",
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(statusLabel);
            system1_labels["status"] = statusLabel;
            string pressureText = "压力: --";
            if (datas.Count > 1 && datas[1].Count > 0 && datas[1][^1].Count > 3)
            {
                pressureText = $"压力: {datas[1][^1][3]}";
            }
            Label pressureLabel = new()
            {
                Text = pressureText,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(pressureLabel);
            system1_labels["pressure"] = pressureLabel;
            Label motor_rf = new() 
            { 
                Text = $"右前电机温度: {(datas[1].Count > 0 && datas[1][^1].Count > 4 ? datas[1][^1][4] : "--")}", 
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150), 
                ForeColor = text_color, BackColor = Color.White, 
                Padding = new Padding(0, 10, 0, 10), 
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, 
                AutoSize = true, 
                Dock = DockStyle.Bottom 
            };
            scrollablePanel.Controls.Add(motor_rf);
            system1_labels["motor_rf"] = motor_rf;
            Label motor_lf = new() 
            { 
                Text = $"左前电机温度: {(datas[1].Count > 0 && datas[1][^1].Count > 5 ? datas[1][^1][5] : "--")}", 
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150), 
                ForeColor = text_color, BackColor = Color.White, 
                Padding = new Padding(0, 10, 0, 10), 
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, 
                AutoSize = true, 
                Dock = DockStyle.Bottom 
            };
            scrollablePanel.Controls.Add(motor_lf);
            system1_labels["motor_lf"] = motor_lf;
            Label motor_lr = new() 
            { 
                Text = $"左后电机温度: {(datas[1].Count > 0 && datas[1][^1].Count > 6 ? datas[1][^1][6] : "--")}", 
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150), 
                ForeColor = text_color, BackColor = Color.White, 
                Padding = new Padding(0, 10, 0, 10), 
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, 
                AutoSize = true, 
                Dock = DockStyle.Bottom 
            };
            scrollablePanel.Controls.Add(motor_lr);
            system1_labels["motor_lr"] = motor_lr;
            Label motor_rr = new() 
            { 
                Text = $"右后电机温度: {(datas[1].Count > 0 && datas[1][^1].Count > 7 ? datas[1][^1][7] : "--")}", 
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150), 
                ForeColor = text_color, BackColor = Color.White, 
                Padding = new Padding(0, 10, 0, 10), 
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, 
                AutoSize = true, 
                Dock = DockStyle.Bottom 
            };
            scrollablePanel.Controls.Add(motor_rr);
            system1_labels["motor_rr"] = motor_rr;
            Panel btnPanel = new()
            {
                BackColor = Color.White,
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT / 8,
                Padding = new Padding(5, 10, 5, 10)
            };
            scrollablePanel.Controls.Add(btnPanel);
            string[] btnNames = { "启动", "停止", "自动", "遥控" };
            byte[] btnVals = [0x01, 0x02, 0x05, 0x09];
            for (int i = 3; i >= 0; i--)
            {
                Button btn = new()
                {
                    Text = btnNames[i],
                    Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                    AutoSize = true,
                    BackColor = ColorTranslator.FromHtml("#2a7a7a"),
                    ForeColor = Color.White,
                    Padding = new Padding(SCREEN_WIDTH / 40, SCREEN_WIDTH / 80, SCREEN_WIDTH / 40, SCREEN_WIDTH / 80),
                    FlatStyle = FlatStyle.Flat,
                    Dock = DockStyle.Left,
                    Width = SCREEN_WIDTH / 8,
                    Margin = new Padding(5)
                };
                byte val = btnVals[i];
                btn.Click += (sender, e) =>
                {
                    byte[] sendData = new byte[8];
                    sendData[0] = val;
                    SendBytes(1, sendData); 
                };
                btnPanel.Controls.Add(btn);
            }
        }
        public void ShowSystem2(string option)
        {
            if (mainContentPanel == null) return;
            mainContentPanel.Controls.Clear();
            Panel canvasPanel = new()
            {
                //BackColor = Color.Beige,  
                BackColor = Color.White,       
                BorderStyle = BorderStyle.None,  
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT * 9 / 10,
                //Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,        
                AutoScroll = true,
                Padding = new Padding(0, 0, 0, 0),
                // Location = new Point(0, SCREEN_HEIGHT / 10),
                // Size = new Size(SCREEN_WIDTH, SCREEN_HEIGHT * 9 /10)
            };
            mainContentPanel.Controls.Add(canvasPanel);
            VScrollBar vScrollBar = new()
            {
                Dock = DockStyle.Right,
                Location = new Point(0, SCREEN_HEIGHT / 10),
                Width = SCREEN_WIDTH / 80,
                Minimum = 0
            };
            canvasPanel.Controls.Add(vScrollBar);   
            Panel scrollablePanel = new()
            {
                BackColor = Color.White,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowOnly,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Width = canvasPanel.Width - vScrollBar.Width
            };
            canvasPanel.Controls.Add(scrollablePanel);
            vScrollBar.ValueChanged += (sender, e) =>
            {
                scrollablePanel.Top = -vScrollBar.Value;
            };
            scrollablePanel.SizeChanged += (sender, e) =>
            {
                vScrollBar.Maximum = Math.Max(0, Math.Max(SCREEN_HEIGHT, scrollablePanel.Height - canvasPanel.ClientSize.Height));
                vScrollBar.LargeChange = canvasPanel.ClientSize.Height;
                vScrollBar.SmallChange = SCREEN_HEIGHT / 100;
            };
            canvasPanel.MouseWheel += (sender, e) =>
            {
                int scrollValue = -e.Delta * vScrollBar.SmallChange / 120;
                vScrollBar.Value = Math.Clamp(vScrollBar.Value + scrollValue, 0, vScrollBar.Maximum);
            };
            Label titleLabel = new()
            {
                Text = option,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 100, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = Color.White,
                Padding = new Padding(0, 20, 0, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(titleLabel);
            system2_labels.Clear();
            string heartbeatText = "心跳: --";
            if (datas.Count > 2 && datas[2].Count > 0 && datas[2][^1].Count > 1)
            {
                heartbeatText = $"心跳: {datas[2][^1][1]}";
            }
            Label heartbeatLabel = new()
            {
                Text = heartbeatText,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(heartbeatLabel);
            system2_labels["heartbeat"] = heartbeatLabel;
            string statusTmp = "";
            if (datas.Count > 2 && datas[2].Count > 0 && datas[2][^1].Count > 2)
            {
                int statusCode = datas[2][^1][2];
                string[] statusTexts = ["运行 ", "停机 "];
                for (int i = 0; i < 2; i++)
                {
                    if ((statusCode >> i & 1) == 1) statusTmp += statusTexts[i];
                }
            }
            statusTmp = string.IsNullOrEmpty(statusTmp) ? "未知状态" : statusTmp;
            Label statusLabel = new()
            {
                Text = $"运行状态: {statusTmp}",
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(statusLabel);
            system2_labels["status"] = statusLabel;
            Panel btnPanel = new()
            {
                BackColor = Color.White,
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT / 8,
                Padding = new Padding(5, 10, 5, 10)
            };
            scrollablePanel.Controls.Add(btnPanel);

            string[] btnNames = ["启动", "停止", "自动", "遥控"];
            byte[] btnVals = [0x01, 0x02, 0x05, 0x09];
            for (int i = 3; i >= 0; i--)
            {
                Button btn = new()
                {
                    Text = btnNames[i],
                    Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                    AutoSize = true,
                    BackColor = ColorTranslator.FromHtml("#2a7a7a"),
                    ForeColor = Color.White,
                    Padding = new Padding(SCREEN_WIDTH / 40, SCREEN_WIDTH / 80, SCREEN_WIDTH / 40, SCREEN_WIDTH / 80),
                    FlatStyle = FlatStyle.Flat,
                    Dock = DockStyle.Left,
                    Width = SCREEN_WIDTH / 8,
                    Margin = new Padding(5)
                };
                byte val = btnVals[i];
                btn.Click += (sender, e) =>
                {
                    byte[] sendData = new byte[8];
                    sendData[0] = val;
                    SendBytes(2, sendData);
                };
                btnPanel.Controls.Add(btn);
            }
        }
        public void ShowSystem3(string option)
        {
            if (mainContentPanel == null) return;
            mainContentPanel.Controls.Clear();
            Panel canvasPanel = new()
            {
                //BackColor = Color.Beige,  
                BackColor = Color.White,       
                BorderStyle = BorderStyle.None,  
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT * 9 / 10,
                //Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,        
                AutoScroll = true,
                Padding = new Padding(0, 0, 0, 0),
                // Location = new Point(0, SCREEN_HEIGHT / 10),
                // Size = new Size(SCREEN_WIDTH, SCREEN_HEIGHT * 9 /10)
            };
            mainContentPanel.Controls.Add(canvasPanel);
            VScrollBar vScrollBar = new()
            {
                Dock = DockStyle.Right,
                Location = new Point(0, SCREEN_HEIGHT / 10),
                Width = SCREEN_WIDTH / 80,
                Minimum = 0
            };
            canvasPanel.Controls.Add(vScrollBar);   
            Panel scrollablePanel = new()
            {
                BackColor = Color.White,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowOnly,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Width = canvasPanel.Width - vScrollBar.Width
            };
            canvasPanel.Controls.Add(scrollablePanel);
            vScrollBar.ValueChanged += (sender, e) =>
            {
                scrollablePanel.Top = -vScrollBar.Value;
            };
            scrollablePanel.SizeChanged += (sender, e) =>
            {
                vScrollBar.Maximum = Math.Max(0, Math.Max(SCREEN_HEIGHT, scrollablePanel.Height - canvasPanel.ClientSize.Height));
                vScrollBar.LargeChange = canvasPanel.ClientSize.Height;
                vScrollBar.SmallChange = SCREEN_HEIGHT / 100;
            };
            canvasPanel.MouseWheel += (sender, e) =>
            {
                int scrollValue = -e.Delta * vScrollBar.SmallChange / 120;
                vScrollBar.Value = Math.Clamp(vScrollBar.Value + scrollValue, 0, vScrollBar.Maximum);
            };
            Label titleLabel = new()
            {
                Text = option,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 100, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = Color.White,
                Padding = new Padding(0, 20, 0, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(titleLabel);
            system3_labels.Clear();
            string heartbeatText = "心跳: --";
            if (datas.Count > 3 && datas[3].Count > 0 && datas[3][^1].Count > 1)
            {
                heartbeatText = $"心跳: {datas[3][^1][1]}";
            }
            Label heartbeatLabel = new()
            {
                Text = heartbeatText,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(heartbeatLabel);
            system3_labels["heartbeat"] = heartbeatLabel;
            string statusTmp = "";
            if (datas.Count > 3 && datas[3].Count > 0 && datas[3][^1].Count > 2)
            {
                int statusCode = datas[3][^1][2];
                string[] statusTexts = ["运行 ", "停机 "];
                for (int i = 0; i < 2; i++)
                {
                    if ((statusCode >> i & 1) == 1) statusTmp += statusTexts[i];
                }
            }
            statusTmp = string.IsNullOrEmpty(statusTmp) ? "未知状态" : statusTmp;
            Label statusLabel = new()
            {
                Text = $"运行状态: {statusTmp}",
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(statusLabel);
            system3_labels["status"] = statusLabel;
            Label lbl5 = new() 
            { 
                Text = $"A秤实时重量:--", 
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150), 
                ForeColor = text_color, BackColor = Color.White, 
                Padding = new Padding(0, 10, 0, 10), 
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, 
                AutoSize = true,
                Dock = DockStyle.Bottom 
            };
            scrollablePanel.Controls.Add(lbl5);
            system3_labels["5"] = lbl5;
            Label lbl6 = new() 
            { 
                Text = $"B秤实时重量:--", 
                Font = new Font("Microsoft YaHei", 
                SCREEN_WIDTH / 150), 
                ForeColor = text_color, 
                BackColor = Color.White, 
                Padding = new Padding(0, 10, 0, 10), 
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, 
                AutoSize = true, 
                Dock = DockStyle.Bottom 
            };
            scrollablePanel.Controls.Add(lbl6);
            system3_labels["6"] = lbl6;
            Label lbl7 = new() 
            { 
                Text = $"累计重量:--", 
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150), 
                ForeColor = text_color, 
                BackColor = Color.White, 
                Padding = new Padding(0, 10, 0, 10), 
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, 
                AutoSize = true,
                Dock = DockStyle.Bottom 
            };
            scrollablePanel.Controls.Add(lbl7);
            system3_labels["7"] = lbl7;
            Panel btnPanel = new()
            {
                BackColor = Color.White,
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT / 8,
                Padding = new Padding(5, 10, 5, 10)
            };
            scrollablePanel.Controls.Add(btnPanel);
            string[] btnNames = ["启动", "停止", "自动", "遥控"];
            byte[] btnVals = [0x01, 0x02, 0x05, 0x09];
            for (int i = 3; i >= 0; i--)
            {
                Button btn = new()
                {
                    Text = btnNames[i],
                    Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                    AutoSize = true,
                    BackColor = ColorTranslator.FromHtml("#2a7a7a"),
                    ForeColor = Color.White,
                    Padding = new Padding(SCREEN_WIDTH / 40, SCREEN_WIDTH / 80, SCREEN_WIDTH / 40, SCREEN_WIDTH / 80),
                    FlatStyle = FlatStyle.Flat,
                    Dock = DockStyle.Left,
                    Width = SCREEN_WIDTH / 8,
                    Margin = new Padding(5)
                };
                byte val = btnVals[i];
                btn.Click += (sender, e) =>
                {
                    byte[] sendData = new byte[8];
                    sendData[0] = val;
                    SendBytes(3, sendData);
                };
                btnPanel.Controls.Add(btn);
            }
        }
        public void ShowSystem4(string option)
        {
            if (mainContentPanel == null) return;
            mainContentPanel.Controls.Clear();
            Panel canvasPanel = new()
            {
                //BackColor = Color.Beige,  
                BackColor = Color.White,       
                BorderStyle = BorderStyle.None,  
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT * 9 / 10,
                //Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,        
                AutoScroll = true,
                Padding = new Padding(0, 0, 0, 0),
                // Location = new Point(0, SCREEN_HEIGHT / 10),
                // Size = new Size(SCREEN_WIDTH, SCREEN_HEIGHT * 9 /10)
            };
            mainContentPanel.Controls.Add(canvasPanel);
            VScrollBar vScrollBar = new()
            {
                Dock = DockStyle.Right,
                Location = new Point(0, SCREEN_HEIGHT / 10),
                Width = SCREEN_WIDTH / 80,
                Minimum = 0
            };
            canvasPanel.Controls.Add(vScrollBar);   
            Panel scrollablePanel = new()
            {
                BackColor = Color.White,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowOnly,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Width = canvasPanel.Width - vScrollBar.Width
            };
            canvasPanel.Controls.Add(scrollablePanel);
            vScrollBar.ValueChanged += (sender, e) =>
            {
                scrollablePanel.Top = -vScrollBar.Value;
            };
            scrollablePanel.SizeChanged += (sender, e) =>
            {
                vScrollBar.Maximum = Math.Max(0, Math.Max(SCREEN_HEIGHT, scrollablePanel.Height - canvasPanel.ClientSize.Height));
                vScrollBar.LargeChange = canvasPanel.ClientSize.Height;
                vScrollBar.SmallChange = SCREEN_HEIGHT / 100;
            };
            canvasPanel.MouseWheel += (sender, e) =>
            {
                int scrollValue = -e.Delta * vScrollBar.SmallChange / 120;
                vScrollBar.Value = Math.Clamp(vScrollBar.Value + scrollValue, 0, vScrollBar.Maximum);
            };
            Label titleLabel = new()
            {
                Text = option,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 100, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = Color.White,
                Padding = new Padding(0, 20, 0, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(titleLabel);
            system4_labels.Clear();
            string heartbeatText = "心跳: --";
            if (datas.Count > 4 && datas[4].Count > 0 && datas[4][^1].Count > 1)
            {
                heartbeatText = $"心跳: {datas[4][^1][1]}";
            }
            Label heartbeatLabel = new()
            {
                Text = heartbeatText,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(heartbeatLabel);
            system4_labels["heartbeat"] = heartbeatLabel;
            string statusTmp = "";
            if (datas.Count > 4 && datas[4].Count > 0 && datas[4][^1].Count > 2)
            {
                int statusCode = datas[4][^1][2];
                string[] statusTexts = ["运行 ", "停机 ", "自动 ", "遥控 "];
                for (int i = 0; i < 4; i++)
                {
                    if ((statusCode >> i & 1) == 1) statusTmp += statusTexts[i];
                }
            }
            statusTmp = string.IsNullOrEmpty(statusTmp) ? "未知状态" : statusTmp;
            Label statusLabel = new()
            {
                Text = $"运行状态: {statusTmp}",
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(statusLabel);
            system4_labels["status"] = statusLabel;
            string moveTipText = "移机提示: --";
            if (datas.Count > 4 && datas[4].Count > 0 && datas[4][^1].Count > 3)
            {
                moveTipText = $"移机提示: {(datas[4][^1][3] == 1 ? "移机" : "无") }";
            }
            Label moveTipLabel = new()
            {
                Text = moveTipText,
                Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                ForeColor = text_color,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                Dock = DockStyle.Bottom
            };
            scrollablePanel.Controls.Add(moveTipLabel);
            system4_labels["move_tip"] = moveTipLabel;
            Label loadHeight = new() { Text = $"装仓高度: {(datas[4].Count > 0 && datas[4][^1].Count > 4 ? datas[4][^1][4] : "--")}", Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150), ForeColor = text_color, BackColor = Color.White, Padding = new Padding(0, 10, 0, 10), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, AutoSize = true, Dock = DockStyle.Bottom };
            scrollablePanel.Controls.Add(loadHeight);
            system4_labels["load_height"] = loadHeight;
            Label armLength = new() { Text = $"伸缩臂长度: {(datas[4].Count > 0 && datas[4][^1].Count > 5 ? datas[4][^1][5] : "--")}", Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150), ForeColor = text_color, BackColor = Color.White, Padding = new Padding(0, 10, 0, 10), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, AutoSize = true, Dock = DockStyle.Bottom };
            scrollablePanel.Controls.Add(armLength);
            system4_labels["arm_length"] = armLength;
            Panel btnPanel = new()
            {
                BackColor = Color.White,
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT / 8,
                Padding = new Padding(5, 10, 5, 10)
            };
            scrollablePanel.Controls.Add(btnPanel);
            string[] btnNames = ["启动", "停止", "自动", "遥控"];
            byte[] btnVals = [0x01, 0x02, 0x05, 0x09];
            for (int i = 3; i >= 0; i--)
            {
                Button btn = new()
                {
                    Text = btnNames[i],
                    Font = new Font("Microsoft YaHei", SCREEN_WIDTH / 150),
                    AutoSize = true,
                    BackColor = ColorTranslator.FromHtml("#2a7a7a"),
                    ForeColor = Color.White,
                    Padding = new Padding(SCREEN_WIDTH / 40, SCREEN_WIDTH / 80, SCREEN_WIDTH / 40, SCREEN_WIDTH / 80),
                    FlatStyle = FlatStyle.Flat,
                    Dock = DockStyle.Left,
                    Width = SCREEN_WIDTH / 8,
                    Margin = new Padding(5)
                };
                byte val = btnVals[i];
                btn.Click += (sender, e) =>
                {
                    byte[] sendData = new byte[8];
                    sendData[0] = val;
                    SendBytes(4, sendData);
                };
                btnPanel.Controls.Add(btn);
            }
        }
        public void ShowTodo(string option)
        {
            if (mainContentPanel == null) return;
            mainContentPanel.Controls.Clear();
            Panel canvasPanel = new()
            {
                BackColor = Color.White,       
                BorderStyle = BorderStyle.None,  
                Dock = DockStyle.Bottom,
                Height = SCREEN_HEIGHT * 9 / 10,    
                AutoScroll = true,
                Padding = new Padding(0, 0, 0, 0),
            };
            mainContentPanel.Controls.Add(canvasPanel);
            VScrollBar vScrollBar = new()
            {
                Dock = DockStyle.Right,
                Location = new Point(0, SCREEN_HEIGHT / 10),
                Width = SCREEN_WIDTH / 80,
                Minimum = 0
            };
            canvasPanel.Controls.Add(vScrollBar);
            Panel scrollablePanel = new()
            {
                BackColor = Color.White,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowOnly,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Width = canvasPanel.Width - vScrollBar.Width
            };
            canvasPanel.Controls.Add(scrollablePanel);
            vScrollBar.ValueChanged += (sender, e) =>
            {
                scrollablePanel.Top = -vScrollBar.Value;
            };
            scrollablePanel.SizeChanged += (sender, e) =>
            {
                vScrollBar.Maximum = Math.Max(0, Math.Max(SCREEN_HEIGHT, scrollablePanel.Height - canvasPanel.ClientSize.Height));
                vScrollBar.LargeChange = canvasPanel.ClientSize.Height;
                vScrollBar.SmallChange = SCREEN_HEIGHT / 100;
            };
            canvasPanel.MouseWheel += (sender, e) =>
            {
                int scrollValue = -e.Delta / 120 * vScrollBar.SmallChange;
                vScrollBar.Value = Math.Clamp(vScrollBar.Value + scrollValue, 0, vScrollBar.Maximum);
            };
            Label tipLabel = new()
            {
                Text = "待开发",
                Font = new Font("微软雅黑", (float)SCREEN_WIDTH / 150),
                ForeColor = ColorTranslator.FromHtml("#666666"),
                BackColor = Color.White,
                Dock = DockStyle.Top,
                AutoSize = true
            };
            scrollablePanel.Controls.Add(tipLabel);
            Label titleLabel = new()
            {
                Text = option,
                Font = new Font("微软雅黑", (float)SCREEN_WIDTH / 100, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = Color.White,
                Dock = DockStyle.Top,
                AutoSize = true,
                Width = scrollablePanel.Width

            };
            scrollablePanel.Controls.Add(titleLabel);
        }
        public static (int ScreenWidth, int ScreenHeight) Get_screen_width_and_height()
        {
            int screenWidth = Screen.PrimaryScreen?.Bounds.Width ?? 1920;
            int screenHeight = Screen.PrimaryScreen?.Bounds.Height ?? 1080;
            return (screenWidth, screenHeight);
        }
        public void Get()
        {
            time = 0;
            serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            serverSocket.Bind(new IPEndPoint(IPAddress.Parse(host), port));
            Console.WriteLine($"服务端开放在：{host}:{port}");
            serverSocket.Listen(20);
            err = 0;
        }
        public void SQ()
        {
            sqliteConn = new SqliteConnection("Data Source=data.db");
            sqliteConn.Open();
            sqliteCmd = sqliteConn.CreateCommand();
            Console.WriteLine("数据库连接成功");
            for (int i = 0; i < 5; i++)
            {
                string createSql = $@"CREATE TABLE IF NOT EXISTS DATA{i}
                (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    time DATETIME NOT NULL,
                    data1 INT NOT NULL,
                    data2 INT NOT NULL,
                    data3 INT NOT NULL,
                    data4 INT NOT NULL,
                    data5 INT NOT NULL,
                    data6 INT NOT NULL,
                    data7 INT NOT NULL,
                    data8 INT NOT NULL
                );";
                sqliteCmd.CommandText = createSql;
                sqliteCmd.ExecuteNonQuery();
            }
            Console.WriteLine("数据表创建成功");
            while (true)
            {
                time++;
                //Console.WriteLine($"err:{err}");
                if (time % 1000 == 0 || err != 0)
                {
                    Console.WriteLine("日志");
                    for (int i = 0; i < 5; i++)
                    {
                        string insertSql = $@"INSERT INTO DATA{i} 
                                            (time, data1, data2, data3, data4, data5, data6, data7, data8)
                                            VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8);";
                        foreach (var lst in datas[i].Skip(1))
                        {
                            if (sqliteCmd == null) break;
                            sqliteCmd.CommandText = insertSql;
                            sqliteCmd.Parameters.Clear();
                            for (int j = 0; j < lst.Count && j <9; j++)
                            {
                                sqliteCmd.Parameters.AddWithValue($"@p{j}", lst[j]);
                            }
                            sqliteCmd.ExecuteNonQuery();
                        }
                        datas[i] = [.. datas[i].Take(1)];
                    }
                }
                Thread.Sleep(1000);
            }
        }
        public void AcceptClients()
        {
            if (serverSocket == null)
            {
                Console.WriteLine("服务端Socket未初始化，无法监听客户端");
                err = 1;
                return;
            }
            while (true)
            {
                Console.WriteLine("等待客户端连接...");
                Socket clientSocket = serverSocket.Accept();
                EndPoint? remoteEnd = clientSocket.RemoteEndPoint;
                if (remoteEnd == null || remoteEnd is not IPEndPoint)
                {
                    clientSocket.Close();
                    continue;
                }
                IPEndPoint clientAddress = (IPEndPoint)remoteEnd;
                string clientAddrStr = clientAddress.ToString();
                Thread clientThread = new Thread(() => LinkClient(clientSocket, clientAddress));
                clientThread.IsBackground = true;
                clientThread.Start();
            }
        }
        public void LinkClient(Socket clientSocket, IPEndPoint clientAddress)
        {
            string clientAddrStr = clientAddress.ToString();
            Console.WriteLine($"客户端已连接: {clientAddrStr}");
            clients[clientAddrStr] = clientSocket;
            while (true)
            {
                nowErr = 0;
                byte[] buffer = new byte[23];
                int recvLen = clientSocket.Receive(buffer, 0, 23, SocketFlags.None);
                if (recvLen != 23) continue;
                byte[] data = buffer;
                int id = data[0] - 1;
                if (!ip.ContainsKey(id))
                {
                    ip[id] = clientSocket;
                }
                List<object> parseData = [];
                int heartbeat = 0;
                int errCode = 0;
                if (id == 3)
                {
                    heartbeat = data[1];
                    int data2 = data[2];
                    int data3 = data[3];
                    double data4 = (Convert.ToInt64(data[4]) << 24 | Convert.ToInt64(data[5]) << 16 | Convert.ToInt64(data[6]) << 8 | data[7]) / Math.Pow(10, data[20]);
                    double data5 = (Convert.ToInt64(data[8]) << 24 | Convert.ToInt64(data[9]) << 16 | Convert.ToInt64(data[10]) << 8 | data[11]) / Math.Pow(10, data[20]);
                    long data6Long = 0;
                    for (int i = 12; i < 20; i++)
                    {
                        data6Long = data6Long << 8 | data[i];
                    }
                    byte[] doubleBytes = BitConverter.GetBytes(data6Long);
                    Array.Reverse(doubleBytes);
                    double data6Double = BitConverter.ToDouble(doubleBytes, 0);
                    string data6 = data6Double.ToString();
                    if (data[21] == 0)
                    {
                        data6 += "kg";
                    }
                    else if (data[21] == 1)
                    {
                        data6 += "t";
                    }
                    errCode = data[22];
                    parseData = [DateTime.Now, heartbeat, data2, data3, data4, data5, data6, errCode];
                    //parseData.Add(0);
                    for (int j = 4; j < 6; j++)
                    {
                        double val = Convert.ToDouble(parseData[j]);
                        if (val >= Math.Pow(2, 31))
                        {
                            uint valUInt = (uint)val;
                            uint mask = 0xFFFFFFFF;
                            uint resultUInt = (valUInt - 1) ^ mask;
                            val = -(double)resultUInt;
                            parseData[j] = val;
                        }
                    }
                }
                else
                {
                    heartbeat = data[1];
                    int data2 = data[2];
                    int data3 = data[3];
                    int data4 = data[4];
                    int data5 = data[5];
                    int data6 = data[6];
                    int data7 = data[7];
                    errCode = data[8];
                    parseData = [DateTime.Now, heartbeat, data2, data3, data4, data5, data6, data7, errCode];
                    if (id == 0)
                    {
                        for (int j = 5; j < 6; j++)
                        {
                            int val = Convert.ToInt32(parseData[j]);
                            if (val >= 128)
                            {
                                val = -((val - 1) ^ 0b11111111);
                                parseData[j] = val;
                            }
                        }
                    }
                    if (id == 1)
                    {
                        for (int j = 4; j < 8; j++)
                        {
                            int val = Convert.ToInt32(parseData[j]);
                            if (val >= 128)
                            {
                                val = -((val - 1) ^ 0b11111111);
                                parseData[j] = val;
                            }
                        }
                    }
                }
                Console.WriteLine($"{time} {string.Join(",", parseData)}");
                List<byte> byteData;
                if (id == 3)
                {
                    byteData = [.. data];
                }
                else
                {
                    byteData = [.. parseData.Select(p => (byte)(p is int v ? v : 0))];
                }
                if (id >= 0 && id < datas.Count)
                {
                    datas[id].Add(byteData);
                }
                phb.Add((DateTime.Now, heartbeat));
                int now = -1;
                while (now + 1 < phb.Count && (DateTime.Now - phb[now + 1].Time).TotalSeconds > 3)
                {
                    now++;
                }
                if (now >= 0)
                {
                    if ((DateTime.Now - phb[now].Time).TotalSeconds > 3 && phb[now].HeartBeat == heartbeat)
                    {
                        err = 1;
                        nowErr = 1;
                        phb = [.. phb.Skip(now)];
                    }
                }
                if (nowErr == 0)
                {
                    err = 0;
                }
                UpdateSystem0();
                UpdateSystem1();
                UpdateSystem2();
                UpdateSystem3();
                UpdateSystem4();
            }
        }
        public void UpdateSystem0()
        {
            if (system0_labels == null || system0_labels.Count == 0) return;
            if (datas.Count == 0 || datas[0] == null || datas[0].Count == 0) return;
            List<byte> lastData = datas[0][^1];
            if (lastData.Count < 7) return;
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateSystem0));
                return;
            }
            system0_labels["heartbeat"].Text = $"心跳: {lastData[1]}";
            int statusCode = lastData[2];
            string[] statusTexts = ["运行 ", "停机 ", "上升 ", "下降 ", "人工 ", "自动 "];
            string tmp = "";
            for (int i = 0; i < 6; i++)
            {
                if ((statusCode >> i & 1) == 1)
                {
                    tmp += statusTexts[i];
                }
            }
            system0_labels["status"].Text = $"运行状态: {tmp}";
            system0_labels["3"].Text = $"角度: {lastData[3]}";
            system0_labels["4"].Text = $"挡轮器: {lastData[4]}";
            system0_labels["5"].Text = $"油温: {lastData[5]}";
            system0_labels["6"].Text = $"液位: {lastData[6]}";
        }
        public void UpdateSystem1()
        {
            if (system1_labels == null || system1_labels.Count == 0) return;
            if (datas.Count <= 1 || datas[1] == null || datas[1].Count == 0) return;
            List<byte> lastData = datas[1][^1];
            if (lastData.Count < 8) return;
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateSystem1));
                return;
            }
            system1_labels["heartbeat"].Text = $"心跳: {lastData[1]}";
            string tmp = "";
            int statusCode = lastData[2];
            string[] statusTexts = ["运行 ", "停机 ", "自动 ", "遥控 "];
            for (int i = 0; i < 4; i++)
            {
                if ((statusCode >> i & 1) == 1)
                {
                    tmp += statusTexts[i];
                }
            }
            tmp = string.IsNullOrEmpty(tmp) ? "未知状态" : tmp;
            system1_labels["status"].Text = $"运行状态: {tmp}";
            system1_labels["pressure"].Text = $"压力: {lastData[3]}";
            system1_labels["motor_rf"].Text = $"右前电机温度: {lastData[4]}";
            system1_labels["motor_lf"].Text = $"左前电机温度: {lastData[5]}";
            system1_labels["motor_lr"].Text = $"左后电机温度: {lastData[6]}";
            system1_labels["motor_rr"].Text = $"右后电机温度: {lastData[7]}";
        }
        public void UpdateSystem2()
        {
            if (system2_labels == null || system2_labels.Count == 0) return;
            if (datas.Count <= 2 || datas[2] == null || datas[2].Count == 0) return;
            List<byte> lastData = datas[2][^1];
            if (lastData.Count < 3) return;
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateSystem2));
                return;
            }
            system2_labels["heartbeat"].Text = $"心跳: {lastData[1]}";
            string tmp = "";
            int statusCode = lastData[2];
            string[] statusTexts = ["运行 ", "停机 "];
            for (int i = 0; i < 2; i++)
            {
                if ((statusCode >> i & 1) == 1)
                {
                    tmp += statusTexts[i];
                }
            }
            tmp = string.IsNullOrEmpty(tmp) ? "未知状态" : tmp;
            system2_labels["status"].Text = $"运行状态: {tmp}";
        }
        public void UpdateSystem3()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateSystem3));
                return;
            }
            if (system3_labels == null || system3_labels.Count == 0) return;
            if (datas.Count <= 3 || datas[3] == null || datas[3].Count == 0) return;
            List<byte> lastData = datas[3][^1];
            Console.WriteLine($"{lastData}");
            if (lastData.Count < 23) return;
            system3_labels["heartbeat"].Text = $"心跳: {lastData[1]}";
            string tmp = "";
            int statusCode = lastData[2];
            string[] statusTexts = ["运行 ", "停机 "];
            for (int i = 0; i < 2; i++)
            {
                if ((statusCode >> i & 1) == 1)
                {
                    tmp += statusTexts[i];
                }
            }
            tmp = string.IsNullOrEmpty(tmp) ? "未知状态" : tmp;
            system3_labels["status"].Text = $"运行状态: {tmp}";
            byte[] byteArray = [.. lastData];
            double aWeightBE = (Convert.ToInt64(lastData[4]) << 24 | Convert.ToInt64(lastData[5]) << 16 | Convert.ToInt64(lastData[6]) << 8 | lastData[7]) / Math.Pow(10, lastData[20]);
            double bWeightBE = (Convert.ToInt64(lastData[8]) << 24 | Convert.ToInt64(lastData[9]) << 16 | Convert.ToInt64(lastData[10]) << 8 | lastData[11]) / Math.Pow(10, lastData[20]);
            ulong totalWeightBEint = 0;
            for (int i = 19; i >= 12; i--)
            {
                totalWeightBEint = totalWeightBEint << 8 | lastData[i];
            }
            byte[] doubleBytes = BitConverter.GetBytes(totalWeightBEint);
            Array.Reverse(doubleBytes);
            double totalWeightBEDouble = BitConverter.ToDouble(doubleBytes, 0);
            string totalWeightBE = totalWeightBEDouble.ToString();
            if (lastData[21] == 0)
            {
                totalWeightBE += "kg";
            }
            else if (lastData[21] == 1)
            {
                totalWeightBE += "t";
            }
            system3_labels["5"].Text = $"A秤实时重量: {aWeightBE} kg";
            system3_labels["6"].Text = $"B秤实时重量: {bWeightBE} kg";
            system3_labels["7"].Text = $"累计重量: {totalWeightBE} ";
            Console.WriteLine($"{byteArray[4]} {byteArray[5]} {byteArray[6]} {byteArray[7]}");
            //MessageBox.Show($"{lastData} {lastData[0]} {lastData[1]} {lastData[2]}");
        }
        public void UpdateSystem4()
        {
            if (system4_labels == null || system4_labels.Count == 0) return;
            if (datas.Count <= 4 || datas[4] == null || datas[4].Count == 0) return;
            List<byte> lastData = datas[4][^1];
            if (lastData.Count < 6) return;
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateSystem4));
                return;
            }
            system4_labels["heartbeat"].Text = $"心跳: {lastData[1]}";
            string tmp = "";
            int statusCode = lastData[2];
            string[] statusTexts = ["运行 ", "停机 ", "自动 ", "遥控 "];
            for (int i = 0; i < 4; i++)
            {
                if ((statusCode >> i & 1) == 1)
                {
                    tmp += statusTexts[i];
                }
            }
            tmp = string.IsNullOrEmpty(tmp) ? "未知状态" : tmp;
            system4_labels["status"].Text = $"运行状态: {tmp}";
            string move_status = lastData[3] == 1 ? "移机" : "无";
            system4_labels["move_tip"].Text = $"移机提示: {move_status}";
            system4_labels["load_height"].Text = $"装仓高度: {lastData[4]}";
            system4_labels["arm_length"].Text = $"伸缩臂长度: {lastData[5]}";
        }
    }
}