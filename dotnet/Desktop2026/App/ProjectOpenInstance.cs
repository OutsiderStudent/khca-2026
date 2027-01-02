using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Pipes;
using Khcm.Edition2026;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.Json;

namespace Khcm.Desktop;

// Local-only file activation. A stalled UI never acknowledges the request.
internal sealed class ProjectOpenInstance : IDisposable
{
    private const int MaximumPayload = 256 * 1024;
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(4);
    private readonly string name;
    private readonly Mutex? mutex;
    private readonly CancellationTokenSource stop = new();
    internal bool Primary { get; }

    internal ProjectOpenInstance()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var elevated = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        using var process = Process.GetCurrentProcess();
        name = $"KHCA.2026.{identity.User!.Value}.{process.SessionId}.{elevated}";
        var candidate = new Mutex(true, @"Local\" + name, out var created);
        Primary = created;
        if (created) mutex = candidate;
        else candidate.Dispose();
    }

    internal bool Forward(string[] paths)
    {
        try { return ForwardAsync(paths).GetAwaiter().GetResult(); }
        catch (Exception error) when (error is IOException or OperationCanceledException or UnauthorizedAccessException)
        {
            UnhandledErrors.WriteAppError(new IOException("기존 분석 창의 파일 열기 응답 실패. 별도 창에서 엽니다.", error));
            return false;
        }
    }

    private async Task<bool> ForwardAsync(string[] paths)
    {
        using var timeout = new CancellationTokenSource(Deadline);
        using var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        var payload = JsonSerializer.SerializeToUtf8Bytes(paths);
        if (payload.Length > MaximumPayload) throw new IOException("파일 열기 요청이 너무 깁니다.");
        await pipe.ConnectAsync(timeout.Token).ConfigureAwait(false);
        if (GetNamedPipeServerProcessId(pipe.SafePipeHandle, out var processId)) AllowSetForegroundWindow(processId);
        byte[] length = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(length, payload.Length);
        await pipe.WriteAsync(length, timeout.Token).ConfigureAwait(false);
        await pipe.WriteAsync(payload, timeout.Token).ConfigureAwait(false);
        await pipe.ReadExactlyAsync(length.AsMemory(0, 1), timeout.Token).ConfigureAwait(false);
        return length[0] == 1;
    }

    internal void Listen(WorkspaceWindow workspace, Action<string[]> open)
    {
        if (Primary) _ = Task.Run(() => ListenAsync(workspace, open, stop.Token));
    }

    private async Task ListenAsync(WorkspaceWindow workspace, Action<string[]> open, CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(stopping).ConfigureAwait(false);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stopping);
                timeout.CancelAfter(TimeSpan.FromSeconds(3));
                var token = timeout.Token;
                byte[] header = new byte[4];
                await pipe.ReadExactlyAsync(header, token).ConfigureAwait(false);
                int length = BinaryPrimitives.ReadInt32LittleEndian(header);
                if (length is <= 0 or > MaximumPayload) throw new IOException("파일 열기 요청 길이를 확인하세요.");
                byte[] body = new byte[length];
                await pipe.ReadExactlyAsync(body, token).ConfigureAwait(false);
                var paths = JsonSerializer.Deserialize<string[]>(body);
                if (paths is null || paths.Any(p => string.IsNullOrEmpty(p) || !Path.IsPathFullyQualified(p) ||
                    Path.GetExtension(p).ToLowerInvariant() is not (".khca26" or ".khcs" or GradeFiles.LegacyExtension)))
                    throw new IOException("파일 열기 요청의 경로를 확인하세요.");

                var accepted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                workspace.BeginInvoke(() =>
                {
                    if (token.IsCancellationRequested || workspace.IsDisposed) return;
                    if (paths.Length == 0 && !workspace.Visible)
                        UnhandledErrors.WriteAppError(new IOException("파일 없는 실행 전달을 받은 작업 창이 보이지 않습니다."));
                    accepted.SetResult();
                    open(paths);
                });
                await accepted.Task.WaitAsync(token).ConfigureAwait(false);
                await pipe.WriteAsync(new byte[] { 1 }, token).ConfigureAwait(false);
            }
            catch (Exception error) when (error is IOException or OperationCanceledException or
                InvalidOperationException or JsonException or UnauthorizedAccessException)
            {
                if (stopping.IsCancellationRequested) return;
                UnhandledErrors.WriteAppError(new IOException("분석 창의 파일 열기 요청을 처리하지 못했습니다.", error));
                await Task.Delay(100).ConfigureAwait(false);
            }
        }
    }

    public void Dispose()
    {
        stop.Cancel();
        mutex?.ReleaseMutex();
        mutex?.Dispose();
        stop.Dispose();
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeServerProcessId(Microsoft.Win32.SafeHandles.SafePipeHandle pipe, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(uint processId);
}
