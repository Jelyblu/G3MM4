using System.Threading.Tasks;
using Godot;

namespace G3MM4.Game.Translation.Diagnostics
{
    /// <summary>The reconstruction shares the tiles: tap to move, and drops insert by X in the row nearest the pointer.</summary>
    public partial class DecoderFromCardCheck
    {
        private async Task ReconstructionTilesMove()
        {
            Card.Root.Visible = false; // the card sits above the reconstruction and would take the clicks
            await Frames(3);
            var bank = Reconstruction.BankZone;
            var answer = Reconstruction.AnswerZone;
            var tile = bank.GetTiles()[0];
            await Click(tile);
            await Frames(2);
            bool toAnswer = tile.GetParent() == answer;
            await Click(tile);
            await Frames(2);
            Check(toAnswer && tile.GetParent() == bank, "the reconstruction's tiles move between bank and answer with a tap too");

            for (int i = 0; i < 3; i++)
            {
                await Click(bank.GetTiles()[0]);
                await Frames(2);
            }
            await Frames(3);
            var placed = answer.GetTiles();
            var moving = bank.GetTiles()[0];
            Rect2 a = placed[0].GetGlobalRect(), b = placed[1].GetGlobalRect();
            // Between the first two tiles, 20 px above the row: inside the zone, outside the row's band.
            var point = new Vector2((a.GetCenter().X + b.GetCenter().X) / 2f, a.Position.Y - 20f);
            bool inside = answer.GetGlobalRect().HasPoint(point);
            await MouseDrag(moving, point);
            await Frames(2);
            Check(inside && moving.GetParent() == answer && answer.GetTiles().IndexOf(moving) == 1,
                  $"a drop above the answer row still inserts by X (index {answer.GetTiles().IndexOf(moving)}, point inside the zone: {inside})");
            Card.Root.Visible = true;
        }
    }
}
