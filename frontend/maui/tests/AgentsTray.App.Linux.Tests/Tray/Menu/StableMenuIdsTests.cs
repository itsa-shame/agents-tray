using AgentsTray.App.Linux.Tray.Menu;
using AgentsTray.Domain.Config;

namespace AgentsTray.App.Linux.Tests.Tray.Menu;

public class StableMenuIdsTests
{
    private static readonly MenuLayout<Item> Empty = MenuLayout<Item>.Empty;

    [Fact]
    public void Numbers_the_items_from_one_and_leaves_zero_to_the_root()
    {
        var layout = NewIds().Next(Empty, [Leaf("a"), Leaf("b")]);

        Assert.Equal(new[] { 1, 2 }, layout.Items.Select(node => node.Id));
        Assert.Null(layout.Find(0));
    }

    [Fact]
    public void The_first_menu_raises_the_revision_of_the_empty_one()
    {
        var layout = NewIds().Next(Empty, [Leaf("a")]);

        Assert.Equal(Empty.Revision + 1, layout.Revision);
    }

    [Fact]
    public void The_same_items_keep_their_ids_and_the_revision()
    {
        var ids = NewIds();
        var first = ids.Next(Empty, [Leaf("a"), Sub("s", Leaf("c"))]);

        var second = ids.Next(first, [Leaf("a"), Sub("s", Leaf("c"))]);

        Assert.Equal(first.Shape, second.Shape);
        Assert.Equal(first.Revision, second.Revision);
    }

    [Fact]
    public void A_layout_with_the_same_shape_still_carries_the_new_items()
    {
        var ids = NewIds();
        var first = ids.Next(Empty, [Leaf("a")]);
        var fresh = Leaf("a");

        var second = ids.Next(first, [fresh]);

        Assert.Same(fresh, second.Items[0].Item);
        Assert.Same(fresh, second.Find(second.Items[0].Id)?.Item);
    }

    [Fact]
    public void A_changed_key_gets_a_new_id_and_raises_the_revision()
    {
        var ids = NewIds();
        var first = ids.Next(Empty, [Leaf("a"), Leaf("b")]);

        var second = ids.Next(first, [Leaf("a"), Leaf("b checked")]);

        Assert.Equal(first.Items[0].Id, second.Items[0].Id);
        Assert.NotEqual(first.Items[1].Id, second.Items[1].Id);
        Assert.Equal(first.Revision + 1, second.Revision);
    }

    [Fact]
    public void An_id_never_passes_to_another_key()
    {
        // GNOME's AppIndicator extension keeps an id's old properties: a separator's id on a submenu made it a separator.
        var ids = NewIds();
        var first = ids.Next(Empty, [Leaf("separator"), Leaf("x")]);

        var second = ids.Next(first, [Sub("Language"), Leaf("x")]);

        Assert.NotEqual(first.Items[0].Id, second.Items[0].Id);
        Assert.DoesNotContain(first.Items[0].Id, second.ById.Keys);
    }

    [Fact]
    public void A_key_that_comes_back_gets_its_old_id()
    {
        var ids = NewIds();
        var first = ids.Next(Empty, [Leaf("a")]);
        var second = ids.Next(first, [Leaf("b")]);

        var third = ids.Next(second, [Leaf("a")]);

        Assert.Equal(first.Items[0].Id, third.Items[0].Id);
    }

    [Fact]
    public void Equal_siblings_get_ids_of_their_own_that_stay()
    {
        var ids = NewIds();
        var first = ids.Next(Empty, [Leaf("-"), Leaf("a"), Leaf("-")]);

        var second = ids.Next(first, [Leaf("-"), Leaf("a"), Leaf("-")]);

        Assert.NotEqual(first.Items[0].Id, first.Items[2].Id);
        Assert.Equal(first.Items.Select(node => node.Id), second.Items.Select(node => node.Id));
    }

    [Fact]
    public void The_same_key_under_another_parent_is_another_item()
    {
        var layout = NewIds().Next(Empty, [Sub("x", Leaf("a")), Sub("y", Leaf("a"))]);

        Assert.NotEqual(layout.Items[0].Children[0].Id, layout.Items[1].Children[0].Id);
    }

    [Fact]
    public void Keys_may_hold_any_text_without_meeting_another_items_path()
    {
        // A folder named "proj#1" or "a/b": no repeat of "proj" and no child "b" of "a" may share its id.
        var layout = NewIds().Next(Empty,
            [Leaf("proj"), Leaf("proj"), Leaf("proj#1"), Leaf("a/b"), Sub("a", Leaf("b"))]);

        var ids = layout.ById.Keys.ToList();
        Assert.Equal(6, ids.Count);
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Every_item_is_found_by_its_id_children_too()
    {
        var layout = NewIds().Next(Empty, [Leaf("a"), Sub("s", Leaf("c"))]);
        var child = layout.Items[1].Children[0];

        Assert.Same(child, layout.Find(child.Id));
        Assert.Equal(3, layout.ById.Count);
        Assert.Null(layout.Find(99));
    }

    [Fact]
    public void Moving_an_item_changes_the_shape()
    {
        var ids = NewIds();
        var first = ids.Next(Empty, [Leaf("a"), Leaf("b")]);

        var second = ids.Next(first, [Leaf("b"), Leaf("a")]);

        Assert.NotEqual(first.Shape, second.Shape);
        Assert.Equal(first.Revision + 1, second.Revision);
    }

    private static StableMenuIds<Item> NewIds()
    {
        return new StableMenuIds<Item>(item => item.Key, item => item.Children);
    }

    private static Item Leaf(string key)
    {
        return new Item(key, []);
    }

    private static Item Sub(string key, params Item[] children)
    {
        return new Item(key, children);
    }

    private sealed record Item(string Key, IReadOnlyList<Item> Children);
}