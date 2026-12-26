using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Linq;
using System.Drawing.Drawing2D;

namespace IsaacPulse {
class Preview:Control {
    public Pattern Selected;
    public int Level;
    public Preview(){DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Color.FromArgb(24,30,44));
        if(Selected==null)return;
        int n=Selected.Shape.Length;
        float w=(Width-28f)/Math.Max(28,n);
        var c=Color.FromArgb(255,Color.FromArgb(Selected.Color));
        using(var brush=new SolidBrush(c)){
            for(int i=0;i<n;i++){
                int v="0123456789abcdef".IndexOf(Selected.Shape[i]);
                float h=Math.Max(1,(Height-30)*v/15f);
                g.FillRectangle(brush,14+i*w,(Height-h)/2,Math.Max(1,w-1.6f),h);
            }
            g.FillRectangle(brush,0,Height-3,Width*Level/235f,3);
        }
    }
}
class Panel:Form {
    readonly Engine engine;
    readonly Settings s;
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=80};
    readonly Color bg=Color.FromArgb(16,20,30),white=Color.FromArgb(233,238,249),
        teal=Color.FromArgb(99,228,203),gray=Color.FromArgb(163,179,201),soft=Color.FromArgb(35,44,63);
    Thread worker;
    Label state,info,last,warning,length;
    Button toggle,test;
    Preview preview;
    ComboBox list;
    bool dirty;
    DateTime due;
    Font Typeface(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point);}
    Label TextAt(string title,int x,int y,int w,int h,float size,Color color,bool bold=false){
        var label=new Label{Text=title,Bounds=new Rectangle(x,y,w,h),AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,
            Font=Typeface(size,bold),ForeColor=color,BackColor=Color.Transparent};
        Controls.Add(label);return label;
    }
    Button MakeButton(string title,int x,int y,int w,bool accent,Action action){
        var b=new Button{Text=title,Bounds=new Rectangle(x,y,w,40),FlatStyle=FlatStyle.Flat,
            BackColor=accent?teal:soft,ForeColor=accent?bg:white,Font=Typeface(10,true),Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;
        b.Click+=(sender,e)=>action();Controls.Add(b);return b;
    }
    void Change(){dirty=true;due=DateTime.Now.AddMilliseconds(450);}
    void Save(){
        if(!dirty)return;
        try{s.Save();dirty=false;}catch(Exception){warning.Text="Нет прав для записи settings.ini";dirty=false;}
    }
    void Meter(string title,int y,int v,int max,Action<int> update){
        TextAt(title,26,y,185,30,10.5f,white);
        var value=TextAt(v+(max==100?" %":" / 7"),595,y,70,30,10.5f,teal,true);
        var bar=new TrackBar{Minimum=0,Maximum=max,Value=v,TickStyle=TickStyle.None,
            SmallChange=1,LargeChange=max==100?10:1,AutoSize=false,Bounds=new Rectangle(206,y+3,375,29)};
        bar.ValueChanged+=(o,e)=>{update(bar.Value);value.Text=bar.Value+(max==100?" %":" / 7");Change();};
        Controls.Add(bar);
    }
    void Check(string title,int x,int w,bool initial,Action<bool> update){
        var box=new CheckBox{Bounds=new Rectangle(x,440,w,28),Text=title,Checked=initial,Font=Typeface(10),ForeColor=white};
        box.CheckedChanged+=(o,e)=>{update(box.Checked);Change();};Controls.Add(box);
    }
    public Panel(Settings st){
        s=st;engine=new Engine(s);
        SuspendLayout();
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(678,721);StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=bg;ForeColor=white;Text="Isaac Pulse 2.1   /   Repentance+";
        TextAt("ISAAC  PULSE",24,13,340,50,24,white,true);
        TextAt("REPENTANCE+    /    DUALSENSE    /    2.1",28,59,310,22,9,teal,true);
        var palette=MakeButton("Палитра · 10 с",338,26,155,false,()=>Interlocked.Exchange(ref engine.Demo,"palette"));
        var swatch=TextAt("",594,151,55,18,8,white);
        toggle=MakeButton("Выключить",505,26,145,false,()=>{
            s.Enabled=!s.Enabled;toggle.Text=s.Enabled?"Выключить":"Включить";
            if(!s.Enabled)Interlocked.Exchange(ref engine.Demo,"stop");
        });
        state=TextAt("Подключение к DSX…",26,93,626,28,12,teal,true);
        info=TextAt("",26,122,626,26,10,gray);
        last=TextAt("",26,148,558,26,10,white);
        warning=TextAt("",26,173,626,24,9,Color.SandyBrown);
        TextAt("СИЛА ОТКЛИКА",26,201,420,22,9,gray,true);
        Meter("Общая вибрация",230,s.Master,100,v=>s.Master=v);
        Meter("Стрельба и нож",264,s.Shots,100,v=>s.Shots=v);
        Meter("Боссы и голоса",298,s.Bosses,100,v=>s.Bosses=v);
        Meter("Комнаты и этажи",332,s.Rooms,100,v=>s.Rooms=v);
        Meter("Находки",366,s.Items,100,v=>s.Items=v);
        Meter("Сила курков",400,s.Force,7,v=>s.Force=v);
        Check("Цвет комнаты и событий",28,242,s.Light,v=>s.Light=v);
        Check("Два мотора (Rumble) вместо Haptics",278,382,s.Rumble,v=>s.Rumble=v);
        TextAt("ПРОВЕРКА ЭФФЕКТОВ",26,488,330,24,9,gray,true);
        length=TextAt("",502,488,148,24,9,gray,true);length.TextAlign=ContentAlignment.MiddleRight;
        preview=new Preview{Bounds=new Rectangle(28,565,622,75)};
        Controls.Add(preview);
        list=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,Font=Typeface(11),
            Bounds=new Rectangle(28,521,622,32),DropDownHeight=300,BackColor=soft,ForeColor=white};
        list.SelectedIndexChanged+=(o,e)=>{
            var p=(Pattern)list.SelectedItem;preview.Selected=p;length.Text=p.Length+" мс";preview.Invalidate();
        };
        Controls.Add(list);
        list.DrawMode=DrawMode.OwnerDrawFixed;list.ItemHeight=25;
        list.DrawItem+=(o,e)=>{
            if(e.Index<0)return;
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using(var brush=new SolidBrush(selected?teal:soft))e.Graphics.FillRectangle(brush,e.Bounds);
            TextRenderer.DrawText(e.Graphics,list.Items[e.Index].ToString(),list.Font,e.Bounds,selected?bg:white,
                TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);
        };
        foreach(var p in Pattern.All.Values.OrderBy(p=>p.Title))list.Items.Add(p);
        list.SelectedItem=Pattern.All["laugh"];
        test=MakeButton("Проверить",28,653,146,true,()=>Interlocked.Exchange(ref engine.Demo,((Pattern)list.SelectedItem).Name));
        MakeButton("Проверить L2 · 5 с",184,653,205,false,()=>Interlocked.Exchange(ref engine.Demo,"lt"));
        MakeButton("Стоп",399,653,100,false,()=>Interlocked.Exchange(ref engine.Demo,"stop"));
        MakeButton("Свернуть",509,653,141,false,()=>WindowState=FormWindowState.Minimized);
        timer.Tick+=(o,e)=>{
            state.Text=engine.State;state.ForeColor=engine.Connected?teal:Color.SandyBrown;
            info.Text=engine.Info;last.Text="Последнее событие   /   "+engine.Event;
            warning.Text=engine.Warning;
            test.Enabled=engine.Connected&&s.Enabled;
            palette.Enabled=test.Enabled&&s.Light;
            int rgb=engine.CurrentColor;
            swatch.BackColor=rgb<0?bg:Color.FromArgb(255,Color.FromArgb(rgb));
            if(preview.Level!=engine.Peak){preview.Level=engine.Peak;preview.Invalidate();}
            if(dirty&&DateTime.Now>=due)Save();
        };
        ResumeLayout(true);
        int available=Screen.PrimaryScreen.WorkingArea.Height-45;
        if(available<ClientSize.Height){
            AutoScroll=true;AutoScrollMinSize=ClientSize;ClientSize=new Size(702,Math.Max(400,available));
        }
    }
    protected override void OnShown(EventArgs e){
        base.OnShown(e);worker=new Thread(engine.Run){IsBackground=true};worker.Start();timer.Start();
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        timer.Stop();engine.Stop=true;if(worker!=null)worker.Join(1500);
        Save();base.OnFormClosing(e);
    }
}
}
