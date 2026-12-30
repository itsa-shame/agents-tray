using System.Windows.Input;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Machines.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     The question before an agent starts on a server (docs/server-access/PLAN.md): what of this computer's the server
///     may have for this launch, each MCP server on its own with a word on those that hold a key, the last answer ticked.
///     Confirm gives the answer; the shell launches again with it.
/// </summary>
public sealed class ServerAccessViewModel
{
    public string Title => Texts.Fill(T.AccessTitle, _machineName);

    public string Intro => Texts.Fill(T.AccessIntro, _machineName);

    public Texts T { get; }

    /// <summary>The shared toolkit's MCP servers.</summary>
    public IReadOnlyList<AccessChoice> Servers { get; }

    /// <summary>The toolkit's texts, the shared memory, opening other agents: those this computer has on.</summary>
    public IReadOnlyList<AccessChoice> Others { get; }

    public bool HasServers => Servers.Count > 0;

    public bool HasOthers => Others.Count > 0;

    public ICommand ConfirmCommand { get; }

    public ICommand CancelCommand { get; }

    /// <summary>The answer; one with nothing ticked lets the server have nothing, and the agent starts.</summary>
    public event EventHandler<ServerAccessAnswer>? Confirmed;

    /// <summary>Cancel or the window's close: nothing starts.</summary>
    public event EventHandler? Cancelled;

    private const string Guides = "access-guides";
    private const string Memory = "access-memory";
    private const string Sessions = "access-sessions";

    private readonly string _machineName;

    public ServerAccessViewModel(ServerAccessOffer offer, string machineName, Texts texts)
    {
        _machineName = machineName;
        T = texts;
        var last = offer.Last;
        Servers = offer.Servers.Select(server => new AccessChoice("access-server:" + server.Name, server.Name,
            server.HasSecrets ? texts.AccessSecret : "", last.Servers.Contains(server.Name))).ToList();
        var others = new List<AccessChoice>();
        if (offer.Guides > 0)
            others.Add(new AccessChoice(Guides, Texts.Fill(texts.AccessGuides, offer.Guides), "", last.Guides));
        if (offer.Memory)
            others.Add(new AccessChoice(Memory, texts.AccessMemory, texts.AccessMemoryDetail, last.Memory));
        if (offer.AgentSessions)
            others.Add(new AccessChoice(Sessions, texts.AccessSessions, texts.AccessSessionsDetail, last.AgentSessions));
        Others = others;
        ConfirmCommand = new RelayCommand(() => Confirmed?.Invoke(this, Answer()));
        CancelCommand = new RelayCommand(() => Cancelled?.Invoke(this, EventArgs.Empty));
    }

    public ServerAccessAnswer Answer()
    {
        return new ServerAccessAnswer(Servers.Where(choice => choice.IsChecked).Select(choice => choice.Text).ToList(),
            IsTicked(Guides), IsTicked(Memory), IsTicked(Sessions));
    }

    private bool IsTicked(string id)
    {
        return Others.Any(choice => choice.Id == id && choice.IsChecked);
    }
}
