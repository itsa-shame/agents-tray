using System.Text.Json;
using AgentsToolkit.Core.Services.Memory.Browse;

namespace AgentsToolkit.Core.Tests.Services.Memory.Browse;

/// <summary>What the messages between an agent and the store's bridge say about written versions.</summary>
public sealed class MemoryWriteWatchTests
{
    private static string Call(string id, string tool)
    {
        return "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"method\":\"tools/call\",\"params\":{\"name\":\"" + tool +
               "\",\"arguments\":{}}}";
    }

    private static string Answer(string id, string text)
    {
        return "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"result\":{\"content\":[{\"type\":\"text\",\"text\":" +
               JsonSerializer.Serialize(text) + "}],\"isError\":false}}";
    }

    [Fact]
    public void A_written_page_is_told_by_its_answer_and_the_similar_pages_it_lists_are_not()
    {
        var watch = new MemoryWriteWatch();
        watch.Asked(Call("7", "memory_write_page"));

        Assert.Equal(["v1"], watch.Answered(Answer("7",
            """{"page_id":"v1","path":"facts/a.md","similar_existing_pages":[{"page_id":"other"}]}""")));
        // Once: the same answer again is nobody's.
        Assert.Empty(watch.Answered(Answer("7", """{"page_id":"v1"}""")));
    }

    [Fact]
    public void A_batch_of_pages_is_a_version_each_and_an_id_may_be_a_string()
    {
        var watch = new MemoryWriteWatch();
        watch.Asked(Call("\"a-1\"", "memory_write_pages_batch"));

        Assert.Equal(["v1", "v2"], watch.Answered(Answer("\"a-1\"",
            """{"pages":[{"index":0,"page_id":"v1"},{"index":1,"page_id":"v2"}],"checkpoint":null}""")));
    }

    [Fact]
    public void Reading_a_refusal_and_lines_that_are_no_messages_write_nothing()
    {
        var watch = new MemoryWriteWatch();
        watch.Asked(Call("1", "memory_read_page"));
        watch.Asked("memory_write_page is not JSON");
        watch.Asked(Call("2", "memory_patch_page"));

        Assert.Empty(watch.Answered(Answer("1", """{"page_id":"read"}""")));
        Assert.Empty(watch.Answered("not JSON"));
        Assert.Empty(watch.Answered("""{"jsonrpc":"2.0","id":2,"error":{"code":-32602,"message":"no"}}"""));
        Assert.Empty(watch.Answered(Answer("2", """{"page_id":"late"}""")));
    }
}
