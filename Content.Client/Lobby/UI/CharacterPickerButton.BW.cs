namespace Content.Client.Lobby.UI;

public sealed partial class CharacterPickerButton
{
    public void SetBalance(string? text)
    {
        BalanceLabel.Text = text;
        BalanceLabel.Visible = text != null;
    }
}
