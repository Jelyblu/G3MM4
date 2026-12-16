using G3MM4.Game.Cases;
using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Lobby.UI
{
    /// <summary>
    /// The Lobby's case file: cover, title, briefing, status and the enter button's label. A locked
    /// case shows a darkened cover and its teaser instead of the briefing, so the player sees
    /// something is waiting without learning what it is.
    /// </summary>
    [GlobalClass]
    public partial class LobbyCaseFileView : Node
    {
        [Export] public TextureRect Cover { get; set; }
        [Export] public Control LockedMark { get; set; }
        [Export] public Label Title { get; set; }
        /// <summary>RichTextLabel because a locked case's teaser is in italics (BBCode).</summary>
        [Export] public RichTextLabel Briefing { get; set; }
        [Export] public Label Status { get; set; }
        [Export] public BaseButton EnterButton { get; set; }
        [Export] public Label EnterLabel { get; set; }
        [Export] public Color LockedCoverTint { get; set; } = new(0.22f, 0.2f, 0.3f, 1f);

        public void ShowEmpty()
        {
            SetCover(null, false);
            Set(Title, LobbyCaseFileText.EmptyTitle);
            if (Briefing != null) Briefing.Text = "";
            Set(Status, "");
            Set(EnterLabel, LobbyCaseFileText.EmptyEnterLabel);
            if (EnterButton != null) EnterButton.Disabled = true;
        }

        public void Show(CaseData data, CaseAvailability availability, string missing, string ending)
        {
            bool locked = availability == CaseAvailability.Locked;
            SetCover(data.CoverArt, locked);
            Set(Title, locked ? LobbyCaseFileText.LockedTitle : data.Title);
            // Briefings are world text, shown as written: escape BBCode so a "[" never turns into a tag.
            if (Briefing != null)
                Briefing.Text = locked ? LobbyCaseFileText.Teaser(data.LockedTeaser) : EscapeBbcode(data.Briefing);
            Set(Status, LobbyCaseFileText.Status(availability, missing, ending));
            Set(EnterLabel, LobbyCaseFileText.EnterLabel(availability));
            if (EnterButton != null) EnterButton.Disabled = locked;
        }

        private void SetCover(Texture2D texture, bool locked)
        {
            if (Cover != null)
            {
                Cover.Texture = texture;
                Cover.Visible = texture != null;
                Cover.SelfModulate = locked ? LockedCoverTint : Colors.White;
            }
            if (LockedMark != null) LockedMark.Visible = locked;
        }

        internal static string EscapeBbcode(string text) => (text ?? "").Replace("[", "[lb]");

        private static void Set(Label label, string text)
        {
            if (label != null) label.Text = text;
        }
    }
}
