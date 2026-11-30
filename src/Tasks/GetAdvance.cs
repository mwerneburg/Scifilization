// CivOne
//
// To the extent possible under law, the person who associated CC0 with
// CivOne has waived all copyright and related or neighboring rights
// to CivOne.
//
// You should have received a copy of the CC0 legalcode along with this
// work. If not, see <http://creativecommons.org/publicdomain/zero/1.0/>.

using System;
using CivOne.Advances;

namespace CivOne.Tasks
{
	internal class GetAdvance : GameTask
	{
		private readonly IAdvance _advance;
		private readonly Player _player;
		private readonly bool _human;
		private readonly string _how;
		
		private void CivilopediaClosed(object sender, EventArgs args)
		{
			EndTask();
		}
		
		public override void Run()
		{
			_player.AddAdvance(_advance);

			if (_player.CurrentResearch == _advance)
			{
				_player.CurrentResearch = null;
			}

			if (!_human)
			{
				EndTask();
				return;
			}

			if (_player.CurrentResearch is null)
			{
				GameTask.Enqueue(new TechSelect(_player));
			}

			Screens.Civilopedia civilopedia = new Screens.Civilopedia(_advance, discovered: true, how: _how);
			civilopedia.Closed += CivilopediaClosed;
			Common.AddScreen(civilopedia);
		}

		// `how` labels the page the human sees: "Traded", "Stolen"... Research has its own path
		// (ProcessScience) and is the only one that says "Discovered" (playtest, Nov 30 2026).
		public GetAdvance(Player player, IAdvance advance, string how)
		{
			_how = how;
			_advance = advance;
			_player = player;
			_human = (Human == player);
		}
	}
}