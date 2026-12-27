using System.Runtime.InteropServices;
using System.Text;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.DataTransfer;

/// <summary>
///     Bounded POSIX pipe creation, read, and write primitives used for Wayland clipboard and drag-and-drop data transfers.
/// </summary>
internal sealed unsafe class PosixPipeTransfer
{
    /// <summary>Creates a close-on-exec POSIX pipe pair.</summary>
    /// <param name="readFd">Returned readable end file descriptor, or <c>-1</c> on failure.</param>
    /// <param name="writeFd">Returned writable end file descriptor, or <c>-1</c> on failure.</param>
    /// <returns><see langword="true"/> if the pipe was created; otherwise <see langword="false"/>.</returns>
    public static bool TryCreatePipe(out int readFd, out int writeFd)
    {
        int* fds = stackalloc int[2];
        fds[0] = -1;
        fds[1] = -1;
        if (LibcBindings.Pipe2(fds, LibcBindings.OCloexec) != 0)
        {
            if (fds[0] >= 0)
            {
                _ = LibcBindings.Close(fds[0]);
            }

            if (fds[1] >= 0)
            {
                _ = LibcBindings.Close(fds[1]);
            }

            readFd = -1;
            writeFd = -1;
            return false;
        }

        readFd = fds[0];
        writeFd = fds[1];
        return true;
    }

    /// <summary>Reads UTF-8 text from <paramref name="readFd"/> up to <paramref name="maxBytes"/> within <paramref name="budgetMs"/> milliseconds.</summary>
    /// <param name="readFd">Readable pipe file descriptor.</param>
    /// <param name="maxBytes">Maximum byte cap to guard against unbounded peer transfers.</param>
    /// <param name="budgetMs">Total poll time budget in milliseconds.</param>
    /// <returns>Decoded UTF-8 text.</returns>
    public static string ReadUtf8Text(int readFd, int maxBytes, int budgetMs)
    {
        using MemoryStream stream = new();
        byte[] buffer = new byte[4096];
        long deadline = Environment.TickCount64 + budgetMs;
        LibcBindings.PollFd* pollFd = stackalloc LibcBindings.PollFd[1];

        while (stream.Length < maxBytes)
        {
            long remainingMs = deadline - Environment.TickCount64;
            if (remainingMs <= 0)
            {
                break;
            }

            pollFd[0].Fd = readFd;
            pollFd[0].Events = LibcBindings.PollIn;
            pollFd[0].Revents = 0;
            int pollResult = LibcBindings.Poll(pollFd, 1, (int)remainingMs);

            if (pollResult < 0)
            {
                if (Marshal.GetLastPInvokeError() == LibcBindings.EIntr)
                {
                    continue;
                }

                break;
            }

            if (pollResult == 0 || (pollFd[0].Revents & (LibcBindings.PollIn | LibcBindings.PollHup | LibcBindings.PollErr)) == 0)
            {
                break;
            }

            nint read;
            fixed (byte* bufferPtr = buffer)
            {
                read = LibcBindings.Read(readFd, bufferPtr, (nuint)buffer.Length);
            }

            if (read > 0)
            {
                int available = maxBytes - (int)stream.Length;
                int toWrite = read < available ? (int)read : available;
                stream.Write(buffer, 0, toWrite);
                continue;
            }

            if (read == 0)
            {
                break;
            }

            int error = Marshal.GetLastPInvokeError();
            if (error == LibcBindings.EAgain || error == LibcBindings.EIntr)
            {
                continue;
            }

            break;
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>Writes all bytes from <paramref name="bytes"/> to <paramref name="fd"/>.</summary>
    /// <param name="fd">Writable pipe file descriptor.</param>
    /// <param name="bytes">UTF-8 bytes to transmit.</param>
    public static void WriteBytes(int fd, byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0)
        {
            return;
        }

        fixed (byte* ptr = bytes)
        {
            int offset = 0;
            while (offset < bytes.Length)
            {
                nint written = LibcBindings.Write(fd, ptr + offset, (nuint)(bytes.Length - offset));
                if (written <= 0)
                {
                    break;
                }

                offset += (int)written;
            }
        }
    }
}
