using AgentsToolkit.Core.Services.FolderSync.History;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

public sealed class RefExchangeTests
{
    private const string A = "1111111111111111111111111111111111111111";
    private const string B = "2222222222222222222222222222222222222222";
    private const string C = "3333333333333333333333333333333333333333";
    private const string Main = "refs/heads/main";

    private static Dictionary<string, string> Refs(params (string Name, string Value)[] refs)
    {
        return refs.ToDictionary(item => item.Name, item => item.Value);
    }

    [Fact]
    public void A_ref_changed_here_moves_the_server_s_guarded_by_the_base()
    {
        var plan = RefExchange.Plan(Refs((Main, A)), Refs((Main, B)), Refs((Main, A)));

        Assert.Equal([new RefMove(Main) { From = A, To = B }], plan.ToServer);
        Assert.Empty(plan.ToLocal);
        Assert.Empty(plan.Diverged);
        Assert.Equal(B, plan.Base[Main]);
    }

    [Fact]
    public void A_ref_changed_there_moves_this_one_and_an_amend_is_one_side_changing_too()
    {
        var plan = RefExchange.Plan(Refs((Main, A)), Refs((Main, A)), Refs((Main, C)));

        Assert.Equal([new RefMove(Main) { From = A, To = C }], plan.ToLocal);
        Assert.Empty(plan.ToServer);
    }

    [Fact]
    public void Both_sides_changed_to_different_values_is_diverged_and_nothing_moves()
    {
        var plan = RefExchange.Plan(Refs((Main, A)), Refs((Main, B)), Refs((Main, C)));

        Assert.True(plan.IsEmpty);
        Assert.Equal([new DivergedRef(Main, B, C)], plan.Diverged);
        Assert.Equal(A, plan.Base[Main]);
    }

    [Fact]
    public void Both_sides_changed_to_the_same_value_is_agreed()
    {
        var plan = RefExchange.Plan(Refs((Main, A)), Refs((Main, B)), Refs((Main, B)));

        Assert.True(plan.IsEmpty);
        Assert.Empty(plan.Diverged);
        Assert.Equal(B, plan.Base[Main]);
    }

    [Fact]
    public void Created_and_deleted_refs_travel_and_a_ref_gone_from_both_leaves_the_base()
    {
        var plan = RefExchange.Plan(Refs(("refs/tags/v1", A), ("refs/heads/old", A)),
            Refs(("refs/heads/new", B), ("refs/heads/old", A)), Refs(("refs/tags/v1", A)));

        Assert.Contains(new RefMove("refs/heads/new") { To = B }, plan.ToServer);
        Assert.Contains(new RefMove("refs/tags/v1") { From = A }, plan.ToServer);
        Assert.Contains(new RefMove("refs/heads/old") { From = A }, plan.ToLocal);
        Assert.Equal(["refs/heads/new"], plan.Base.Keys);
    }

    [Fact]
    public void Head_moves_after_the_branches_so_its_branch_is_there()
    {
        var plan = RefExchange.Plan(Refs(), Refs((CopyRefs.Head, "ref:refs/heads/feature"), ("refs/heads/feature", A)),
            Refs());

        Assert.Equal(["refs/heads/feature", CopyRefs.Head], plan.ToServer.Select(move => move.Ref));
    }

    [Fact]
    public void A_move_refused_keeps_its_old_base()
    {
        var plan = RefExchange.Plan(Refs((Main, A)), Refs((Main, B)), Refs((Main, A), ("refs/tags/t", C)));

        var settled = RefExchange.Settled(plan, Refs((Main, A)), [Main, "refs/tags/t"]);

        Assert.Equal(A, settled[Main]);
        Assert.False(settled.ContainsKey("refs/tags/t"));
    }
}
