namespace Content.Client.Lobby.UI;

public sealed partial class LobbyCharacterPreviewPanel
{
    public void SetBalance(string? text)
    {
        Balance.Text = text;
        Balance.Visible = text != null;
    }
}
