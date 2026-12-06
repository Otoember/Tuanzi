namespace Tuanzi;

internal sealed partial class Dashboard
{
    private Font? _journalBody;
    private Font? _journalTitle;
    private Font? _journalDate;

    private void ShowDiary()
    {
        var body = _journalBody ??= DiaryFont(20);
        var title = _journalTitle ??= DiaryFont(25);
        var dateNumber = _journalDate ??= DiaryFont(45);
        var date = DateTime.Today;
        var limit = _game.Content.Balance.MemoLimit;
        var memo = _memoInput ??= CreateDiaryEditor(body, limit);
        const int dateColumnWidth = 28;

        var inset = Px(8);
        var notebook = new NotebookSpread(inset)
        {
            ColumnCount = 2, RowCount = 1, Dock = DockStyle.Top, AutoSize = false, Height = Px(252),
            Padding = new Padding(inset), Margin = new Padding(0, 0, 0, Px(15)), Name = "DiaryNotebook"
        };
        notebook.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, dateColumnWidth));
        notebook.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100 - dateColumnWidth));
        notebook.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var topMargin = inset * 3 + 2;
        var rightMargin = Px(11);
        var leftPage = new NotebookLeftPage(inset, rightMargin)
        {
            ColumnCount = 1, RowCount = 4, Dock = DockStyle.Fill,
            Margin = new Padding(inset, topMargin, rightMargin, inset),
            Padding = new Padding(Math.Max(0, Px(20) - inset), Math.Max(0, Px(38) - topMargin), 0, Math.Max(0, Px(16) - inset))
        };
        for (var i = 0; i < 3; i++) leftPage.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        leftPage.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        leftPage.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var monthLabel = TextLabel(date.ToString("yyyy.MM"), _productText, NotebookSpread.Ink);
        monthLabel.BackColor = NotebookSpread.LeftPaper;
        leftPage.Controls.Add(monthLabel, 0, 0);
        var dayLabel = TextLabel(date.Day.ToString("00"), dateNumber, NotebookSpread.Ink);
        dayLabel.BackColor = NotebookSpread.LeftPaper;
        dayLabel.Margin = new Padding(0, 0, 0, Px(2));
        leftPage.Controls.Add(dayLabel, 0, 1);
        var weekLabel = TextLabel(date.ToString("dddd", System.Globalization.CultureInfo.GetCultureInfo("zh-CN")),
            Small, Muted);
        weekLabel.BackColor = NotebookSpread.LeftPaper;
        leftPage.Controls.Add(weekLabel, 0, 2);
        var count = TextLabel("", _productText, Muted);
        count.Name = "DiaryCharacterCount";
        count.BackColor = NotebookSpread.LeftPaper;
        count.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
        leftPage.Controls.Add(count, 0, 3);
        void RefreshCount(object? sender, EventArgs e) => count.Text = $"{memo.TextLength} / {limit} 字";
        RefreshCount(null, EventArgs.Empty);
        memo.TextChanged += RefreshCount;
        count.Disposed += (_, _) => memo.TextChanged -= RefreshCount;
        notebook.Controls.Add(leftPage, 0, 0);

        var rightPage = new HomeLayout
        {
            ColumnCount = 1, RowCount = 3, Dock = DockStyle.Fill,
            Margin = new Padding(Px(22), 1, 1, 1), BackColor = NotebookSpread.Paper,
            Padding = new Padding(Px(6), Px(17) - 1, Px(18) - 1, Px(13) - 1)
        };
        rightPage.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightPage.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rightPage.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightPage.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var caption = TextLabel("记下今天", title, NotebookSpread.Ink);
        caption.Margin = new Padding(0, 0, 0, Px(11));
        rightPage.Controls.Add(caption, 0, 0);
        rightPage.Controls.Add(memo, 0, 1);
        var save = MakeButton("保存这条日记", () =>
        {
            if (_run(() => _game.SaveMemo(memo.Text)).Success) memo.Clear();
        }, primary: true);
        save.Anchor = AnchorStyles.Right;
        save.Margin = new Padding(0, Px(7), 0, 0);
        rightPage.Controls.Add(save, 0, 2);
        notebook.Controls.Add(rightPage, 1, 0);
        Add(notebook);

        var history = _game.State.Diary;
        if (history.Count == 0)
        {
            Add(Card("日记还是空的", "探索、成就和你写下的记录会出现在这里。"));
            return;
        }
        var entries = history.AsEnumerable().Reverse();
        if (!_showMoreEntries) entries = entries.Take(18);
        foreach (var day in entries.GroupBy(entry => entry.At.ToLocalTime().Date))
        {
            var heading = TextLabel(day.Key.ToString("yyyy 年 M 月 d 日"), title, NotebookSpread.Ink);
            heading.Margin = new Padding(Px(4), Px(5), 0, Px(8));
            Add(heading);
            var page = Surface(2, 15, NotebookSpread.Paper);
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(61)));
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var initialLineWidth = Math.Max(Px(80), ContentBodyWidth - page.Padding.Horizontal - Px(61));
            var lines = new List<Label>();
            var index = 0;
            foreach (var entry in day)
            {
                var time = TextLabel(entry.At.ToLocalTime().ToString("HH:mm"), _productText, Muted);
                time.BackColor = NotebookSpread.Paper;
                time.Margin = new Padding(0, Px(5), 0, Px(9));
                var line = TextLabel(entry.Text, body, NotebookSpread.Ink);
                line.BackColor = NotebookSpread.Paper;
                line.Margin = new Padding(0, 0, 0, Px(10));
                line.MaximumSize = new Size(initialLineWidth, 0);
                lines.Add(line);
                page.Controls.Add(time, 0, index);
                page.Controls.Add(line, 1, index++);
            }
            page.SizeChanged += (_, _) =>
            {
                var maxWidth = Math.Max(Px(80), page.ClientSize.Width - page.Padding.Horizontal - Px(61));
                if (lines.Count == 0 || lines[0].MaximumSize.Width == maxWidth) return;
                page.SuspendLayout();
                try
                {
                    var max = new Size(maxWidth, 0);
                    foreach (var line in lines) line.MaximumSize = max;
                }
                finally { page.ResumeLayout(true); }
            };
            Add(page);
        }
        if (!_showMoreEntries && history.Count > 18)
            Add(MakeButton("查看较早记录", () => { _showMoreEntries = true; Rebuild(); }, primary: false));
    }

    private TextBox CreateDiaryEditor(Font body, int limit)
    {
        var editor = new TextBox
        {
            Multiline = true, Dock = DockStyle.Fill, MaxLength = limit, AcceptsReturn = true,
            Name = "DiaryEntry", AccessibleName = "日记草稿", Font = body,
            BackColor = NotebookSpread.Paper, ForeColor = NotebookSpread.Ink, BorderStyle = BorderStyle.None,
            Margin = Padding.Empty
        };
        void UpdateScrollBar(object? sender, EventArgs e)
        {
            if (editor.ClientSize.Width < 1 || editor.ClientSize.Height < 1) return;
            var preferred = TextRenderer.MeasureText(editor.Text, body, new Size(editor.ClientSize.Width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
            var mode = preferred.Height > editor.ClientSize.Height ? ScrollBars.Vertical : ScrollBars.None;
            if (editor.ScrollBars == mode) return;
            var start = editor.SelectionStart;
            var length = editor.SelectionLength;
            editor.ScrollBars = mode;
            editor.Select(start, length);
        }
        editor.TextChanged += UpdateScrollBar;
        editor.SizeChanged += UpdateScrollBar;
        return editor;
    }

    private Font DiaryFont(int pixels)
    {
        foreach (var family in new[] { "KaiTi", "STKaiti", "FangSong" })
        {
            var font = new Font(family, Px(pixels), FontStyle.Regular, GraphicsUnit.Pixel);
            using var resolved = font.FontFamily;
            if (resolved.GetName(1033).Equals(family, StringComparison.OrdinalIgnoreCase)) return font;
            font.Dispose();
        }
        return MakeFont(pixels);
    }
}
