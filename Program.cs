using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;

namespace CtrlVexCalc
{
    // ================= AYARLAR (otomatik kaydedilir) =================
    public class Ayarlar
    {
        public bool Bilimsel { get; set; } = false;
        public bool Derece { get; set; } = true;
        public int EkranYukseklik { get; set; } = 170;   // Sonuç ekranının yüksekliği (sürükleyerek değişir)
        public int YaziBoyutu { get; set; } = 2;          // 1 küçük, 2 orta, 3 büyük, 4 çok büyük
        public int VurguRenk { get; set; } = Color.FromArgb(255, 149, 0).ToArgb();

        private static string Yol => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CtrlVexCalc", "ayarlar.json");

        public static Ayarlar Yukle()
        {
            try
            {
                if (File.Exists(Yol))
                    return JsonSerializer.Deserialize<Ayarlar>(File.ReadAllText(Yol)) ?? new Ayarlar();
            }
            catch { }
            return new Ayarlar();
        }

        public void Kaydet()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Yol)!);
                File.WriteAllText(Yol, JsonSerializer.Serialize(this));
            }
            catch { }
        }
    }

    // ================= RENK YARDIMCILARI =================
    static class Renk
    {
        public static Color Ton(Color c, int d) =>
            Color.FromArgb(c.A, Math.Clamp(c.R + d, 0, 255), Math.Clamp(c.G + d, 0, 255), Math.Clamp(c.B + d, 0, 255));

        public static Color Karistir(Color a, Color b, float t) =>
            Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));

        // Açık renklerde (ör. sarı) yazı siyah olsun
        public static Color UstundekiYazi(Color c) =>
            (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255 > 0.7 ? Color.Black : Color.White;

        public static GraphicsPath Yuvarlak(RectangleF r, float yaricap)
        {
            float d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // ================= MODERN TUŞ (yuvarlak, gölgeli, animasyonlu) =================
    class ModernTus : Control
    {
        public Color Taban = Color.FromArgb(48, 48, 48);
        public bool Gradyan;
        public int Yaricap = 14;

        private float hover, hoverHedef, flas, ripple = -1;
        private bool basili;
        private PointF ripNokta;
        private readonly System.Windows.Forms.Timer zaman = new() { Interval = 15 };

        public ModernTus()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);   // Hızlı basışlar çift tık sayılmasın
            SetStyle(ControlStyles.Selectable, false);
            Cursor = Cursors.Hand;
            zaman.Tick += (s, e) => Adim();
        }

        // Klavyeden basılınca tuşu "yaktır"
        public void Vur()
        {
            flas = 1;
            ripNokta = new PointF(Width / 2f, Height / 2f);
            ripple = 0;
            zaman.Start();
        }

        protected override void OnMouseEnter(EventArgs e) { hoverHedef = 1; zaman.Start(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hoverHedef = 0; basili = false; zaman.Start(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                basili = true;
                ripNokta = e.Location;
                ripple = 0;
                zaman.Start();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            basili = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        private void Adim()
        {
            bool devam = false;

            hover += (hoverHedef - hover) * 0.25f;
            if (Math.Abs(hoverHedef - hover) > 0.01f) devam = true; else hover = hoverHedef;

            if (flas > 0.01f) { flas *= 0.85f; devam = true; } else flas = 0;

            if (ripple >= 0)
            {
                ripple += 0.055f;
                if (ripple >= 1) ripple = -1; else devam = true;
            }

            if (!devam) zaman.Stop();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? BackColor);
            if (Width < 6 || Height < 6) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var r = new RectangleF(1, 1, Width - 3, Height - 4);

            // Gölge
            using (var golgeYol = Renk.Yuvarlak(new RectangleF(r.X, r.Y + 2.5f, r.Width, r.Height), Yaricap))
            using (var golge = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
                g.FillPath(golge, golgeYol);

            // Basılıyken 1 px aşağı insin
            var gr = new RectangleF(r.X, r.Y + (basili ? 1.5f : 0), r.Width, r.Height);
            Color c = Renk.Karistir(Taban, Renk.Ton(Taban, 30), Math.Max(hover, flas));
            if (basili) c = Renk.Ton(Taban, -22);

            using var yol = Renk.Yuvarlak(gr, Yaricap);
            using (Brush firca = Gradyan
                       ? new LinearGradientBrush(gr, Renk.Ton(c, 25), Renk.Ton(c, -25), 90f)
                       : new LinearGradientBrush(gr, Renk.Ton(c, 8), Renk.Ton(c, -6), 90f))
                g.FillPath(firca, yol);

            // Üstte ince parlama çizgisi + kenarlık
            using (var kenar = new Pen(Color.FromArgb(Gradyan ? 70 : 28, 255, 255, 255), 1f))
                g.DrawPath(kenar, yol);

            // Dalga (ripple) efekti
            if (ripple >= 0)
            {
                g.SetClip(yol);
                float rad = ripple * Math.Max(Width, Height) * 1.3f;
                int alfa = (int)((1 - ripple) * 85);
                using (var dalga = new SolidBrush(Color.FromArgb(alfa, 255, 255, 255)))
                    g.FillEllipse(dalga, ripNokta.X - rad, ripNokta.Y - rad, rad * 2, rad * 2);
                g.ResetClip();
            }

            TextRenderer.DrawText(g, Text, Font, Rectangle.Round(gr), ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) zaman.Dispose();
            base.Dispose(disposing);
        }
    }

    // ================= MOD ANAHTARI (kaydırmalı açma/kapama) =================
    class ModAnahtari : Control
    {
        public Color Vurgu = Color.Orange;
        public event EventHandler? Degisti;

        private bool acik;
        private float konum;
        private readonly System.Windows.Forms.Timer zaman = new() { Interval = 15 };

        public ModAnahtari()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            SetStyle(ControlStyles.Selectable, false);
            Size = new Size(46, 24);
            Cursor = Cursors.Hand;
            zaman.Tick += (s, e) =>
            {
                float hedef = acik ? 1 : 0;
                konum += (hedef - konum) * 0.3f;
                if (Math.Abs(hedef - konum) < 0.01f) { konum = hedef; zaman.Stop(); }
                Invalidate();
            };
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Acik
        {
            get => acik;
            set { if (acik == value) return; acik = value; zaman.Start(); Degisti?.Invoke(this, EventArgs.Empty); }
        }

        public void AnindaAyarla(bool deger) { acik = deger; konum = deger ? 1 : 0; Invalidate(); }

        protected override void OnClick(EventArgs e) { Acik = !Acik; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var ray = new RectangleF(1, 1, Width - 3, Height - 3);
            using (var yol = Renk.Yuvarlak(ray, ray.Height / 2))
            using (var firca = new SolidBrush(Renk.Karistir(Color.FromArgb(70, 70, 70), Vurgu, konum)))
                g.FillPath(firca, yol);

            float d = ray.Height - 6;
            float x = ray.X + 3 + konum * (ray.Width - 6 - d);
            using (var golge = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
                g.FillEllipse(golge, x, ray.Y + 4, d, d);
            g.FillEllipse(Brushes.White, x, ray.Y + 3, d, d);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) zaman.Dispose();
            base.Dispose(disposing);
        }
    }

    // ================= ANA PENCERE =================
    public class Form1 : Form
    {
        static readonly Color ArkaPlan = Color.FromArgb(18, 18, 18);
        static readonly Color GecmisArka = Color.FromArgb(24, 24, 24);
        static readonly Color RakamTus = Color.FromArgb(50, 50, 50);
        static readonly Color FonkTus = Color.FromArgb(36, 36, 36);
        static readonly Color BilimTus = Color.FromArgb(42, 42, 42);
        static readonly Color AcikGri = Color.FromArgb(150, 150, 150);

        static readonly (string Ad, Color Renk)[] TemaRenkleri =
        {
            ("Turuncu",  Color.FromArgb(255, 149, 0)),
            ("Mavi",     Color.FromArgb(10, 132, 255)),
            ("Yeşil",    Color.FromArgb(48, 209, 88)),
            ("Mor",      Color.FromArgb(175, 82, 222)),
            ("Kırmızı",  Color.FromArgb(255, 69, 58)),
            ("Pembe",    Color.FromArgb(255, 55, 95)),
            ("Turkuaz",  Color.FromArgb(0, 199, 190)),
            ("Sarı",     Color.FromArgb(255, 204, 0)),
        };

        const int UstBarH = 44, TusH = 280, BilimH = 165, AyiriciH = 8, EkranMin = 120, GecmisMin = 40;

        private readonly Ayarlar ayarlar = Ayarlar.Yukle();
        private readonly CultureInfo tr = new CultureInfo("tr-TR");
        private readonly Font gecmisKucukFont = new Font("Segoe UI", 9);
        private readonly Font gecmisBuyukFont = new Font("Segoe UI Semibold", 13);
        private readonly List<(ModernTus Tus, string Tur)> tumTuslar = new();
        private readonly Dictionary<string, ModernTus> tusHaritasi = new();

        private Label ekran = null!, islemEtiketi = null!, onizleme = null!;
        private Label standartYazi = null!, bilimselYazi = null!, aciYazi = null!;
        private ModAnahtari anahtar = null!;
        private SplitContainer bolme = null!;
        private ListBox gecmisListesi = null!;
        private TableLayoutPanel bilimselTablo = null!;
        private Button ayarBtn = null!;
        private ContextMenuStrip menu = null!;
        private ToolStripMenuItem aciMenu = null!;

        // ---- Hesap durumu ----
        private string girdi = "0";
        private double? birinciSayi = null;
        private string? bekleyenIslem = null;   // + − × ÷ ^
        private bool yeniSayiBasla = true;
        private bool operandVar = false;
        private string? hataMesaji = null;

        private record GecmisKaydi(string Ifade, double Sonuc);

        private Color Vurgu => Color.FromArgb(ayarlar.VurguRenk);

        public Form1()
        {
            ArayuzuOlustur();
            MenuOlustur();
            TemaUygula();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            bilimselTablo.Visible = ayarlar.Bilimsel;
            anahtar.AnindaAyarla(ayarlar.Bilimsel);
            ModYazilariGuncelle();

            ClientSize = new Size(340, UstBarH + ayarlar.EkranYukseklik + AyiriciH + 210 + TusH + (ayarlar.Bilimsel ? BilimH : 0));
            try
            {
                bolme.Panel1MinSize = GecmisMin;
                bolme.Panel2MinSize = EkranMin;
                int enFazla = Math.Max(GecmisMin, bolme.Height - EkranMin - bolme.SplitterWidth);
                bolme.SplitterDistance = Math.Clamp(bolme.Height - ayarlar.EkranYukseklik - bolme.SplitterWidth,
                    GecmisMin, enFazla);
            }
            catch { }
            MinimumBoyutAyarla();
            EkranYaz();
        }

        // =============== ARAYÜZ ===============
        private void ArayuzuOlustur()
        {
            Text = "CtrlVex Calc";
            ClientSize = new Size(340, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = ArkaPlan;
            ForeColor = Color.White;
            KeyPreview = true;
            KeyPress += Form1_KeyPress;

            // --- Üst bar: STANDART [anahtar] BİLİMSEL   DER      ⚙ ---
            var ustBar = new Panel { Dock = DockStyle.Top, Height = UstBarH, Padding = new Padding(12, 0, 6, 0) };
            var akis = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = ArkaPlan
            };
            standartYazi = ModYazisi("STANDART");
            bilimselYazi = ModYazisi("BİLİMSEL");
            standartYazi.Click += (s, e) => anahtar.Acik = false;
            bilimselYazi.Click += (s, e) => anahtar.Acik = true;

            anahtar = new ModAnahtari { Margin = new Padding(8, 10, 8, 0) };
            anahtar.Degisti += (s, e) =>
            {
                ayarlar.Bilimsel = anahtar.Acik;
                ayarlar.Kaydet();
                BilimselGoster();
            };

            aciYazi = new Label
            {
                AutoSize = true,
                Margin = new Padding(10, 13, 0, 0),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 8),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(45, 45, 45),
                Padding = new Padding(5, 1, 5, 1)
            };
            aciYazi.Click += (s, e) =>
            {
                ayarlar.Derece = !ayarlar.Derece;
                ayarlar.Kaydet();
                ModYazilariGuncelle();
            };

            akis.Controls.AddRange(new Control[] { standartYazi, anahtar, bilimselYazi, aciYazi });

            ayarBtn = new Button
            {
                Text = "⚙",
                Dock = DockStyle.Right,
                Width = 40,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = ArkaPlan,
                Font = new Font("Segoe UI Symbol", 13),
                TabStop = false,
                Cursor = Cursors.Hand
            };
            ayarBtn.FlatAppearance.BorderSize = 0;
            ayarBtn.FlatAppearance.MouseOverBackColor = FonkTus;
            ayarBtn.Click += (s, e) => menu.Show(ayarBtn, new Point(ayarBtn.Width, ayarBtn.Height), ToolStripDropDownDirection.BelowLeft);

            ustBar.Controls.Add(akis);
            ustBar.Controls.Add(ayarBtn);

            // --- Geçmiş (üst) + sonuç ekranı (alt), aradaki çizgi sürüklenebilir ---
            bolme = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterWidth = AyiriciH,
                FixedPanel = FixedPanel.Panel2,     // Pencere büyüyünce geçmiş büyüsün, sonuç ekranı sabit kalsın
                BackColor = Color.FromArgb(30, 30, 30),
                TabStop = false
            };
            bolme.Panel1.BackColor = GecmisArka;
            bolme.Panel2.BackColor = ArkaPlan;
            bolme.Paint += AyiriciCiz;
            bolme.SplitterMoved += (s, e) =>
            {
                ayarlar.EkranYukseklik = bolme.Panel2.Height;
                ayarlar.Kaydet();
                EkranYaz();
            };
            bolme.Panel2.Resize += (s, e) => EkranYaz();

            // Sonuç ekranı içeriği
            islemEtiketi = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = AcikGri,
                Padding = new Padding(0, 4, 14, 0)
            };
            onizleme = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI Semibold", 16),
                Padding = new Padding(0, 0, 14, 4)
            };
            ekran = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI Semibold", 40),
                ForeColor = Color.White,
                Padding = new Padding(0, 0, 10, 0)
            };
            bolme.Panel2.Controls.Add(ekran);
            bolme.Panel2.Controls.Add(onizleme);
            bolme.Panel2.Controls.Add(islemEtiketi);

            // Geçmiş içeriği
            var gecmisBaslik = new Panel { Dock = DockStyle.Top, Height = 30, Padding = new Padding(12, 2, 8, 2), BackColor = GecmisArka };
            var baslikYazi = new Label
            {
                Text = "GEÇMİŞ",
                Dock = DockStyle.Left,
                Width = 120,
                Font = new Font("Segoe UI Semibold", 9),
                ForeColor = AcikGri,
                TextAlign = ContentAlignment.MiddleLeft
            };
            var temizleBtn = new Button
            {
                Text = "Temizle",
                Dock = DockStyle.Right,
                Width = 70,
                FlatStyle = FlatStyle.Flat,
                ForeColor = AcikGri,
                BackColor = GecmisArka,
                Font = new Font("Segoe UI", 9),
                TabStop = false,
                Cursor = Cursors.Hand
            };
            temizleBtn.FlatAppearance.BorderSize = 0;
            temizleBtn.FlatAppearance.MouseOverBackColor = FonkTus;
            temizleBtn.Click += (s, e) => gecmisListesi.Items.Clear();
            gecmisBaslik.Controls.Add(baslikYazi);
            gecmisBaslik.Controls.Add(temizleBtn);

            gecmisListesi = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = GecmisArka,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 46,
                IntegralHeight = false,
                TabStop = false
            };
            gecmisListesi.DrawItem += GecmisCiz;
            gecmisListesi.DoubleClick += GecmistenSec;
            gecmisListesi.Resize += (s, e) => gecmisListesi.Invalidate();

            bolme.Panel1.Controls.Add(gecmisListesi);
            bolme.Panel1.Controls.Add(gecmisBaslik);

            // --- Tuşlar ---
            bilimselTablo = TusTablosu(3, BilimH, new Padding(8, 8, 8, 0), new[]
            {
                "√", "x²", "xʸ", "1/x",
                "sin", "cos", "tan", "π",
                "log", "ln", "n!", "e"
            });
            var tablo = TusTablosu(5, TusH, new Padding(8, 6, 8, 10), new[]
            {
                "C", "⌫", "%", "÷",
                "7", "8", "9", "×",
                "4", "5", "6", "−",
                "1", "2", "3", "+",
                "±", "0", ",", "="
            });

            // Sıra önemli: Fill önce; Bottom'da son eklenen en altta
            Controls.Add(bolme);
            Controls.Add(ustBar);
            Controls.Add(bilimselTablo);
            Controls.Add(tablo);
        }

        private Label ModYazisi(string metin) => new Label
        {
            Text = metin,
            AutoSize = true,
            Margin = new Padding(0, 14, 0, 0),
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI Semibold", 9.5f)
        };

        // Sürükleme çizgisinin ortasına tutma çubuğu çiz
        private void AyiriciCiz(object? sender, PaintEventArgs e)
        {
            var r = bolme.SplitterRectangle;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var tutamak = new RectangleF(r.X + r.Width / 2f - 22, r.Y + r.Height / 2f - 2, 44, 4);
            using var yol = Renk.Yuvarlak(tutamak, 2);
            using var firca = new SolidBrush(Color.FromArgb(95, 95, 95));
            e.Graphics.FillPath(firca, yol);
        }

        private TableLayoutPanel TusTablosu(int satir, int yukseklik, Padding bosluk, string[] tuslar)
        {
            var t = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = yukseklik,
                ColumnCount = 4,
                RowCount = satir,
                Padding = bosluk,
                BackColor = ArkaPlan
            };
            for (int i = 0; i < 4; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            for (int i = 0; i < satir; i++) t.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / satir));
            foreach (string s in tuslar) t.Controls.Add(TusOlustur(s));
            return t;
        }

        private ModernTus TusOlustur(string t)
        {
            string tur =
                t is "÷" or "×" or "−" or "+" ? "islem" :
                t == "=" ? "esit" :
                t is "C" or "⌫" or "%" or "±" ? "fonk" :
                (t.Length == 1 && (char.IsDigit(t[0]) || t == ",")) ? "rakam" : "bilim";

            float boyut = tur is "islem" or "esit" ? 17 : tur == "bilim" ? 11 : 14;
            var b = new ModernTus
            {
                Text = t,
                Dock = DockStyle.Fill,
                Margin = new Padding(4),
                Font = new Font("Segoe UI Semibold", boyut)
            };
            b.Click += (s, e) => TusaBasildi(t);
            tumTuslar.Add((b, tur));
            tusHaritasi[t] = b;
            return b;
        }

        // =============== TEMA ===============
        private void TemaUygula()
        {
            Color v = Vurgu, vy = Renk.UstundekiYazi(v);
            foreach (var (b, tur) in tumTuslar)
            {
                switch (tur)
                {
                    case "islem": b.Taban = v; b.ForeColor = vy; b.Gradyan = true; break;
                    case "esit": b.Taban = Renk.Ton(v, -30); b.ForeColor = vy; b.Gradyan = true; break;
                    case "fonk": b.Taban = FonkTus; b.ForeColor = v; b.Gradyan = false; break;
                    case "bilim": b.Taban = BilimTus; b.ForeColor = Color.FromArgb(215, 215, 215); b.Gradyan = false; break;
                    default: b.Taban = RakamTus; b.ForeColor = Color.White; b.Gradyan = false; break;
                }
                b.Invalidate();
            }
            anahtar.Vurgu = v;
            anahtar.Invalidate();
            onizleme.ForeColor = v;
            ModYazilariGuncelle();
            gecmisListesi.Invalidate();
            EkranYaz();
        }

        private void ModYazilariGuncelle()
        {
            standartYazi.ForeColor = ayarlar.Bilimsel ? AcikGri : Vurgu;
            bilimselYazi.ForeColor = ayarlar.Bilimsel ? Vurgu : AcikGri;
            aciYazi.Visible = ayarlar.Bilimsel;
            aciYazi.Text = ayarlar.Derece ? "DER" : "RAD";
        }

        // =============== MOD / BOYUT ===============
        private void BilimselGoster()
        {
            bool once = bilimselTablo.Visible;
            if (once == ayarlar.Bilimsel) { ModYazilariGuncelle(); return; }

            MinimumSize = Size.Empty;
            bilimselTablo.Visible = ayarlar.Bilimsel;
            if (WindowState == FormWindowState.Normal)
                Height += ayarlar.Bilimsel ? BilimH : -BilimH;

            ModYazilariGuncelle();
            MinimumBoyutAyarla();
        }

        private void MinimumBoyutAyarla()
        {
            int kenarlar = Height - ClientSize.Height;
            MinimumSize = new Size(320, kenarlar + UstBarH + EkranMin + AyiriciH + GecmisMin + TusH
                                        + (ayarlar.Bilimsel ? BilimH : 0));
        }

        // =============== AYARLAR MENÜSÜ ===============
        private void MenuOlustur()
        {
            var renderer = new KoyuMenuRenderer(() => Vurgu);
            menu = new ContextMenuStrip { Renderer = renderer, Font = new Font("Segoe UI", 10) };

            aciMenu = new ToolStripMenuItem("Açı birimi");
            aciMenu.DropDownItems.Add(Secenek("Derece", () => ayarlar.Derece, () => ayarlar.Derece = true));
            aciMenu.DropDownItems.Add(Secenek("Radyan", () => !ayarlar.Derece, () => ayarlar.Derece = false));

            var tema = new ToolStripMenuItem("Tema rengi");
            foreach (var (ad, renk) in TemaRenkleri)
            {
                int argb = renk.ToArgb();
                var oge = Secenek(ad, () => ayarlar.VurguRenk == argb, () => ayarlar.VurguRenk = argb);
                oge.Image = RenkKutusu(renk);
                tema.DropDownItems.Add(oge);
            }
            tema.DropDownItems.Add(new ToolStripSeparator());
            tema.DropDownItems.Add(Secenek("Özel renk...",
                () => Array.TrueForAll(TemaRenkleri, r => r.Renk.ToArgb() != ayarlar.VurguRenk),
                () =>
                {
                    using var dlg = new ColorDialog { Color = Vurgu, FullOpen = true };
                    if (dlg.ShowDialog(this) == DialogResult.OK) ayarlar.VurguRenk = dlg.Color.ToArgb();
                }));

            var yazi = new ToolStripMenuItem("Yazı boyutu");
            string[] boyutlar = { "Küçük", "Orta", "Büyük", "Çok büyük" };
            for (int i = 0; i < boyutlar.Length; i++)
            {
                int n = i + 1;
                yazi.DropDownItems.Add(Secenek(boyutlar[i], () => ayarlar.YaziBoyutu == n, () => ayarlar.YaziBoyutu = n));
            }

            menu.Items.AddRange(new ToolStripItem[] { tema, yazi, aciMenu });
            tema.DropDown.Renderer = renderer;
            yazi.DropDown.Renderer = renderer;
            aciMenu.DropDown.Renderer = renderer;

            menu.Opening += (s, e) =>
            {
                aciMenu.Enabled = ayarlar.Bilimsel;
                IsaretleriGuncelle(menu.Items);
            };
        }

        private ToolStripMenuItem Secenek(string ad, Func<bool> secili, Action yap)
        {
            var o = new ToolStripMenuItem(ad) { Tag = secili };
            o.Click += (s, e) =>
            {
                yap();
                ayarlar.Kaydet();
                TemaUygula();
            };
            return o;
        }

        private static void IsaretleriGuncelle(ToolStripItemCollection ogeler)
        {
            foreach (ToolStripItem i in ogeler)
            {
                if (i is not ToolStripMenuItem m) continue;
                if (m.Tag is Func<bool> f) m.Checked = f();
                IsaretleriGuncelle(m.DropDownItems);
            }
        }

        private static Bitmap RenkKutusu(Color c)
        {
            var bmp = new Bitmap(14, 14);
            using var g = Graphics.FromImage(bmp);
            g.Clear(c);
            return bmp;
        }

        // =============== TUŞ YÖNLENDİRME ===============
        private void KlavyedenBas(string t)
        {
            if (tusHaritasi.TryGetValue(t, out var b) && b.Visible) b.Vur();
            TusaBasildi(t);
        }

        private void TusaBasildi(string t)
        {
            hataMesaji = null;

            if (t.Length == 1 && char.IsDigit(t[0])) RakamEkle(t);
            else
            {
                switch (t)
                {
                    case ",": VirgulEkle(); break;
                    case "C": Temizle(); break;
                    case "⌫": GeriSil(); break;
                    case "±": IsaretDegistir(); break;
                    case "%": Yuzde(); break;
                    case "=": Esittir(); break;
                    case "xʸ": IslemSec("^"); break;
                    case "π": SabitGir(Math.PI); break;
                    case "e": SabitGir(Math.E); break;
                    case "+": case "−": case "×": case "÷": IslemSec(t); break;
                    default: TekliIslem(t); break;   // √ x² 1/x sin cos tan log ln n!
                }
            }
            OnizlemeGuncelle();
            EkranYaz();
        }

        // =============== GİRİŞ ===============
        private void RakamEkle(string r)
        {
            if (yeniSayiBasla || girdi == "0")
            {
                girdi = r;
                yeniSayiBasla = false;
            }
            else if (girdi.Replace(",", "").Replace("-", "").Length < 15)
            {
                girdi += r;
            }
            operandVar = true;
        }

        private void VirgulEkle()
        {
            if (yeniSayiBasla)
            {
                girdi = "0,";
                yeniSayiBasla = false;
            }
            else if (!girdi.Contains(','))
            {
                girdi += ",";
            }
            operandVar = true;
        }

        private void GeriSil()
        {
            if (yeniSayiBasla) return;
            string s = girdi[..^1];
            girdi = (s == "" || s == "-") ? "0" : s;
        }

        private void IsaretDegistir()
        {
            if (girdi == "0") return;
            girdi = girdi.StartsWith("-") ? girdi[1..] : "-" + girdi;
            operandVar = true;
        }

        private void SabitGir(double v)
        {
            Goster(v);
            operandVar = true;
        }

        private void Temizle()
        {
            birinciSayi = null;
            bekleyenIslem = null;
            girdi = "0";
            islemEtiketi.Text = "";
            yeniSayiBasla = true;
            operandVar = false;
        }

        private void Hata(string mesaj)
        {
            Temizle();
            hataMesaji = mesaj;
        }

        // =============== İŞLEMLER ===============
        private void IslemSec(string op)
        {
            if (birinciSayi.HasValue && bekleyenIslem != null && operandVar)
            {
                if (!Hesapla(out double ara)) return;
                birinciSayi = ara;
                Goster(ara);
            }
            else if (!birinciSayi.HasValue || bekleyenIslem == null)
            {
                birinciSayi = Mevcut();
            }

            bekleyenIslem = op;
            yeniSayiBasla = true;
            operandVar = false;
            islemEtiketi.Text = Bicimle(birinciSayi.Value) + " " + op;
        }

        private void Esittir()
        {
            if (!birinciSayi.HasValue || bekleyenIslem == null) return;

            string ifade = $"{Bicimle(birinciSayi.Value)} {bekleyenIslem} {Bicimle(Mevcut())} =";
            if (!Hesapla(out double sonuc)) return;

            islemEtiketi.Text = ifade;
            Goster(sonuc);
            birinciSayi = null;
            bekleyenIslem = null;
            operandVar = false;
            GecmiseEkle(ifade, sonuc);
        }

        private void Yuzde()
        {
            double deger = Mevcut();
            if (birinciSayi.HasValue && (bekleyenIslem == "+" || bekleyenIslem == "−"))
                Goster(birinciSayi.Value * deger / 100);
            else
                Goster(deger / 100);
            operandVar = true;
        }

        private void TekliIslem(string f)
        {
            double x = Mevcut();
            double rad = ayarlar.Derece ? x * Math.PI / 180 : x;
            string bx = Bicimle(x), der = ayarlar.Derece ? "°" : "";

            (double r, string ifade) = f switch
            {
                "√" => (Math.Sqrt(x), $"√({bx})"),
                "x²" => (x * x, $"({bx})²"),
                "1/x" => (1 / x, $"1/({bx})"),
                "sin" => (Math.Sin(rad), $"sin({bx}{der})"),
                "cos" => (Math.Cos(rad), $"cos({bx}{der})"),
                "tan" => (Math.Abs(Math.Cos(rad)) < 1e-12 ? double.NaN : Math.Tan(rad), $"tan({bx}{der})"),
                "log" => (Math.Log10(x), $"log({bx})"),
                "ln" => (Math.Log(x), $"ln({bx})"),
                "n!" => (Faktoriyel(x), $"{bx}!"),
                _ => (x, bx)
            };

            if (!Gecerli(r)) { Hata(f == "1/x" ? "Sıfıra bölünemez" : "Geçersiz giriş"); return; }
            if (Math.Abs(r) < 1e-12) r = 0;

            Goster(r);
            operandVar = true;

            if (bekleyenIslem == null)
            {
                islemEtiketi.Text = ifade + " =";
                GecmiseEkle(ifade + " =", r);
            }
            else
            {
                islemEtiketi.Text = $"{Bicimle(birinciSayi!.Value)} {bekleyenIslem} {ifade}";
            }
        }

        private static double Faktoriyel(double x)
        {
            if (x < 0 || x != Math.Floor(x) || x > 170) return double.NaN;
            double s = 1;
            for (int i = 2; i <= (int)x; i++) s *= i;
            return s;
        }

        private static double Uygula(double a, string? op, double b) => op switch
        {
            "+" => a + b,
            "−" => a - b,
            "×" => a * b,
            "÷" => a / b,
            "^" => Math.Pow(a, b),
            _ => b
        };

        private static bool Gecerli(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        private bool Hesapla(out double sonuc)
        {
            sonuc = Uygula(birinciSayi ?? 0, bekleyenIslem, Mevcut());
            if (Gecerli(sonuc)) return true;

            Hata(bekleyenIslem == "÷" ? "Sıfıra bölünemez" : "Tanımsız");
            return false;
        }

        // =============== ÖNİZLEME ===============
        private void OnizlemeGuncelle()
        {
            if (birinciSayi.HasValue && bekleyenIslem != null && operandVar)
            {
                double s = Uygula(birinciSayi.Value, bekleyenIslem, Mevcut());
                onizleme.Text = Gecerli(s) ? "= " + Bicimle(s) : "= Tanımsız";
            }
            else
            {
                onizleme.Text = "";
            }
        }

        // =============== GEÇMİŞ ===============
        private void GecmiseEkle(string ifade, double sonuc)
        {
            gecmisListesi.Items.Insert(0, new GecmisKaydi(ifade, sonuc));
            if (gecmisListesi.Items.Count > 100) gecmisListesi.Items.RemoveAt(100);
        }

        private void GecmisCiz(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var k = (GecmisKaydi)gecmisListesi.Items[e.Index];
            bool secili = (e.State & DrawItemState.Selected) != 0;

            using (var firca = new SolidBrush(secili ? RakamTus : GecmisArka))
                e.Graphics.FillRectangle(firca, e.Bounds);

            var bicim = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            var ust = new Rectangle(e.Bounds.X, e.Bounds.Y + 3, e.Bounds.Width - 14, 18);
            var alt = new Rectangle(e.Bounds.X, e.Bounds.Y + 20, e.Bounds.Width - 14, 24);

            TextRenderer.DrawText(e.Graphics, k.Ifade, gecmisKucukFont, ust, AcikGri, bicim);
            TextRenderer.DrawText(e.Graphics, Bicimle(k.Sonuc), gecmisBuyukFont, alt, secili ? Vurgu : Color.White, bicim);
        }

        private void GecmistenSec(object? sender, EventArgs e)
        {
            if (gecmisListesi.SelectedItem is GecmisKaydi k)
            {
                hataMesaji = null;
                Goster(k.Sonuc);
                operandVar = true;
                OnizlemeGuncelle();
                EkranYaz();
            }
        }

        // =============== SAYI BİÇİMİ ===============
        private double Mevcut() =>
            double.TryParse(girdi, NumberStyles.Float, tr, out double v) ? v : 0;

        private string Ham(double v) => v.ToString("G15", tr);

        private string Bicimle(double v) => Formatla(Ham(v));

        // Tam kısmı binlik noktalarla ayırır: 1250000,5 → 1.250.000,5
        private static string Formatla(string ham)
        {
            if (ham.Contains('E')) return ham;
            bool negatif = ham.StartsWith("-");
            string s = negatif ? ham[1..] : ham;
            int v = s.IndexOf(',');
            string tam = v >= 0 ? s[..v] : s;
            string kesir = v >= 0 ? s[v..] : "";

            var sb = new StringBuilder();
            for (int i = 0; i < tam.Length; i++)
            {
                if (i > 0 && (tam.Length - i) % 3 == 0) sb.Append('.');
                sb.Append(tam[i]);
            }
            return (negatif ? "-" : "") + sb + kesir;
        }

        private void Goster(double v)
        {
            girdi = Ham(v);
            yeniSayiBasla = true;
        }

        private float Olcek => ayarlar.YaziBoyutu switch { 1 => 0.8f, 3 => 1.2f, 4 => 1.4f, _ => 1f };

        // Ana sayıyı ve önizlemeyi yazar; yazı boyutlarını seçilen ölçeğe ve ekrana sığacak şekilde ayarlar
        private void EkranYaz()
        {
            if (ekran == null) return;
            string metin = hataMesaji ?? Formatla(girdi);
            ekran.Text = metin;

            // Önizleme (= sonuç)
            float onizlemeBoyut = 22 * Olcek;
            int onizlemeYukseklik = (int)(onizlemeBoyut * 2.1f);
            if (onizleme.Height != onizlemeYukseklik) onizleme.Height = onizlemeYukseklik;
            onizleme.Font = SigdirFont(onizleme.Text, onizlemeBoyut, onizleme.Width - 28, onizleme.Font);

            // Ana sayı
            float anaBoyut = Math.Clamp(ekran.Height * 0.42f, 20, 44) * Olcek;
            ekran.Font = SigdirFont(metin, anaBoyut, ekran.Width - 24, ekran.Font);
        }

        // Metin genişliğe sığana kadar yazıyı küçültür
        private static Font SigdirFont(string metin, float maks, int genislik, Font mevcut)
        {
            float boyut = maks;
            if (genislik > 40 && metin.Length > 0)
            {
                while (boyut > 12)
                {
                    using var f = new Font("Segoe UI Semibold", boyut);
                    if (TextRenderer.MeasureText(metin, f).Width <= genislik) break;
                    boyut -= 1.5f;
                }
            }
            return Math.Abs(mevcut.Size - boyut) < 0.1f ? mevcut : new Font("Segoe UI Semibold", boyut);
        }

        // =============== KOYU BAŞLIK ÇUBUĞU ===============
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int koyu = 1;
            DwmSetWindowAttribute(Handle, 20, ref koyu, sizeof(int));
        }

        // =============== KLAVYE ===============
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Enter: KlavyedenBas("="); return true;
                case Keys.Back: KlavyedenBas("⌫"); return true;
                case Keys.Escape: KlavyedenBas("C"); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Form1_KeyPress(object? sender, KeyPressEventArgs e)
        {
            char c = e.KeyChar;
            string? t =
                char.IsDigit(c) ? c.ToString() :
                c is ',' or '.' ? "," :
                c == '+' ? "+" :
                c == '-' ? "−" :
                c == '*' ? "×" :
                c == '/' ? "÷" :
                c == '%' ? "%" :
                c == '^' ? "xʸ" :
                c == '=' ? "=" : null;

            if (t == null) return;
            KlavyedenBas(t);
            e.Handled = true;
        }
    }

    // ================= KOYU MENÜ GÖRÜNÜMÜ =================
    class KoyuMenuRenkleri : ProfessionalColorTable
    {
        static readonly Color Arka = Color.FromArgb(32, 32, 32);
        static readonly Color Secili = Color.FromArgb(55, 55, 55);
        static readonly Color Cizgi = Color.FromArgb(60, 60, 60);

        public override Color ToolStripDropDownBackground => Arka;
        public override Color ImageMarginGradientBegin => Arka;
        public override Color ImageMarginGradientMiddle => Arka;
        public override Color ImageMarginGradientEnd => Arka;
        public override Color MenuBorder => Cizgi;
        public override Color MenuItemBorder => Secili;
        public override Color MenuItemSelected => Secili;
        public override Color MenuItemSelectedGradientBegin => Secili;
        public override Color MenuItemSelectedGradientEnd => Secili;
        public override Color SeparatorDark => Cizgi;
        public override Color SeparatorLight => Arka;
        public override Color CheckBackground => Arka;
        public override Color CheckSelectedBackground => Secili;
        public override Color CheckPressedBackground => Secili;
    }

    class KoyuMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly Func<Color> vurgu;

        public KoyuMenuRenderer(Func<Color> vurgu) : base(new KoyuMenuRenkleri())
        {
            this.vurgu = vurgu;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Color.White : Color.FromArgb(110, 110, 110);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Color.White;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            if (e.Item.Image != null)
            {
                var r = e.ImageRectangle;
                r.Inflate(2, 2);
                using var p = new Pen(Color.White, 2);
                e.Graphics.DrawRectangle(p, r);
            }
            else
            {
                TextRenderer.DrawText(e.Graphics, "✓", e.Item.Font, e.ImageRectangle, vurgu(),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    // ================= GİRİŞ NOKTASI =================
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }
}