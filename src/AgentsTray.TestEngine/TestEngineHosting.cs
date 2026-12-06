using AgentsTray.TestEngine.Services;
using AgentsTray.TestEngine.Services.Models;
using AgentsTray.TestEngine.Services.Recording;
using AgentsTray.TestEngine.Services.Shell;
using AgentsTray.TestEngine.Storage;
using AgentsTray.UI.Common.Platform;
using AgentsTray.UI.Common.Shell;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace AgentsTray.TestEngine;

public static class TestEngineHosting
{
    /// <summary>
    ///     Adds the test engine when the app was started with <c>--ui-test-control</c>; otherwise changes nothing. Called by
    ///     a head after <c>UseAgentsTray</c>, in a test build only: the head's platform shell and the dialogs are wrapped
    ///     so the engine can drive and journal them, and the control channel opens as the app is built.
    /// </summary>
    public static MauiAppBuilder UseTestEngine(this MauiAppBuilder builder)
    {
        if (EngineOptions.Parse(Environment.GetCommandLineArgs()) is not { } options) return builder;

        var services = builder.Services;
        services.AddSingleton(options);
        services.AddSingleton(provider =>
            new ActionJournal(options.ArtifactsDir, provider.GetRequiredService<ILogger<ActionJournal>>()));
        services.AddSingleton<InputRecorder>();
        services.AddSingleton<Engine>();
        Decorate<IPlatformShell>(services, (provider, inner) =>
            new EngineShell(inner, provider.GetRequiredService<ActionJournal>(),
                provider.GetRequiredService<InputRecorder>(), options.Native));
        Decorate<IDialogs>(services, (provider, inner) =>
            new EngineDialogs(inner, provider.GetRequiredService<ActionJournal>(), options.Native));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IMauiInitializeService, EngineStarter>());
        return builder;
    }

    /// <summary>Replaces the registration of <typeparamref name="TService" /> with a wrapper around what it made.</summary>
    private static void Decorate<TService>(IServiceCollection services,
        Func<IServiceProvider, TService, TService> wrap)
        where TService : class
    {
        var original = services.LastOrDefault(descriptor => descriptor.ServiceType == typeof(TService))
                       ?? throw new InvalidOperationException(
                           $"{typeof(TService).Name} is not registered; call UseTestEngine after UseAgentsTray.");
        services.Remove(original);
        services.AddSingleton(provider => wrap(provider, (TService)Create(original, provider)));
    }

    private static object Create(ServiceDescriptor descriptor, IServiceProvider provider)
    {
        if (descriptor.ImplementationInstance is { } instance) return instance;
        if (descriptor.ImplementationFactory is { } factory) return factory(provider);

        return ActivatorUtilities.CreateInstance(provider, descriptor.ImplementationType!);
    }
}
