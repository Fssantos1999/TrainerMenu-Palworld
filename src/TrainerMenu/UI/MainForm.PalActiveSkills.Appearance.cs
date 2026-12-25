namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    // Applied after the programmatically constructed page. Visual properties only.
    private void ApplyAttackPageAppearance(Control page)
    {
        var field = DarkAmber.Raised;
        var border = DarkAmber.Outline;
        var hover = DarkAmber.Hover;
        foreach (var control in Descendants(page))
        {
            if (control is RoundedPanel card)
            {
                card.Radius = 12;
                card.Padding = new Padding(18, 16, 18, 16);
            }
            if (control is PremiumButton button)
            {
                button.FlatStyle = FlatStyle.Flat;
                button.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                button.BorderWidth = 1;
                button.BorderColor = border;
                button.BackColor = field;
                button.ForeColor = TextMain;
                button.HoverColor = hover;
            }
        }

        foreach (var combo in _activeSkillSlots.Append(_activeSkillPalSelector))
        {
            combo.BackColor = field;
            combo.ForeColor = TextMain;
            combo.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            combo.FlatStyle = FlatStyle.Flat;
        }
        _activeSkillProfileName.BackColor = field;
        _activeSkillProfileName.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
        _activeSkillProfileName.BorderStyle = BorderStyle.FixedSingle;
        _profileHeading.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _activeSkillProfiles.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
        _activeSkillProfiles.BorderStyle = BorderStyle.None;
        _activeSkillStatus.Padding = new Padding(4, 0, 4, 0);
        _applySelectedActiveSkills.BackColor = Accent;
        _applySelectedActiveSkills.ForeColor = DarkAmber.Canvas;
        _applySelectedActiveSkills.BorderColor = Accent;
        _applySelectedActiveSkills.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _applySelectedActiveSkills.HoverColor = DarkAmber.Highlight;
    }

    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (var descendant in Descendants(child))
                yield return descendant;
        }
    }
}
