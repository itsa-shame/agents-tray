using System.Security.Cryptography;
using AgentsTray.MachineHost.Errors;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Persistence;
using AgentsTray.Protocol;

namespace AgentsTray.Backend.Tests.Errors;

public class BackendErrorsTests
{
    public static TheoryData<Exception, BackendErrorCode> Translated => new()
    {
        { new IOException("disk"), BackendErrorCode.Storage },
        { new UnauthorizedAccessException("denied"), BackendErrorCode.Storage },
        { new StorageException("database", new IOException()), BackendErrorCode.Storage },
        { new TokenProtectionException("key ring"), BackendErrorCode.TokenProtection },
        { new CryptographicException("dpapi"), BackendErrorCode.TokenProtection },
        { new HttpRequestException("offline"), BackendErrorCode.Network },
        { new TaskCanceledException("timed out"), BackendErrorCode.Network },
        { new ArgumentException("no such install"), BackendErrorCode.InvalidArgument },
        { new FormatException("not JSON"), BackendErrorCode.Failed },
        { new MissingLibraryException(OpenSsl.MissingMessage), BackendErrorCode.Unsupported }
    };

    [Theory]
    [MemberData(nameof(Translated))]
    public void Core_failures_become_backend_errors_with_their_message(Exception error, BackendErrorCode code)
    {
        var translated = Assert.Throws<BackendException>(() => BackendErrors.Run<int>(() => throw error));

        Assert.Equal(code, translated.Code);
        Assert.Equal(error.Message, translated.Message);
        Assert.Same(error, translated.InnerException);
    }

    [Fact]
    public void A_bug_goes_up_as_it_is()
    {
        Assert.Throws<NullReferenceException>(() => BackendErrors.Run<int>(() => throw new NullReferenceException()));
    }

    [Fact]
    public async Task A_cancelled_call_stays_cancelled()
    {
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            BackendErrors.OffThread(() => 1, cancel.Token));
    }

    [Fact]
    public async Task Now_returns_a_failed_task_instead_of_throwing()
    {
        var task = BackendErrors.Now(() => throw new IOException("disk"));

        var error = await Assert.ThrowsAsync<BackendException>(() => task);
        Assert.Equal(BackendErrorCode.Storage, error.Code);
    }

    [Fact]
    public async Task Off_thread_failures_are_translated_too()
    {
        var error = await Assert.ThrowsAsync<BackendException>(() =>
            BackendErrors.OffThread<int>(() => throw new UnauthorizedAccessException("denied")));

        Assert.Equal(BackendErrorCode.Storage, error.Code);
    }
}
