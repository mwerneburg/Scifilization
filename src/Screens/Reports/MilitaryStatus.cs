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
using CivOne.Units;

namespace CivOne.Screens.Reports
{
	// One row per unit type you field or are building. It was laid out for the DOS 320x200
	// screen: 9px rows with the 16px icons staggered left and right so they could overlap,
	// and every column at a fixed pixel. On today's larger canvas it read as crowded (the
	// user, Dec 2026). Rows are now a full icon tall under column headings, and the table
	// wraps into side-by-side groups when the window is wide. A canvas too small for that
	// drops the icons and keeps text rows.
	internal class MilitaryStatus : BaseReport
	{
		private const int Top = 30;           // below BaseReport's header band
		private const int FullRow = 18;       // a 16px icon and a pixel either side
		private const int MinRow = 9;         // a text row; no icon below FullRow
		private const int Gap = 12;           // between columns, and between groups

		// How many side-by-side groups, and how tall a row, for n rows in the space below the
		// header. Full rows if any number of groups that fit across allows them; otherwise as
		// many groups as fit, compressed.
		internal static (int groups, int rowH) Layout(int n, int groupW, int width, int height)
		{
			int avail = height - Top - Resources.GetFontHeight(0) - 6;
			int maxGroups = Math.Max(1, width / groupW);
			for (int g = 1; g <= maxGroups; g++)
				if ((n + g - 1) / g * FullRow <= avail) return (g, FullRow);
			int rows = (n + maxGroups - 1) / maxGroups;
			return (maxGroups, Math.Max(MinRow, rows == 0 ? FullRow : avail / rows));
		}

		private static int TextW(string s) => Resources.GetTextSize(0, s).Width;

		public MilitaryStatus() : base("MILITARY STATUS", 1)
		{
			byte player = Game.PlayerNumber(Human);

			IUnit[] units = Game.GetUnits().Where(u => u.Owner == player && u.Home is not null).ToArray();
			IUnit[] production = Game.GetCities().Where(c => c.Owner == player).Where(c => (c.CurrentProduction is IUnit)).Select(c => (IUnit)c.CurrentProduction).ToArray();

			IUnit[] types = Reflect.GetUnits()
				.Where(t => units.Any(u => u.Type == t.Type) || production.Any(u => u.Type == t.Type))
				.ToArray();

			if (types.Length == 0)
			{
				this.DrawText("No units in the field or in production.", 0, CassetteTheme.INK_MID, Width / 2, Top + 20, TextAlign.Center);
				return;
			}

			// Columns sized to what they hold, measured, not guessed.
			const string hUnit = "UNIT", hStats = "A/D/M", hActive = "ACTIVE", hBuild = "BUILDING";
			string Stats(IUnit t) => $"{t.Attack}/{t.Defense}/{t.Move}";
			const int icon = 20;
			int nameW  = Math.Max(TextW(hUnit), types.Max(t => TextW(t.Name)));
			int statsW = Math.Max(TextW(hStats), types.Max(t => TextW(Stats(t))));
			int activeW = TextW(hActive), buildW = TextW(hBuild);
			int xName = icon, xStats = xName + nameW + Gap, xActive = xStats + statsW + Gap, xBuild = xActive + activeW + Gap;
			int groupW = xBuild + buildW + Gap;

			var (groups, rowH) = Layout(types.Length, groupW, Width, Height);
			int perGroup = (types.Length + groups - 1) / groups;
			bool icons = rowH >= FullRow;
			int left = (Width - (groups * groupW - Gap)) / 2;
			int fh = Resources.GetFontHeight(0);
			int rowsTop = Top + fh + 4;

			for (int g = 0; g < groups; g++)
			{
				int gx = left + g * groupW;
				this.DrawText(hUnit, 0, CassetteTheme.INK_LOW, gx + xName, Top + 1)
					.DrawText(hStats, 0, CassetteTheme.INK_LOW, gx + xStats, Top + 1)
					.DrawText(hActive, 0, CassetteTheme.INK_LOW, gx + xActive + activeW, Top + 1, TextAlign.Right)
					.DrawText(hBuild, 0, CassetteTheme.INK_LOW, gx + xBuild + buildW, Top + 1, TextAlign.Right)
					.FillRectangle(gx, Top + fh + 2, groupW - Gap, 1, CassetteTheme.BORDER);
			}

			for (int i = 0; i < types.Length; i++)
			{
				IUnit unit = types[i];
				int g = i / perGroup, r = i % perGroup;
				int gx = left + g * groupW;
				int y = rowsTop + r * rowH;
				int ty = y + (rowH - fh) / 2;

				int active = units.Count(u => u.Type == unit.Type);
				int inProduction = production.Count(u => u.Type == unit.Type);

				if (icons) this.AddLayer(unit.ToBitmap(player, false), gx + 1, y + 1);
				this.DrawText(unit.Name, 0, CassetteTheme.INK_HIGH, gx + xName, ty)
					.DrawText(Stats(unit), 0, CassetteTheme.INK_MID, gx + xStats, ty);
				if (active > 0)
					this.DrawText($"{active}", 0, CassetteTheme.PHOS_DIM, gx + xActive + activeW, ty, TextAlign.Right);
				if (inProduction > 0)
					this.DrawText($"{inProduction}", 0, CassetteTheme.OK, gx + xBuild + buildW, ty, TextAlign.Right);
			}
		}
	}
}
