using System.ComponentModel;

namespace HRSystem
{
    public static class Theme
    {
        public static readonly Color Background = Color.FromArgb(244, 246, 250);
        public static readonly Color Primary = Color.FromArgb(31, 42, 68);
        public static readonly Color Accent = Color.FromArgb(46, 134, 171);
        public static readonly Color Success = Color.FromArgb(39, 174, 96);
        public static readonly Color Danger = Color.FromArgb(214, 69, 65);
        public static readonly Color Purple = Color.FromArgb(108, 92, 231);
        public static readonly Color TextColor = Color.FromArgb(40, 44, 52);
        public static readonly Color Muted = Color.FromArgb(110, 118, 135);

        private const string HeaderTag = "theme-header";
        public const int HeaderHeight = 70;

        public static void Apply(Form form)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

            form.BackColor = Background;
            form.Font = new Font("Segoe UI", 10F);
            StyleChildren(form);
        }

        // هيدر موحد: بينزّل كل محتوى الفورم تحته تلقائياً ويكبّر الفورم
        public static void AddHeader(Form form, string title, string subtitle)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            if (form.Controls.OfType<Panel>().Any(p => (p.Tag as string) == HeaderTag)) return;

            var saved = form.Controls.Cast<Control>().Select(c => (Ctl: c, Anc: c.Anchor)).ToList();
            foreach (var item in saved)
            {
                item.Ctl.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                item.Ctl.Top += HeaderHeight;
            }
            form.ClientSize = new Size(form.ClientSize.Width, form.ClientSize.Height + HeaderHeight);
            foreach (var item in saved) item.Ctl.Anchor = item.Anc;

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = HeaderHeight,
                BackColor = Primary,
                Tag = HeaderTag
            };
            header.Controls.Add(new Label
            {
                Text = title,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(22, 8)
            });
            header.Controls.Add(new Label
            {
                Text = subtitle,
                ForeColor = Color.FromArgb(190, 200, 220),
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 9.5F),
                AutoSize = true,
                Location = new Point(25, 43)
            });
            form.Controls.Add(header);
        }

        private static void StyleChildren(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c.Tag is string tag && tag == HeaderTag) continue;

                switch (c)
                {
                    case Button b: StyleButton(b); break;
                    case DataGridView g: StyleGrid(g); break;
                    case TextBox t: t.BorderStyle = BorderStyle.FixedSingle; break;
                    case ListBox lb:
                        lb.BorderStyle = BorderStyle.FixedSingle;
                        lb.Font = new Font("Consolas", 9.5F);
                        break;
                    case DateTimePicker d: d.Format = DateTimePickerFormat.Short; break;
                    case Label l: l.ForeColor = TextColor; break;
                }
                if (c.HasChildren) StyleChildren(c);
            }
        }

        private static void StyleButton(Button b)
        {
            string t = b.Text.ToLower();
            Color color = Accent;

            if (t.Contains("delete") || t.Contains("reject") || t.Contains("stop") ||
                t.Contains("disconnect") || t.Contains("exit") || t.Contains("cancel"))
                color = Danger;
            else if (t.Contains("add") || t.Contains("approve") || t.Contains("submit") ||
                     t.Contains("start") || t.Contains("connect") || t.Contains("send") ||
                     t.Contains("broadcast"))
                color = Success;

            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(color, 0.15f);
            b.BackColor = color;
            b.ForeColor = Color.White;
            b.Cursor = Cursors.Hand;
            b.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        }

        private static void StyleGrid(DataGridView g)
        {
            g.EnableHeadersVisualStyles = false;
            g.BorderStyle = BorderStyle.None;
            g.BackgroundColor = Color.White;
            g.GridColor = Color.FromArgb(225, 230, 238);
            g.RowHeadersVisible = false;
            g.RowTemplate.Height = 30;
            g.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);

            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 38;
            g.ColumnHeadersDefaultCellStyle.BackColor = Primary;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Primary;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            g.DefaultCellStyle.SelectionBackColor = Accent;
            g.DefaultCellStyle.SelectionForeColor = Color.White;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(238, 242, 248);
        }
    }
}