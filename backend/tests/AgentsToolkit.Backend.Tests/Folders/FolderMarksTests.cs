using AgentsToolkit.Backend.Folders;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Folders;

public sealed class FolderMarksTests : IDisposable
{
    private static readonly FolderMappingKey Site = new("build", "/home/user/Projects/site");
    private static readonly DateTimeOffset Noon = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "at-marks-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void A_mapping_nothing_was_seen_of_has_an_empty_mark()
    {
        Assert.Equal(FolderMark.None, Marks().Of(Site));
    }

    [Fact]
    public void A_mark_outlives_the_backend_that_set_it()
    {
        Marks().Set(Site, mark => mark with { SyncedAt = Noon, SyncedFrom = FolderSource.Server });
        Marks().Set(Site, mark => mark with { HistoryMovedAt = Noon.AddMinutes(5), HistoryMovedFrom = FolderSource.Local });

        var read = Marks().Of(Site);

        Assert.Equal(new FolderMark(Noon, FolderSource.Server, Noon.AddMinutes(5), FolderSource.Local), read);
        Assert.Equal(FolderMark.None, Marks().Of(Site with { MachineId = "lab" }));
    }

    [Fact]
    public void A_mapping_that_went_takes_its_mark_with_it()
    {
        var marks = Marks();
        marks.Set(Site, mark => mark with { SyncedAt = Noon, SyncedFrom = FolderSource.Local });

        marks.Forget(Site);

        Assert.Equal(FolderMark.None, Marks().Of(Site));
    }

    [Fact]
    public void A_file_that_does_not_read_starts_the_marks_again()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(File_)!);
        File.WriteAllText(File_, "{ not json");
        var marks = Marks();

        Assert.Equal(FolderMark.None, marks.Of(Site));
        marks.Set(Site, mark => mark with { SyncedAt = Noon, SyncedFrom = FolderSource.Both });

        Assert.Equal(FolderSource.Both, Marks().Of(Site).SyncedFrom);
    }

    private string File_ => Path.Combine(_folder, "folders", "marks.json");

    private FolderMarks Marks()
    {
        return new FolderMarks(File_, NullLogger.Instance);
    }
}
