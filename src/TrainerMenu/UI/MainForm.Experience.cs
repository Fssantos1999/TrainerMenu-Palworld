using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{

    private static float ExperienceRate(NumberStepper input, CheckBox maximum) =>
        maximum.Checked ? float.PositiveInfinity : (float)input.Value;

    private (float Player, float Team) GetExperienceRates()
    {
        var combinedExp = _experienceMultiplierSwitch.Checked
            ? ExperienceRate(_experienceMultiplierInput, _maximumExperience) : 1f;
        var playerRate = _playerExperienceSwitch.Checked ? ExperienceRate(_playerExperienceInput, _maximumPlayerExperience) : combinedExp;
        var teamRate = _partyExperienceSwitch.Checked ? ExperienceRate(_partyExperienceInput, _maximumPartyExperience) : combinedExp;
        return (playerRate, teamRate);
    }

    private Control BuildExperienceMultiplierPage()
    {
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Background };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, RowCount = 5, BackColor = Background, Margin = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var heading = PageHeading("PROGRESSÃO", "Multiplicador de EXP", "A taxa individual substitui a taxa geral para o personagem ou a equipe.");
        _experienceSummary.SetBounds(2, 81, 600, 22);
        _experienceSummary.ForeColor = Accent;
        _experienceSummary.TextAlign = ContentAlignment.MiddleLeft;
        _experienceSummary.AutoEllipsis = true;
        heading.SizeChanged += (_, _) => _experienceSummary.Width = Math.Max(1, heading.ClientSize.Width - 4);
        heading.Controls.Add(_experienceSummary);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        layout.Controls.Add(heading, 0, 0);

        AddRateCard(1, _experienceMultiplierSwitch, _experienceMultiplierInput, _maximumExperience);
        AddRateCard(2, _playerExperienceSwitch, _playerExperienceInput, _maximumPlayerExperience);
        AddRateCard(3, _partyExperienceSwitch, _partyExperienceInput, _maximumPartyExperience);

        _experienceMultiplierStatus.Text = "Conecte ao Palworld em mundo solo para ativar.";
        _experienceMultiplierStatus.Font = new Font("Segoe UI", 8.5F);
        _experienceMultiplierStatus.ForeColor = TextMuted;
        _experienceMultiplierStatus.Dock = DockStyle.Fill;
        _experienceMultiplierStatus.TextAlign = ContentAlignment.MiddleLeft;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.Controls.Add(_experienceMultiplierStatus, 0, 4);
        scroll.Controls.Add(layout);
        return scroll;

        void AddRateCard(int row, FeatureSwitch toggle, NumberStepper input, CheckBox maximum)
        {
            var card = new RoundedPanel
            {
                Dock = DockStyle.Fill, FillColor = Card, Radius = 16, Margin = new Padding(0, 0, 0, 8)
            };
            toggle.SetBounds(22, 10, 400, 48);
            card.SizeChanged += (_, _) => toggle.Width = Math.Max(1, card.ClientSize.Width - toggle.Left * 2);
            card.Controls.Add(toggle);
            input.SetBounds(22, 64, 190, 34);
            card.Controls.Add(input);
            var suffix = MakeLabel("× EXP", 9, FontStyle.Bold, TextMuted);
            suffix.SetBounds(222, 70, 55, 22);
            card.Controls.Add(suffix);
            maximum.Text = "Máximo por ganho";
            maximum.AccessibleName = $"EXP máxima: {toggle.AccessibleName ?? input.AccessibleName}";
            maximum.SetBounds(282, 64, 155, 34);
            maximum.ForeColor = TextMain;
            maximum.Font = new Font("Segoe UI", 9F);
            maximum.CheckedChanged += (_, _) =>
            {
                if (maximum.Checked && toggle.Enabled)
                    toggle.Checked = true;
                input.Enabled = toggle.Enabled && !maximum.Checked;
            };
            card.Controls.Add(maximum);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 116));
            layout.Controls.Add(card, 0, row);
        }
    }

}
