namespace Tuanzi;

internal sealed partial class Dashboard
{
    private void ShowSettings()
    {
        var redeemPanel = Surface(1, 20);
        redeemPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        redeemPanel.Controls.Add(TextLabel("兑换礼包", Heading), 0, 0);
        redeemPanel.Controls.Add(TextLabel("兑换码可以领取金币、物品或团子壁纸。", Small, Muted), 0, 1);
        var fieldLabel = TextLabel("兑换码", _productText, Brand);
        fieldLabel.Margin = new Padding(0, Px(9), 0, Px(3));
        redeemPanel.Controls.Add(fieldLabel, 0, 2);
        var form = new HomeLayout
        {
            ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Margin = Padding.Empty, BackColor = PanelColor
        };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var input = Surface(1, 8, PanelColor);
        input.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        input.Margin = new Padding(0, 0, Px(9), 0);
        var code = new TextBox
        {
            Name = "RedeemCode", AccessibleName = "兑换码", PlaceholderText = "输入兑换码", MaxLength = 64,
            Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = PanelColor, ForeColor = Ink,
            Margin = Padding.Empty
        };
        void Redeem()
        {
            string? path = null;
            if (_game.Content.FindPromoCode(code.Text) is { Wallpapers: true })
            {
                using var dialog = new SaveFileDialog
                {
                    Title = "保存三张团子壁纸", FileName = "团子壁纸.zip", Filter = "ZIP 压缩包 (*.zip)|*.zip",
                    DefaultExt = "zip", InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
                };
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                path = dialog.FileName;
            }
            if (_run(() => _game.RedeemCode(code.Text, path)).Success) code.Clear();
            code.Focus();
        }
        code.KeyDown += (_, key) =>
        {
            if (key.KeyCode != Keys.Enter) return;
            key.SuppressKeyPress = true;
            Redeem();
        };
        input.Controls.Add(code);
        form.Controls.Add(input, 0, 0);
        var redeem = MakeButton("兑换", Redeem, primary: true);
        redeem.MinimumSize = new Size(Px(84), Px(35));
        redeem.Margin = Padding.Empty;
        redeem.Anchor = AnchorStyles.Right;
        form.Controls.Add(redeem, 1, 0);
        redeemPanel.Controls.Add(form, 0, 3);
        Add(redeemPanel);

        Add(HeadingLabel("存档管理"));
        var reset = MakeButton("重置进度…", () =>
        {
            var confirm = MessageBox.Show(this, "确认重置金币、背包、好感、成就和陪伴日记？", "确认重置进度",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (confirm != DialogResult.Yes) return;
            if (_run(_game.ResetProgress).Success) _memoInput?.Clear();
        }, primary: false);
        reset.BackColor = Rose;
        reset.ForeColor = Danger;
        reset.Outline = Color.Transparent;
        Add(Card("重置养成记录", "金币、背包、好感、成就和陪伴日记将恢复初始状态。原存档会另存一份备份。", reset));
    }
}
