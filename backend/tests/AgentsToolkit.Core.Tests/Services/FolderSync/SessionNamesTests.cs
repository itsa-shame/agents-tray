using AgentsToolkit.Core.Services.FolderSync.Mutagen;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

public sealed class SessionNamesTests
{
    [Fact]
    public void A_mapping_s_session_name_is_stable_starts_with_a_letter_and_differs_per_machine_and_folder()
    {
        var name = SessionNames.For("build-server", @"D:\Projects\site");

        Assert.Matches(@"\Aat-[0-9a-f]{16}\z", name);
        Assert.Equal(name, SessionNames.For("build-server", @"D:\Projects\site"));
        Assert.NotEqual(name, SessionNames.For("other", @"D:\Projects\site"));
        Assert.NotEqual(name, SessionNames.For("build-server", @"D:\Projects\shop"));
    }

    [Fact]
    public void The_labels_name_the_machine_and_the_copy_within_Mutagen_s_63_characters()
    {
        var labels = SessionNames.Labels(new string('a', 70) + "-", "site-0a1b2c3d");

        Assert.Equal(63, labels[SessionNames.MachineLabel].Length);
        Assert.Equal("site-0a1b2c3d", labels[SessionNames.CopyLabel]);
    }
}
