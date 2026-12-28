using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using Xunit;

namespace Albatross.Config.UnitTest {
	public class ApplicationPath_Constructor {
		private readonly string[] subFolders = ["mycompany", "myapp"];
		private const string sectionKey = "myapp";
		private const string subSectionKey = "paths";

		private void ClearEnvOverrides() {
			Environment.SetEnvironmentVariable($"{sectionKey}__dataRoot", null);
			Environment.SetEnvironmentVariable($"{sectionKey}__configRoot", null);
			Environment.SetEnvironmentVariable($"{sectionKey}__logRoot", null);
			Environment.SetEnvironmentVariable($"{sectionKey}__{subSectionKey}__dataRoot", null);
			Environment.SetEnvironmentVariable($"{sectionKey}__{subSectionKey}__configRoot", null);
			Environment.SetEnvironmentVariable($"{sectionKey}__{subSectionKey}__logRoot", null);
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void IsSystemPath_ReflectsConstructorArg(bool useSystemPath) {
			var path = new ApplicationPath(useSystemPath, subFolders, sectionKey, null, []);
			Assert.Equal(useSystemPath, path.IsSystemPath);
		}

		[Theory]
		[InlineData(null, true)] // no file -> system path is the default
		[InlineData("""{ "userMode": true }""", false)]
		[InlineData("""{ "userMode": false }""", true)]
		[InlineData("""{ }""", true)]
		[InlineData("not json", true)]
		public void InstallFile_DecidesSystemPath(string? content, bool expectedSystemPath) {
			var file = Path.Join(AppContext.BaseDirectory, ApplicationPath.InstallFileName);
			try {
				if (content != null) {
					File.WriteAllText(file, content);
				}
				var path = new ApplicationPath(subFolders, sectionKey, null, []);
				Assert.Equal(expectedSystemPath, path.IsSystemPath);
			} finally {
				File.Delete(file);
			}
		}

		[Fact]
		public void UserMode_InEnvironmentOrCommandLine_Ignored() {
			try {
				Environment.SetEnvironmentVariable($"{sectionKey}__userMode", "true");
				var path = new ApplicationPath(subFolders, sectionKey, null, [$"--{sectionKey}:userMode=true"]);
				Assert.True(path.IsSystemPath);
			} finally {
				Environment.SetEnvironmentVariable($"{sectionKey}__userMode", null);
			}
		}

		[Fact]
		public void ObsoleteUseSystemPath_IgnoresSetting() {
			var configuration = new ConfigurationBuilder().AddCommandLine([$"--{sectionKey}:userMode=true"]).Build();
#pragma warning disable CS0618 // the obsolete overload is what is being tested
			Assert.True(ApplicationPath.UseSystemPath(configuration, sectionKey));
#pragma warning restore CS0618
		}

		[Fact]
		public void InstallFile_ExplicitSystemPath_Ignored() {
			ClearEnvOverrides();
			var file = Path.Join(AppContext.BaseDirectory, ApplicationPath.InstallFileName);
			try {
				File.WriteAllText(file, """{ "userMode": true }""");
				var path = new ApplicationPath(true, subFolders, sectionKey, null, []);
				Assert.True(path.IsSystemPath);
			} finally {
				File.Delete(file);
			}
		}

		[Fact]
		public void NoOverrides_UserPath_DefaultsUnderUserRoot() {
			var path = new ApplicationPath(false, subFolders, sectionKey, null, []);
			var root = ApplicationPath.GetUserRootPath();
			Assert.Equal(Path.Join(root, "mycompany", "myapp", "data"), path.DataRoot);
			Assert.Equal(Path.Join(root, "mycompany", "myapp", "config"), path.ConfigRoot);
			Assert.Equal(Path.Join(root, "mycompany", "myapp", "log"), path.LogRoot);
		}

		[Fact]
		public void UserRoot_ThatDoesNotExistYet_IsStillReturned() {
			// on Windows the user root is LocalApplicationData, which every profile has
			Assert.SkipWhen(OperatingSystem.IsWindows(), "The Linux and macOS user root comes from XDG_CONFIG_HOME or HOME");
			var missing = Path.Combine(Path.GetTempPath(), $"albatross-config-{Guid.NewGuid():N}", ".config");
			var original = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
			try {
				Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", missing);
				Assert.Equal(missing, ApplicationPath.GetUserRootPath());
			} finally {
				Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", original);
			}
		}

		[Fact]
		public void NoOverrides_SystemPath_DefaultsUnderSystemRoot() {
			var path = new ApplicationPath(true, subFolders, sectionKey, null, []);
			var root = ApplicationPath.GetSystemRootPath();
			Assert.Equal(Path.Join(root, "mycompany", "myapp", "data"), path.DataRoot);
			Assert.Equal(Path.Join(root, "mycompany", "myapp", "config"), path.ConfigRoot);
			Assert.Equal(Path.Join(root, "mycompany", "myapp", "log"), path.LogRoot);
		}

		[Fact]
		public void CommandLine_DataRootOverride_UsedAsIs() {
			ClearEnvOverrides();
			var overridePath = Path.Combine(Path.GetTempPath(), "myapp-data");
			var path = new ApplicationPath(false, subFolders, sectionKey, null, [$"--{sectionKey}:dataRoot={overridePath}"]);
			Assert.Equal(overridePath, path.DataRoot);
		}

		[Fact]
		public void CommandLine_ConfigRootOverride_UsedAsIs() {
			ClearEnvOverrides();
			var overridePath = Path.Combine(Path.GetTempPath(), "myapp-config");
			var path = new ApplicationPath(false, subFolders, sectionKey, null, [$"--{sectionKey}:configRoot={overridePath}"]);
			Assert.Equal(overridePath, path.ConfigRoot);
		}

		[Fact]
		public void CommandLine_LogRootOverride_UsedAsIs() {
			ClearEnvOverrides();
			var overridePath = Path.Combine(Path.GetTempPath(), "myapp-log");
			var path = new ApplicationPath(false, subFolders, sectionKey, null, [$"--{sectionKey}:logRoot={overridePath}"]);
			Assert.Equal(overridePath, path.LogRoot);
		}

		[Fact]
		public void CommandLine_RelativeDataRoot_ResolvedAgainstCurrentDirectory() {
			ClearEnvOverrides();
			var path = new ApplicationPath(false, subFolders, sectionKey, null, [$"--{sectionKey}:dataRoot=relative/data"]);
			var expected = Path.GetFullPath("relative/data");
			Assert.Equal(expected, path.DataRoot);
		}

		[Fact]
		public void CommandLine_OverrideOneRoot_OthersRemainDefault() {
			ClearEnvOverrides();
			var overridePath = Path.Combine(Path.GetTempPath(), "myapp-data");
			var path = new ApplicationPath(false, subFolders, sectionKey, null, [$"--{sectionKey}:dataRoot={overridePath}"]);
			var root = ApplicationPath.GetUserRootPath();
			Assert.Equal(overridePath, path.DataRoot);
			Assert.Equal(Path.Join(root, "mycompany", "myapp", "config"), path.ConfigRoot);
			Assert.Equal(Path.Join(root, "mycompany", "myapp", "log"), path.LogRoot);
		}

		[Fact]
		public void Environment_DataRootOverride_UsedAsIs() {
			var overridePath = Path.Combine(Path.GetTempPath(), "myapp-data");
			try {
				Environment.SetEnvironmentVariable($"{sectionKey}__dataRoot", overridePath);
				var path = new ApplicationPath(false, subFolders, sectionKey, null, []);
				Assert.Equal(overridePath, path.DataRoot);
			} finally {
				Environment.SetEnvironmentVariable($"{sectionKey}__dataRoot", null);
			}
		}

		[Fact]
		public void Environment_ConfigRootOverride_UsedAsIs() {
			var overridePath = Path.Combine(Path.GetTempPath(), "myapp-config");
			try {
				Environment.SetEnvironmentVariable($"{sectionKey}__configRoot", overridePath);
				var path = new ApplicationPath(false, subFolders, sectionKey, null, []);
				Assert.Equal(overridePath, path.ConfigRoot);
			} finally {
				Environment.SetEnvironmentVariable($"{sectionKey}__configRoot", null);
			}
		}

		[Fact]
		public void Environment_LogRootOverride_UsedAsIs() {
			var overridePath = Path.Combine(Path.GetTempPath(), "myapp-log");
			try {
				Environment.SetEnvironmentVariable($"{sectionKey}__logRoot", overridePath);
				var path = new ApplicationPath(false, subFolders, sectionKey, null, []);
				Assert.Equal(overridePath, path.LogRoot);
			} finally {
				Environment.SetEnvironmentVariable($"{sectionKey}__logRoot", null);
			}
		}

		[Fact]
		public void Environment_OverrideOneRoot_OthersRemainDefault() {
			var overridePath = Path.Combine(Path.GetTempPath(), "myapp-data");
			try {
				Environment.SetEnvironmentVariable($"{sectionKey}__dataRoot", overridePath);
				var path = new ApplicationPath(false, subFolders, sectionKey, null, []);
				var root = ApplicationPath.GetUserRootPath();
				Assert.Equal(overridePath, path.DataRoot);
				Assert.Equal(Path.Join(root, "mycompany", "myapp", "config"), path.ConfigRoot);
				Assert.Equal(Path.Join(root, "mycompany", "myapp", "log"), path.LogRoot);
			} finally {
				Environment.SetEnvironmentVariable($"{sectionKey}__dataRoot", null);
			}
		}

		[Fact]
		public void Environment_RelativeDataRoot_ResolvedAgainstCurrentDirectory() {
			try {
				Environment.SetEnvironmentVariable($"{sectionKey}__dataRoot", "relative/data");
				var path = new ApplicationPath(false, subFolders, sectionKey, null, []);
				var expected = Path.GetFullPath("relative/data");
				Assert.Equal(expected, path.DataRoot);
			} finally {
				Environment.SetEnvironmentVariable($"{sectionKey}__dataRoot", null);
			}
		}

		[Fact]
		public void SubSection_CommandLine_OverridesResolved() {
			ClearEnvOverrides();
			var dataRoot = Path.Combine(Path.GetTempPath(), "myapp-data");
			var configRoot = Path.Combine(Path.GetTempPath(), "myapp-config");
			var logRoot = Path.Combine(Path.GetTempPath(), "myapp-log");
			var path = new ApplicationPath(false, subFolders, sectionKey, subSectionKey, [
				$"--{sectionKey}:{subSectionKey}:dataRoot={dataRoot}",
				$"--{sectionKey}:{subSectionKey}:configRoot={configRoot}",
				$"--{sectionKey}:{subSectionKey}:logRoot={logRoot}",
			]);
			Assert.Equal(dataRoot, path.DataRoot);
			Assert.Equal(configRoot, path.ConfigRoot);
			Assert.Equal(logRoot, path.LogRoot);
		}

		[Fact]
		public void SubSection_Environment_OverridesResolved() {
			var dataRoot = Path.Combine(Path.GetTempPath(), "myapp-data");
			try {
				Environment.SetEnvironmentVariable($"{sectionKey}__{subSectionKey}__dataRoot", dataRoot);
				var path = new ApplicationPath(false, subFolders, sectionKey, subSectionKey, []);
				Assert.Equal(dataRoot, path.DataRoot);
			} finally {
				Environment.SetEnvironmentVariable($"{sectionKey}__{subSectionKey}__dataRoot", null);
			}
		}

		[Fact]
		public void SubSection_NonNestedOverride_Ignored() {
			ClearEnvOverrides();
			// When a sub-section is in effect, an override placed directly under the section is not picked up.
			var overridePath = Path.Combine(Path.GetTempPath(), "myapp-data");
			var path = new ApplicationPath(false, subFolders, sectionKey, subSectionKey, [$"--{sectionKey}:dataRoot={overridePath}"]);
			var root = ApplicationPath.GetUserRootPath();
			Assert.Equal(Path.Join(root, "mycompany", "myapp", "data"), path.DataRoot);
		}
	}
}