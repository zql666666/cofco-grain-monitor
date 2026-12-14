import tkinter as tk
from tkinter import ttk
import _thread
import socket
import yaml
import sqlite3
import time
from datetime import datetime
import struct


def get_screen_width_and_height():
    """获取屏幕分辨率并返回宽度和高度"""
    # 创建隐藏的根窗口（用于获取屏幕信息，不显示）
    root_temp = tk.Tk()
    root_temp.withdraw()  # 隐藏临时窗口，避免闪烁

    # 读取屏幕分辨率（像素）
    screen_width = root_temp.winfo_screenwidth()  # 屏幕宽度
    screen_height = root_temp.winfo_screenheight()  # 屏幕高度

    # 关闭临时窗口（释放资源）
    root_temp.destroy()

    return screen_width, screen_height


# 调用函数获取屏幕尺寸
SCREEN_WIDTH, SCREEN_HEIGHT = get_screen_width_and_height()

class GrainStorageSystem:
    def __init__(self, root):
        self.option = "主界面"
        self.sock = {}

        with open("config.yaml", "r", encoding="utf-8") as file:
            config = yaml.safe_load(file)
            self.host = str(config["receive"]["host"])
            self.port = str(config["receive"]["port"])
        self.ip = {}

        self.datas = [[[0 for __ in range(9)]] for _ in range(5)]
            
        def get():
            self.time = 0
            self.server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
            self.server.bind((self.host, int(self.port)))
            print(f"服务端开放在：{self.host}:{self.port}")
            self.server.listen(20)
            self.err = 0

            def sq():
                self.conn = sqlite3.connect('data.db')
                self.c = self.conn.cursor()
                for i in range(5):
                    self.c.execute(f'''CREATE TABLE IF NOT EXISTS DATA{i}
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
                    );''')
                print ("数据表创建成功")
                self.conn.commit()
                while 1:
                    self.time += 1
                    print(f"err:{self.err}")
                    if self.time%1000 == 0 or self.err:
                        print("日志")
                        for i in range(5):
                            insertSql = f"""
                            INSERT INTO DATA{i} (time, data1, data2, data3, data4, data5, data6, data7, data8)
                            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?);
                            """
                            for lst in self.datas[i][1:]:
                                self.c.execute(insertSql, lst)
                            
                            self.conn.commit()
                            self.datas[i] = self.datas[i][0:1] 
                    time.sleep(1)
            _thread.start_new_thread(sq, ())

            self.clients = {}

            self.phb = []
            while 1:
                print("等待客户端连接...")
                client_socket, client_address = self.server.accept()
                def link(client_socket, client_address):
                    print(f"客户端已连接: {client_address}")
                    self.clients[str(client_address)] = client_socket
                    while 1:
                        self.nowErr = 0

                        data = client_socket.recv(23)
                        print("o:",data)
                        id = data[0]
                        id -= 1
                        if id not in self.ip: self.ip[id] = client_socket

                        if id == 3:
                            heartbeat = data[1]
                            data2 = data[2]
                            data3 = data[3]
                            data4 = (data[4]*2**24+data[5]*2**16+data[6]*2**8+data[7])/10**data[20]
                            data5 = (data[8]*2**24+data[9]*2**16+data[10]*2**8+data[11])/10**data[20]
                            data6 = 0
                            for i in range(12,20): data6 = data6*2**8 + data[i]
                            data6 = struct.unpack('>d', data6.to_bytes(8, 'big'))[0]
                            data6 = str(data6)

                            if data[21] == 0: 
                                data6 += "kg"
                            elif (data[21] == 1):
                                data6 += "t"

                            err = data[22]

                            data = [datetime.now(),heartbeat,data2,data3,data4,data5,data6,err]
                            for j in range(4,6):
                                if data[j] >= 2**31: 
                                    data[j] = -((data[j]-1)^(2**32-1))

                        else:
                            heartbeat = data[1]
                            data2 = data[2]
                            data3 = data[3]
                            data4 = data[4]
                            data5 = data[5]
                            data6 = data[6]
                            data7 = data[7]
                            err = data[8]
                            data = [datetime.now(),heartbeat,data2,data3,data4,data5,data6,data7,err]
                            if id == 0:
                                for j in range(5,6):
                                    if data[j] >= 128: 
                                        data[j] = -((data[j]-1)^(0b11111111))
                            if id == 1:
                                for j in range(4,8):
                                    if data[j] >= 128: 
                                        data[j] = -((data[j]-1)^(0b11111111))


                        print(self.time, data)
                        self.datas[id].append(data)

                        # 心跳
                        self.phb.append([datetime.now(),heartbeat])
                        now = -1
                        while (datetime.now()-self.phb[now+1][0]).total_seconds() > 3: now += 1
                        if now >= 0:
                            if (datetime.now()-self.phb[now][0]).total_seconds() > 3 and self.phb[now][1] == heartbeat:
                                self.err = 1
                                self.nowErr = 1
                                self.phb = self.phb[now:]
                        if self.nowErr == 0: self.err = 0

                        try: self.updateSystem0()
                        except: pass
                        try: self.updateSystem1()
                        except: pass
                        try: self.updateSystem2()
                        except: pass
                        try: self.updateSystem3()
                        except: pass
                        try: self.updateSystem4()
                        except: pass
                _thread.start_new_thread(link, (client_socket,client_address))

        _thread.start_new_thread(get, ())

        self.root = root
        self.root.iconbitmap(r"logo.ico")
        self.root.title("平房仓高效环保进出仓集中管控系统")
        # self.root.geometry("0x0")
        self.root.geometry(f"{SCREEN_WIDTH}x{SCREEN_HEIGHT}+0+0")  # 适配工业场景的宽屏尺寸
        self.root.configure(bg='#f0f0f0')

        self.primary_color = "#4bd9d9"  # 主色调
        self.secondary_color = "#68d3d3"  # 辅助色
        self.accent_color = "#e0f0f0"  # 强调色
        self.text_color = "#333333"  # 文字颜色
        
        self.createHeader()
        self.createMainContainer()

    def createHeader(self):
        header_frame = tk.Frame(self.root, bg=self.primary_color, height=80)
        header_frame.pack(fill=tk.X, padx=0, pady=0)
        header_frame.pack_propagate(False)
        
        self.logo_image = tk.PhotoImage(file=r"logo.png")
        self.logo_image = self.logo_image.subsample(4, 4)
        
        logo_label = tk.Label(
            header_frame, 
            image=self.logo_image,
            bg=self.primary_color
        )
        logo_label.pack(side=tk.LEFT, padx=20, pady=20)
        
        title_label = tk.Label(
            header_frame,
            text="平房仓高效环保进出仓集中管控系统",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/50)),
            fg="black",
            bg=self.primary_color
        )
        title_label.pack(side=tk.LEFT, padx=20, pady=20)
        
    def createMainContainer(self):
        self.main_paned = tk.PanedWindow(self.root, orient=tk.HORIZONTAL, sashrelief=tk.RAISED, sashwidth=4)
        self.main_paned.pack(fill=tk.BOTH, expand=True, padx=10, pady=(0, 10))
        
        self.content_frame = tk.Frame(self.main_paned, bg="white")
        self.main_paned.add(self.content_frame, stretch="always", minsize=SCREEN_WIDTH/1.5) # 内容区域占满剩余宽度
        
        self.menu_frame = tk.Frame(self.main_paned, bg=self.secondary_color, width=200)
        self.menu_frame.pack_propagate(False)
        self.main_paned.add(self.menu_frame, stretch="never", minsize=SCREEN_WIDTH/5)
        
        self.createMenu()
        
        self.showMainInterface()
    
    def createMenu(self):
        menu_title = tk.Label(
            self.menu_frame,
            text="系统菜单",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/60), "bold"),
            fg="black",
            bg=self.secondary_color,
            pady=15
        )
        menu_title.pack(fill=tk.X)
        
        menu_options = [
            ("主界面", "📊"),
            ("翻板卸车系统", "🚚"),
            ("吸粮机", "🌾"),
            ("高效清理中心", "🧹"),
            ("带式输送机", "📦"),
            ("布料装仓机", "🏭"),
            ("数据查询统计", "📈")
        ]
        
        self.menu_buttons = []
        for i, (option, icon) in enumerate(menu_options):
            btn_frame = tk.Frame(self.menu_frame, bg=self.secondary_color)
            btn_frame.pack(fill=tk.X, padx=5, pady=2)
            
            btn = tk.Button(
                btn_frame,
                text=f"{icon} {option}",
                font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),#根据屏幕宽度动态调整字体大小
                bg=self.accent_color,
                fg=self.text_color,
                relief=tk.FLAT,
                anchor="center",
                pady=10,
                command=lambda opt=option: self.menuClick(opt)
            )
            btn.pack(fill=tk.X, padx=5, pady=2)
            self.menu_buttons.append(btn)
            
            if i == 0:
                btn.config(bg="#a0d0d0")
        
        bottom_space = tk.Frame(self.menu_frame, bg=self.secondary_color, height=20)
        bottom_space.pack(fill=tk.X, side=tk.BOTTOM)
        
    def menuClick(self, option):
        self.option = option
        for btn in self.menu_buttons:
            btn.config(bg=self.accent_color)
        
        options = ["主界面", "翻板卸车系统", "吸粮机", "高效清理中心", 
                  "带式输送机", "布料装仓机", "数据查询统计"]
        current_btn_index = options.index(option)
        self.menu_buttons[current_btn_index].config(bg="#a0d0d0")
        
        self.changeMenu(option)
        
    def changeMenu(self, option):
        for widget in self.content_frame.winfo_children():
            widget.destroy()
        if option == "主界面":
            self.showMainInterface()
        elif option == "翻板卸车系统":
            self.showSystem0(option)
        elif option == "吸粮机":
            self.showSystem1(option)
        elif option == "高效清理中心":
            self.showSystem2(option)
        elif option == "带式输送机":
            self.showSystem3(option)
        elif option == "布料装仓机":
            self.showSystem4(option)
        elif option == "数据查询统计":
            self.showTodo(option)
    
    def showMainInterface(self):
        canvas = tk.Canvas(self.content_frame, bg="white", highlightthickness=0)
        scrollbar = ttk.Scrollbar(self.content_frame, orient=tk.VERTICAL, command=canvas.yview)
        scrollable_frame = tk.Frame(canvas, bg="white")
        
        scrollable_frame.bind(
            "<Configure>",
            lambda e: canvas.configure(scrollregion=canvas.bbox("all"))
        )
        
        canvas.create_window((0, 0), window=scrollable_frame, anchor="nw")
        canvas.configure(yscrollcommand=scrollbar.set)
        
        title_label = tk.Label(
            scrollable_frame,
            text="平房仓高效环保进出仓集中管控系统",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/50), "bold"),
            fg="black",
            bg="white",
            pady=20,
            anchor="nw"
        )
        title_label.pack(fill=tk.X)
        
        status_frame = tk.Frame(scrollable_frame, bg="white")
        status_frame.pack(fill=tk.X, padx=20, pady=10)
        
        tip_label = tk.Label(
            scrollable_frame,
            text="点击右侧菜单选项，在此区域显示对应页面内容",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/70)),
            fg="#666666",
            bg="white",
            pady=30,
            anchor="nw"
        )
        tip_label.pack(fill=tk.X)
        
        canvas.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        scrollbar.pack(side=tk.RIGHT, fill=tk.Y)
        
        def _on_mousewheel(event):
            canvas.yview_scroll(int(-1 * (event.delta / 120)), "units")
        
        canvas.bind_all("<MouseWheel>", _on_mousewheel)
    
    # TODO
    def showTodo(self, title):
        canvas = tk.Canvas(self.content_frame, bg="white", highlightthickness=0)
        scrollbar = ttk.Scrollbar(self.content_frame, orient=tk.VERTICAL, command=canvas.yview)
        scrollable_frame = tk.Frame(canvas, bg="white")
        
        scrollable_frame.bind(
            "<Configure>",
            lambda e: canvas.configure(scrollregion=canvas.bbox("all"))
        )
        
        canvas.create_window((0, 0), window=scrollable_frame, anchor="nw")
        canvas.configure(yscrollcommand=scrollbar.set)
        
        title_label = tk.Label(
            scrollable_frame,
            text=title,
            font=("Microsoft YaHei", int(SCREEN_WIDTH/50), "bold"),
            fg="black",
            bg="white",
            pady=20,
            anchor="nw"
        )
        title_label.pack(fill=tk.X)
        
        status_frame = tk.Frame(scrollable_frame, bg="white")
        status_frame.pack(fill=tk.X, padx=20, pady=10)
        
        tip_label = tk.Label(
            scrollable_frame,
            text="待开发",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/50)),
            fg="#666666",
            bg="white",
            pady=30,
            anchor="nw"
        )
        tip_label.pack(fill=tk.X)
        
        canvas.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        scrollbar.pack(side=tk.RIGHT, fill=tk.Y)
        
        def _on_mousewheel(event):
            canvas.yview_scroll(int(-1 * (event.delta / 120)), "units")
        
        canvas.bind_all("<MouseWheel>", _on_mousewheel)

    def sendBytes(self, id, data):
        print("send",id,data)
        data = bytes(data)
        if id not in self.ip:
            print(f"无法找到客户端{id}")
            return
        sock = self.ip[id]
        try:
            sock.sendall(data)
        except Exception as e:
            print("发送数据错误！")
            print(e)
            pass

    def updateSystem0(self):
        if not hasattr(self, 'system0_labels') or not self.system0_labels:
            return
        
        self.system0_labels['heartbeat'].config(text=f"心跳: {self.datas[0][-1][1]}")
        
        tmp = ""
        for i in range(6):
            if self.datas[0][-1][2]>>i&1:
                tmp += ["运行 ", "停机 ", "上升 ", "下降 ", "人工 ", "自动 "][i]
        self.system0_labels['status'].config(text=f"运行状态: {tmp}")
        self.system0_labels['3'].config(text=f"角度: {self.datas[0][-1][3]}")
        self.system0_labels['4'].config(text=f"挡轮器: {self.datas[0][-1][4]}")
        self.system0_labels['5'].config(text=f"油温: {self.datas[0][-1][5]}")
        self.system0_labels['6'].config(text=f"液位: {self.datas[0][-1][6]}")

    def showSystem0(self, title):
        canvas = tk.Canvas(self.content_frame, bg="white", highlightthickness=0)
        scrollbar = ttk.Scrollbar(self.content_frame, orient=tk.VERTICAL, command=canvas.yview)
        scrollable_frame = tk.Frame(canvas, bg="white")
        
        scrollable_frame.bind(
            "<Configure>",
            lambda e: canvas.configure(scrollregion=canvas.bbox("all"))
        )
        
        canvas.create_window((0, 0), window=scrollable_frame, anchor="nw")
        canvas.configure(yscrollcommand=scrollbar.set)
        
        title_label = tk.Label(
            scrollable_frame,
            text=title,
            font=("Microsoft YaHei", int(SCREEN_WIDTH/50), "bold"),
            fg="black",
            bg="white",
            pady=20,
            anchor="nw"
        )
        title_label.pack(fill=tk.X)
        
        status_frame = tk.Frame(scrollable_frame, bg="white")
        status_frame.pack(fill=tk.X, padx=20, pady=10)
        
        self.system0_labels = {}
        
        heartbeat_label = tk.Label(
            scrollable_frame,
            text=f"心跳: {self.datas[0][-1][1]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        heartbeat_label.pack(fill=tk.X)
        self.system0_labels['heartbeat'] = heartbeat_label

        tmp = ""
        for i in range(6):
            if self.datas[0][-1][2]>>i&1:
                tmp += ["运行 ", "停机 ", "上升 ", "下降 ", "人工 ", "自动 "][i]
                
        status_label = tk.Label(
            scrollable_frame,
            text=f"运行状态: {tmp}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        status_label.pack(fill=tk.X)
        self.system0_labels['status'] = status_label

        label3 = tk.Label(
            scrollable_frame,
            text=f"角度: { self.datas[0][-1][3]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        label3.pack(fill=tk.X)
        self.system0_labels['3'] = label3

        label4 = tk.Label(
            scrollable_frame,
            text=f"挡轮器: { self.datas[0][-1][4]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        label4.pack(fill=tk.X)
        self.system0_labels['4'] = label4

        label5 = tk.Label(
            scrollable_frame,
            text=f"油温: { self.datas[0][-1][5]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        label5.pack(fill=tk.X)
        self.system0_labels['5'] = label5

        label6 = tk.Label(
            scrollable_frame,
            text=f"液位: { self.datas[0][-1][6]}",
            font=("Microsoft YaHei",int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        label6.pack(fill=tk.X)
        self.system0_labels['6'] = label6

        name = ["启动","停止","自动","遥控"]
        val = [0x01,0x02,0x05,0x09]
        for i in range(4):
            button = tk.Button(
                scrollable_frame,
                text=name[i],
                font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
                bg="#2a7a7a",
                fg="white",
                padx=int(SCREEN_WIDTH/40),
                pady=int(SCREEN_WIDTH/80),
                command=lambda v=val[i]: self.sendBytes(0, [v,0x00,0x00,0x00,0x00,0x00,0x00,0x00]) 
            )
            button.pack(side=tk.LEFT, expand=True, fill=tk.X, padx=5)
        
        canvas.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        scrollbar.pack(side=tk.RIGHT, fill=tk.Y)
        
        def _on_mousewheel(event):
            canvas.yview_scroll(int(-1 * (event.delta / 120)), "units")
        
        canvas.bind_all("<MouseWheel>", _on_mousewheel)
        
        self.system1_canvas = canvas
        self.system1_scrollable_frame = scrollable_frame

    def updateSystem1(self):
        if not hasattr(self, 'system1_labels') or not self.system1_labels:
            return
        
        self.system1_labels['heartbeat'].config(text=f"心跳: {self.datas[1][-1][1]}")
        
        tmp = ""
        for i in range(4):
            if self.datas[1][-1][2] >> i & 1:
                tmp += ["运行 ", "停机 ", "自动 ", "遥控 "][i]
        self.system1_labels['status'].config(text=f"运行状态: {tmp}")
        
        self.system1_labels['pressure'].config(text=f"压力: {self.datas[1][-1][3]}")
        
        self.system1_labels['motor_rf'].config(text=f"右前电机温度: {self.datas[1][-1][4]}")
        self.system1_labels['motor_lf'].config(text=f"左前电机温度: {self.datas[1][-1][5]}")
        self.system1_labels['motor_lr'].config(text=f"左后电机温度: {self.datas[1][-1][6]}")
        self.system1_labels['motor_rr'].config(text=f"右后电机温度: {self.datas[1][-1][7]}")

    def showSystem1(self, title):
        canvas = tk.Canvas(self.content_frame, bg="white", highlightthickness=0)
        scrollbar = ttk.Scrollbar(self.content_frame, orient=tk.VERTICAL, command=canvas.yview)
        scrollable_frame = tk.Frame(canvas, bg="white")
        
        scrollable_frame.bind(
            "<Configure>",
            lambda e: canvas.configure(scrollregion=canvas.bbox("all"))
        )
        
        canvas.create_window((0, 0), window=scrollable_frame, anchor="nw")
        canvas.configure(yscrollcommand=scrollbar.set)
        
        title_label = tk.Label(
            scrollable_frame,
            text=title,
            font=("Microsoft YaHei", int(SCREEN_WIDTH/50), "bold"),
            fg="black",
            bg="white",
            pady=20,
            anchor="nw"
        )
        title_label.pack(fill=tk.X)
        
        status_frame = tk.Frame(scrollable_frame, bg="white")
        status_frame.pack(fill=tk.X, padx=20, pady=10)
        
        self.system1_labels = {}
        
        heartbeat_label = tk.Label(
            scrollable_frame,
            text=f"心跳: {self.datas[1][-1][1]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        heartbeat_label.pack(fill=tk.X)
        self.system1_labels['heartbeat'] = heartbeat_label

        tmp = ""
        for i in range(4):
            if self.datas[1][-1][2]>>i&1:
                tmp += ["运行 ", "停机 ", "自动 ", "遥控 "][i]
        status_label = tk.Label(
            scrollable_frame,
            text=f"运行状态: {tmp}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        status_label.pack(fill=tk.X)
        self.system1_labels['status'] = status_label

        pressure_label = tk.Label(
            scrollable_frame,
            text=f"压力: { self.datas[1][-1][3]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        pressure_label.pack(fill=tk.X)
        self.system1_labels['pressure'] = pressure_label

        motor_rf_label = tk.Label(
            scrollable_frame,
            text=f"右前电机温度: { self.datas[1][-1][4]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        motor_rf_label.pack(fill=tk.X)
        self.system1_labels['motor_rf'] = motor_rf_label

        motor_lf_label = tk.Label(
            scrollable_frame,
            text=f"左前电机温度: { self.datas[1][-1][5]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        motor_lf_label.pack(fill=tk.X)
        self.system1_labels['motor_lf'] = motor_lf_label

        motor_lr_label = tk.Label(
            scrollable_frame,
            text=f"左后电机温度: { self.datas[1][-1][6]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        motor_lr_label.pack(fill=tk.X)
        self.system1_labels['motor_lr'] = motor_lr_label

        motor_rr_label = tk.Label(
            scrollable_frame,
            text=f"右后电机温度: { self.datas[1][-1][7]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        motor_rr_label.pack(fill=tk.X)
        self.system1_labels['motor_rr'] = motor_rr_label

        name = ["启动","停止","自动","遥控"]
        val = [0x01,0x02,0x05,0x09]
        for i in range(4):
            button = tk.Button(
                scrollable_frame,
                text=name[i],
                font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
                bg="#2a7a7a",
                fg="white",
                padx=int(SCREEN_WIDTH / 40),
                pady=int(SCREEN_WIDTH / 80),
                command=lambda v=val[i]: self.sendBytes(1, [v,0x00,0x00,0x00,0x00,0x00,0x00,0x00]) 
            )
            button.pack(side=tk.LEFT, expand=True, fill=tk.X, padx=5)
        
        canvas.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        scrollbar.pack(side=tk.RIGHT, fill=tk.Y)
        
        def _on_mousewheel(event):
            canvas.yview_scroll(int(-1 * (event.delta / 120)), "units")
        
        canvas.bind_all("<MouseWheel>", _on_mousewheel)
        
        self.system1_canvas = canvas
        self.system1_scrollable_frame = scrollable_frame

    def updateSystem2(self):
        if not hasattr(self, 'system2_labels') or not self.system2_labels:
            return
        
        self.system2_labels['heartbeat'].config(text=f"心跳: {self.datas[2][-1][1]}")
        
        tmp = ""
        for i in range(2):
            if self.datas[2][-1][2]>>i&1:
                tmp += ["运行 ", "停机 "][i]
        self.system2_labels['status'].config(text=f"运行状态: {tmp}")

    def showSystem2(self, title):
        canvas = tk.Canvas(self.content_frame, bg="white", highlightthickness=0)
        scrollbar = ttk.Scrollbar(self.content_frame, orient=tk.VERTICAL, command=canvas.yview)
        scrollable_frame = tk.Frame(canvas, bg="white")
        
        scrollable_frame.bind(
            "<Configure>",
            lambda e: canvas.configure(scrollregion=canvas.bbox("all"))
        )
        
        canvas.create_window((0, 0), window=scrollable_frame, anchor="nw")
        canvas.configure(yscrollcommand=scrollbar.set)
        
        title_label = tk.Label(
            scrollable_frame,
            text=title,
            font=("Microsoft YaHei", int(SCREEN_WIDTH/50), "bold"),
            fg="black",
            bg="white",
            pady=20,
            anchor="nw"
        )
        title_label.pack(fill=tk.X)
        
        status_frame = tk.Frame(scrollable_frame, bg="white")
        status_frame.pack(fill=tk.X, padx=20, pady=10)
        
        self.system2_labels = {}
        
        heartbeat_label = tk.Label(
            scrollable_frame,
            text=f"心跳: {self.datas[2][-1][1]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        heartbeat_label.pack(fill=tk.X)
        self.system2_labels['heartbeat'] = heartbeat_label

        tmp = ""
        for i in range(2):
            if self.datas[2][-1][2]>>i&1:
                tmp += ["运行 ", "停机 "][i]
                
        status_label = tk.Label(
            scrollable_frame,
            text=f"运行状态: {tmp}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        status_label.pack(fill=tk.X)
        self.system2_labels['status'] = status_label


        name = ["启动","停止","自动","遥控"]
        val = [0x01,0x02,0x05,0x09]
        for i in range(4):
            button = tk.Button(
                scrollable_frame,
                text=name[i],
                font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
                bg="#2a7a7a",
                fg="white",
                padx=int(SCREEN_WIDTH / 40),
                pady=int(SCREEN_WIDTH / 80),
                command=lambda v = val[i]: self.sendBytes(2, [v,0x00,0x00,0x00,0x00,0x00,0x00,0x00]) 
            )
            button.pack(side=tk.LEFT, expand=True, fill=tk.X, padx=5)
        
        canvas.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        scrollbar.pack(side=tk.RIGHT, fill=tk.Y)
        
        def _on_mousewheel(event):
            canvas.yview_scroll(int(-1 * (event.delta / 120)), "units")
        
        canvas.bind_all("<MouseWheel>", _on_mousewheel)
        
        self.system1_canvas = canvas
        self.system1_scrollable_frame = scrollable_frame

    def updateSystem3(self):
        if not hasattr(self, 'system3_labels') or not self.system3_labels:
            return
        
        self.system3_labels['heartbeat'].config(text=f"心跳: {self.datas[3][-1][1]}")
        
        tmp = ""
        for i in range(2):
            if self.datas[3][-1][2]>>i&1:
                tmp += ["运行 ", "停机 "][i]
        self.system3_labels['status'].config(text=f"运行状态: {tmp}")
        self.system3_labels['5'].config(text=f"A秤实时重量: {self.datas[3][-1][4]}")
        self.system3_labels['6'].config(text=f"B秤实时重量: {self.datas[3][-1][5]}")
        self.system3_labels['7'].config(text=f"累计重量: {self.datas[3][-1][6]}")

    def showSystem3(self, title):
        canvas = tk.Canvas(self.content_frame, bg="white", highlightthickness=0)
        scrollbar = ttk.Scrollbar(self.content_frame, orient=tk.VERTICAL, command=canvas.yview)
        scrollable_frame = tk.Frame(canvas, bg="white")
        
        scrollable_frame.bind(
            "<Configure>",
            lambda e: canvas.configure(scrollregion=canvas.bbox("all"))
        )
        
        canvas.create_window((0, 0), window=scrollable_frame, anchor="nw")
        canvas.configure(yscrollcommand=scrollbar.set)
        
        title_label = tk.Label(
            scrollable_frame,
            text=title,
            font=("Microsoft YaHei", int(SCREEN_WIDTH/50), "bold"),
            fg="black",
            bg="white",
            pady=20,
            anchor="nw"
        )
        title_label.pack(fill=tk.X)
        
        status_frame = tk.Frame(scrollable_frame, bg="white")
        status_frame.pack(fill=tk.X, padx=20, pady=10)
        
        self.system3_labels = {}
        
        heartbeat_label = tk.Label(
            scrollable_frame,
            text=f"心跳: {self.datas[3][-1][1]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        heartbeat_label.pack(fill=tk.X)
        self.system3_labels['heartbeat'] = heartbeat_label

        tmp = ""
        for i in range(2):
            if self.datas[3][-1][2]>>i&1:
                tmp += ["运行 ", "停机 "][i]
                
        status_label = tk.Label(
            scrollable_frame,
            text=f"运行状态: {tmp}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        status_label.pack(fill=tk.X)
        self.system3_labels['status'] = status_label

        label5 = tk.Label(
            scrollable_frame,
            text=f"A秤实时重量: { self.datas[3][-1][4]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        label5.pack(fill=tk.X)
        self.system3_labels['5'] = label5

        label6 = tk.Label(
            scrollable_frame,
            text=f"B秤实时重量: { self.datas[3][-1][5]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        label6.pack(fill=tk.X)
        self.system3_labels['6'] = label6

        label7 = tk.Label(
            scrollable_frame,
            text=f"累计重量: { self.datas[3][-1][6]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        label7.pack(fill=tk.X)
        self.system3_labels['7'] = label7


        name = ["启动","停止","自动","遥控"]
        val = [0x01,0x02,0x05,0x09]
        for i in range(4):
            button = tk.Button(
                scrollable_frame,
                text=name[i],
                font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
                bg="#2a7a7a",
                fg="white",
                padx=int(SCREEN_WIDTH / 40),
                pady=int(SCREEN_WIDTH / 80),
                command=lambda v=val[i]: self.sendBytes(3, [v,0x00,0x00,0x00,0x00,0x00,0x00,0x00]) 
            )
            button.pack(side=tk.LEFT, expand=True, fill=tk.X, padx=5)
        
        canvas.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        scrollbar.pack(side=tk.RIGHT, fill=tk.Y)
        
        def _on_mousewheel(event):
            canvas.yview_scroll(int(-1 * (event.delta / 120)), "units")
        
        canvas.bind_all("<MouseWheel>", _on_mousewheel)
        
        self.system1_canvas = canvas
        self.system1_scrollable_frame = scrollable_frame

    def updateSystem4(self):
        if not hasattr(self, 'system4_labels') or not self.system4_labels:
            return
        
        self.system4_labels['heartbeat'].config(text=f"心跳: {self.datas[4][-1][1]}")
        
        tmp = ""
        for i in range(4):
            if self.datas[4][-1][2] >> i & 1:
                tmp += ["运行 ", "停机 ", "自动 ", "遥控 "][i]
        self.system4_labels['status'].config(text=f"运行状态: {tmp}")
        move_status = "移机" if self.datas[4][-1][3] == 1 else "无"
        self.system4_labels['move_tip'].config(text=f"移机提示: {move_status}")
        self.system4_labels['load_height'].config(text=f"装仓高度: {self.datas[4][-1][4]}")
        
        self.system4_labels['arm_length'].config(text=f"伸缩臂长度: {self.datas[4][-1][5]}")

    def showSystem4(self, title):
        canvas = tk.Canvas(self.content_frame, bg="white", highlightthickness=0)
        scrollbar = ttk.Scrollbar(self.content_frame, orient=tk.VERTICAL, command=canvas.yview)
        scrollable_frame = tk.Frame(canvas, bg="white")
        
        scrollable_frame.bind(
            "<Configure>",
            lambda e: canvas.configure(scrollregion=canvas.bbox("all"))
        )
        
        canvas.create_window((0, 0), window=scrollable_frame, anchor="nw")
        canvas.configure(yscrollcommand=scrollbar.set)
        
        title_label = tk.Label(
            scrollable_frame,
            text=title,
            font=("Microsoft YaHei", int(SCREEN_WIDTH/50), "bold"),
            fg="black",
            bg="white",
            pady=20,
            anchor="nw"
        )
        title_label.pack(fill=tk.X)
        
        status_frame = tk.Frame(scrollable_frame, bg="white")
        status_frame.pack(fill=tk.X, padx=20, pady=10)
        
        self.system4_labels = {}

        heartbeat_label = tk.Label(
            scrollable_frame,
            text=f"心跳: {self.datas[4][-1][1]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        heartbeat_label.pack(fill=tk.X)
        self.system4_labels['heartbeat'] = heartbeat_label

        tmp = ""
        for i in range(4):
            if self.datas[4][-1][2] >> i & 1:
                tmp += ["运行 ", "停机 ", "自动 ", "遥控 "][i]
        status_label = tk.Label(
            scrollable_frame,
            text=f"运行状态: {tmp}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        status_label.pack(fill=tk.X)
        self.system4_labels['status'] = status_label

        move_status = "移机" if self.datas[4][-1][3] == 1 else "无"
        move_tip_label = tk.Label(
            scrollable_frame,
            text=f"移机提示: {move_status}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        move_tip_label.pack(fill=tk.X)
        self.system4_labels['move_tip'] = move_tip_label

        load_height_label = tk.Label(
            scrollable_frame,
            text=f"装仓高度: {self.datas[4][-1][4]}",
            font=("Microsoft YaHei",int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        load_height_label.pack(fill=tk.X)
        self.system4_labels['load_height'] = load_height_label

        arm_length_label = tk.Label(
            scrollable_frame,
            text=f"伸缩臂长度: {self.datas[4][-1][5]}",
            font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
            fg=self.text_color,
            bg="white",
            pady=10,
            anchor="nw"
        )
        arm_length_label.pack(fill=tk.X)
        self.system4_labels['arm_length'] = arm_length_label

        name = ["启动","停止","自动","遥控"]
        val = [0x01,0x02,0x05,0x09]
        for i in range(4):
            button = tk.Button(
                scrollable_frame,
                text=name[i],
                font=("Microsoft YaHei", int(SCREEN_WIDTH/80)),
                bg="#2a7a7a",
                fg="white",
                padx=int(SCREEN_WIDTH / 40),
                pady=int(SCREEN_WIDTH / 80),
                command=lambda v=val[i]: self.sendBytes(4, [v,0x00,0x00,0x00,0x00,0x00,0x00,0x00]) 
            )
            button.pack(side=tk.LEFT, expand=True, fill=tk.X, padx=5)
        
        canvas.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        scrollbar.pack(side=tk.RIGHT, fill=tk.Y)
        
        def _on_mousewheel(event):
            canvas.yview_scroll(int(-1 * (event.delta / 120)), "units")
        
        canvas.bind_all("<MouseWheel>", _on_mousewheel)
        
        self.system4_canvas = canvas
        self.system4_scrollable_frame = scrollable_frame
        
def main():
    root = tk.Tk()
    GrainStorageSystem(root)
    root.mainloop()

if __name__ == "__main__":
    main()