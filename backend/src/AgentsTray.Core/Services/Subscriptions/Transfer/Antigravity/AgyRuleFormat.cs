using System.Globalization;
using System.Text;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Antigravity;

/// <summary>
///     An Antigravity rule file (<c>config/rules/*.md</c>, one level): its frontmatter's <c>trigger</c> says when it is
///     loaded (<c>always_on</c>; <c>glob</c> with <c>globs</c>; <c>manual</c> and <c>model_decision</c>, on demand). A
///     rule written always gets a trigger: a workspace rule without one is discarded, and the global folder is not
///     documented to differ. The CLI cuts a rule file off at 24,000 bytes.
/// </summary>
public sealed class AgyRuleFormat : IRuleFileFormat
{
    public string Name => "agy-rule";

    public bool Recursive => false;

    /// <summary>What the CLI reads of one rule file, in bytes.</summary>
    public const int MaxBytes = 24_000;

    private const string TriggerKey = "trigger";
    private const string GlobsKey = "globs";
    private const string Always = "always_on";
    private const string Glob = "glob";

    public PortableRule Parse(string name, string text)
    {
        var parsed = Frontmatter.Parse(text);
        var trigger = parsed.Value(TriggerKey) ?? Always;
        return new PortableRule(name, parsed.Body, trigger == Glob ? parsed.Values(GlobsKey) : [])
        {
            OnDemand = trigger != Always && trigger != Glob
        };
    }

    public string Compose(PortableRule rule)
    {
        IReadOnlyList<FrontmatterField> fields = rule.Globs.Count > 0
            ?
            [
                FrontmatterField.Scalar(TriggerKey, Glob),
                FrontmatterField.Scalar(GlobsKey, string.Join(",", rule.Globs))
            ]
            : [FrontmatterField.Scalar(TriggerKey, Always)];
        return Frontmatter.Compose(fields, rule.Body);
    }

    public IReadOnlyList<TransferNote> Notes(PortableRule rule, string text)
    {
        return Encoding.UTF8.GetByteCount(text) > MaxBytes
            ? [new TransferNote(TransferNoteKind.TooLarge, MaxBytes.ToString(CultureInfo.InvariantCulture))]
            : [];
    }
}
