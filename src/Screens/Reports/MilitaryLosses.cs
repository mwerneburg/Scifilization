// CivOne
//
// To the extent possible under law, the person who associated CC0 with
// CivOne has waived all copyright and related or neighboring rights
// to CivOne.
//
// You should have received a copy of the CC0 legalcode along with this
// work. If not, see <http://creativecommons.org/publicdomain/zero/1.0/>.

using System;
using System.Linq;
using CivOne.Enums;
using CivOne.Graphics;

namespace CivOne.Screens.Reports
{
	// The Military Advisor's second page. It was an empty "MILITARY LOSSES" screen; it is now
	// the battle record: battles won and lost against every opponent (Game.BattleRecord), and
	// everyone we are at war with even before the first shot (the user, Dec 2026).
	internal class MilitaryLosses : BaseReport
	{
		internal static (string Name, int Won, int Lost, string Status, bool AtWar)[] Rows()
		{
			Game game = Game.Instance;
			Player human = game.HumanPlayer;
			int[] ids = game.BattleRecord.Keys
				.Concat(game.Players.Where(p => p != human && !p.IsDestroyed() && human.IsAtWar(p)).Select(p => p.Civilization.Id))
				.Distinct().ToArray();

			return ids.Select(id =>
				{
					Player? p = game.Players.FirstOrDefault(x => x.Civilization.Id == id);
					string name = p?.TribeNamePlural ?? Common.Civilizations.FirstOrDefault(c => c.Id == id)?.NamePlural ?? "Unknown";
					int[] r = game.BattleRecord.TryGetValue(id, out int[]? rec) ? rec : new int[2];
					bool barbarian = p is not null && game.PlayerNumber(p) == 0;
					bool war = p is not null && !barbarian && !p.IsDestroyed() && human.IsAtWar(p);
					string status = barbarian ? "" : p is null || p.IsDestroyed() ? "destroyed" : war ? "at war" : "at peace";
					return (Name: name, Won: r[0], Lost: r[1], Status: status, AtWar: war);
				})
				.OrderByDescending(r => r.Won + r.Lost).ThenBy(r => r.Name)
				.ToArray();
		}

		private static int TextW(string s) => Resources.GetTextSize(0, s).Width;

		public MilitaryLosses() : base("BATTLE RECORD", 4)
		{
			const int top = 32, gap = 16;
			int fh = Resources.GetFontHeight(0), rowH = fh + 3;
			var rows = Rows();

			if (rows.Length == 0)
			{
				this.DrawText("No battles fought yet, and no wars.", 0, CassetteTheme.INK_MID, Width / 2, top + 20, TextAlign.Center);
				return;
			}

			const string hName = "OPPONENT", hWon = "WON", hLost = "LOST", hStatus = "STATUS";
			int total(Func<(string Name, int Won, int Lost, string Status, bool AtWar), int> f) => rows.Sum(f);
			int nameW = Math.Max(TextW(hName), rows.Max(r => TextW(r.Name)));
			int numW = Math.Max(TextW(hLost), TextW($"{Math.Max(total(r => r.Won), total(r => r.Lost))}"));
			int statusW = Math.Max(TextW(hStatus), TextW("destroyed"));
			int xWon = nameW + gap + numW, xLost = xWon + gap + numW, xStatus = xLost + gap;
			int tableW = xStatus + statusW;
			int x = (Width - tableW) / 2;

			this.DrawText(hName, 0, CassetteTheme.INK_LOW, x, top)
				.DrawText(hWon, 0, CassetteTheme.INK_LOW, x + xWon, top, TextAlign.Right)
				.DrawText(hLost, 0, CassetteTheme.INK_LOW, x + xLost, top, TextAlign.Right)
				.DrawText(hStatus, 0, CassetteTheme.INK_LOW, x + xStatus, top)
				.FillRectangle(x, top + fh + 1, tableW, 1, CassetteTheme.BORDER);

			int y = top + fh + 4;
			int last = Height - 2 * rowH - 4;   // leave the totals row
			for (int i = 0; i < rows.Length; i++)
			{
				if (y > last)
				{
					this.DrawText($"and {rows.Length - i} more", 0, CassetteTheme.INK_LOW, x, y);
					y += rowH;
					break;
				}
				var r = rows[i];
				this.DrawText(r.Name, 0, CassetteTheme.INK_HIGH, x, y)
					.DrawText($"{r.Won}", 0, r.Won > 0 ? CassetteTheme.OK : CassetteTheme.INK_LOW, x + xWon, y, TextAlign.Right)
					.DrawText($"{r.Lost}", 0, r.Lost > 0 ? CassetteTheme.ALERT : CassetteTheme.INK_LOW, x + xLost, y, TextAlign.Right)
					.DrawText(r.Status, 0, r.AtWar ? CassetteTheme.ALERT : CassetteTheme.INK_MID, x + xStatus, y);
				y += rowH;
			}

			this.FillRectangle(x, y, tableW, 1, CassetteTheme.BORDER)
				.DrawText("TOTAL", 0, CassetteTheme.INK_MID, x, y + 3)
				.DrawText($"{total(r => r.Won)}", 0, CassetteTheme.INK_HIGH, x + xWon, y + 3, TextAlign.Right)
				.DrawText($"{total(r => r.Lost)}", 0, CassetteTheme.INK_HIGH, x + xLost, y + 3, TextAlign.Right);
		}
	}
}
