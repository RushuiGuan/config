using System.IO;
using Xunit;

namespace Albatross.Config.UnitTest {
	public class ApplicationPath_GetInstalledUserMode {
		[Theory]
		[InlineData(null, null)] // no file
		[InlineData("""{ "userMode": true }""", true)]
		[InlineData("""{ "userMode": false }""", false)]
		[InlineData("""{ "userMode": true, "other": 1 }""", true)]
		[InlineData("""{ }""", null)]
		[InlineData("""{ "userMode": null }""", null)]
		[InlineData("""{ "userMode": "true" }""", null)] // a string, not true or false
		[InlineData("[]", null)]
		[InlineData("not json", null)]
		[InlineData("", null)]
		public void ReadsUserMode(string? content, bool? expected) {
			var directory = Directory.CreateTempSubdirectory("albatross-config-");
			try {
				if (content != null) {
					File.WriteAllText(Path.Join(directory.FullName, ApplicationPath.InstallFileName), content);
				}
				Assert.Equal(expected, ApplicationPath.GetInstalledUserMode(directory.FullName));
			} finally {
				directory.Delete(true);
			}
		}
	}
}
