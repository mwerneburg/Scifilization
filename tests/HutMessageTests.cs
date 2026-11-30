// CivOne tests
//
// The metal-deposits hut said "worth 50$": the DOS font drew $ as its gold coin, and ours draws
// a dollar sign. Gold in text is IconGlyphs.Gold, as in the Civipedia's maintenance lines
// (playtest, Nov 30 2026). The message box draws its lines into pictures as it is built, so the
// text cannot be read back from the queue; the source is checked instead, for every amount.

using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace CivOne.Tests
{
	public class HutMessageTests
	{
		[Fact]
		public void NoAmountOfGoldIsWrittenWithADollarSign()
		{
			string src = Path.Combine(Sim.RepoRoot(), "src");
			var dollar = new Regex(@"[0-9]\$""|""\$[0-9]");   // "50$" or "$50" in a string
			string[] hits = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories)
				.SelectMany(f => File.ReadAllLines(f).Select((line, i) => (f, i, line)))
				.Where(x => !x.line.TrimStart().StartsWith("//") && dollar.IsMatch(x.line))
				.Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}")
				.ToArray();
			Assert.Empty(hits);
		}
	}
}
