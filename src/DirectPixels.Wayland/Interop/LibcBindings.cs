using System.Runtime.InteropServices;

namespace DirectPixels.Wayland.Interop;

/// <summary>
///     Source-generated P/Invoke bindings to the Linux C library for shared memory, pipes, eventfd, and poll.
/// </summary>
internal static unsafe partial class LibcBindings
{
    /// <summary>Closes the memfd automatically on <c>execve</c>.</summary>
    public const uint MfdCloexec = 0x0001u;

    /// <summary>Memory mapping read permission flag (<c>PROT_READ</c>).</summary>
    public const int ProtRead = 0x1;

    /// <summary>Memory mapping write permission flag (<c>PROT_WRITE</c>).</summary>
    public const int ProtWrite = 0x2;

    /// <summary>Shared memory mapping visibility flag (<c>MAP_SHARED</c>).</summary>
    public const int MapShared = 0x01;

    /// <summary>Private copy-on-write memory mapping flag (<c>MAP_PRIVATE</c>).</summary>
    public const int MapPrivate = 0x02;

    /// <summary>Sentinel return value indicating <c>mmap</c> failure (<c>MAP_FAILED</c>).</summary>
    public static readonly nint MapFailed = new(-1);

    /// <summary>Poll event flag indicating readable data (<c>POLLIN</c>).</summary>
    public const short PollIn = 0x0001;

    /// <summary>Poll event flag indicating writable buffer (<c>POLLOUT</c>).</summary>
    public const short PollOut = 0x0004;

    /// <summary>Poll event flag indicating an error condition (<c>POLLERR</c>).</summary>
    public const short PollErr = 0x0008;

    /// <summary>Poll event flag indicating peer hangup (<c>POLLHUP</c>).</summary>
    public const short PollHup = 0x0010;

    /// <summary><c>eventfd</c> close-on-exec flag (<c>EFD_CLOEXEC</c>).</summary>
    public const int EfdCloexec = 0x80000;

    /// <summary><c>eventfd</c> non-blocking flag (<c>EFD_NONBLOCK</c>).</summary>
    public const int EfdNonblock = 0x00800;

    /// <summary>File descriptor close-on-exec flag (<c>O_CLOEXEC</c>).</summary>
    public const int OCloexec = 0x80000;

    /// <summary>File descriptor non-blocking flag (<c>O_NONBLOCK</c>).</summary>
    public const int ONonblock = 0x00800;

    /// <summary>POSIX <c>EAGAIN</c> error number.</summary>
    public const int EAgain = 11;

    /// <summary>POSIX <c>EINTR</c> error number.</summary>
    public const int EIntr = 4;

    /// <summary>Creates an anonymous memory-backed file descriptor.</summary>
    /// <param name="name">Diagnostic label for the memory file.</param>
    /// <param name="flags">Creation flags such as <see cref="MfdCloexec"/>.</param>
    /// <returns>A non-negative file descriptor, or <c>-1</c> on failure.</returns>
    [LibraryImport("libc", EntryPoint = "memfd_create", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
    public static partial int MemfdCreate(string name, uint flags);

    /// <summary>Resizes the file referenced by <paramref name="fd"/> to <paramref name="length"/> bytes.</summary>
    /// <param name="fd">Target file descriptor.</param>
    /// <param name="length">New length in bytes.</param>
    /// <returns><c>0</c> on success, or <c>-1</c> on error.</returns>
    [LibraryImport("libc", EntryPoint = "ftruncate", SetLastError = true)]
    public static partial int Ftruncate(int fd, long length);

    /// <summary>Maps a file descriptor into the calling process address space.</summary>
    /// <param name="addr">Hint base address, or <c>0</c> to let the kernel choose.</param>
    /// <param name="length">Mapping length in bytes.</param>
    /// <param name="prot">Memory protection flags.</param>
    /// <param name="flags">Mapping flags.</param>
    /// <param name="fd">Backing file descriptor.</param>
    /// <param name="offset">Byte offset into the file.</param>
    /// <returns>Mapped base address, or <see cref="MapFailed"/> on error.</returns>
    [LibraryImport("libc", EntryPoint = "mmap", SetLastError = true)]
    public static partial nint Mmap(nint addr, nuint length, int prot, int flags, int fd, long offset);

    /// <summary>Unmaps a previously mapped memory region.</summary>
    /// <param name="addr">Mapped base address.</param>
    /// <param name="length">Length in bytes.</param>
    /// <returns><c>0</c> on success, or <c>-1</c> on error.</returns>
    [LibraryImport("libc", EntryPoint = "munmap", SetLastError = true)]
    public static partial int Munmap(nint addr, nuint length);

    /// <summary>Waits for I/O readiness across one or more file descriptors.</summary>
    /// <param name="fds">Array of poll descriptor entries.</param>
    /// <param name="nfds">Number of entries in <paramref name="fds"/>.</param>
    /// <param name="timeoutMs">Timeout in milliseconds, or negative to wait indefinitely.</param>
    /// <returns>Count of ready descriptors, <c>0</c> on timeout, or <c>-1</c> on error.</returns>
    [LibraryImport("libc", EntryPoint = "poll", SetLastError = true)]
    public static partial int Poll(PollFd* fds, nuint nfds, int timeoutMs);

    /// <summary>Creates a Linux <c>eventfd</c> counter descriptor for cross-thread wakeups.</summary>
    /// <param name="initval">Initial counter value.</param>
    /// <param name="flags">Descriptor creation flags.</param>
    /// <returns>A non-negative file descriptor, or <c>-1</c> on error.</returns>
    [LibraryImport("libc", EntryPoint = "eventfd", SetLastError = true)]
    public static partial int EventFd(uint initval, int flags);

    /// <summary>Creates a unidirectional POSIX pipe with explicit descriptor flags.</summary>
    /// <param name="pipefd">Two-element integer array receiving <c>[readFd, writeFd]</c>.</param>
    /// <param name="flags">Descriptor creation flags.</param>
    /// <returns><c>0</c> on success, or <c>-1</c> on error.</returns>
    [LibraryImport("libc", EntryPoint = "pipe2", SetLastError = true)]
    public static partial int Pipe2(int* pipefd, int flags);

    /// <summary>Reads up to <paramref name="count"/> bytes from <paramref name="fd"/>.</summary>
    /// <param name="fd">Readable file descriptor.</param>
    /// <param name="buf">Destination buffer pointer.</param>
    /// <param name="count">Maximum bytes to read.</param>
    /// <returns>Bytes read, <c>0</c> on EOF, or <c>-1</c> on error.</returns>
    [LibraryImport("libc", EntryPoint = "read", SetLastError = true)]
    public static partial nint Read(int fd, void* buf, nuint count);

    /// <summary>Writes up to <paramref name="count"/> bytes to <paramref name="fd"/>.</summary>
    /// <param name="fd">Writable file descriptor.</param>
    /// <param name="buf">Source buffer pointer.</param>
    /// <param name="count">Maximum bytes to write.</param>
    /// <returns>Bytes written, or <c>-1</c> on error.</returns>
    [LibraryImport("libc", EntryPoint = "write", SetLastError = true)]
    public static partial nint Write(int fd, void* buf, nuint count);

    /// <summary>Closes an open POSIX file descriptor.</summary>
    /// <param name="fd">Descriptor to close.</param>
    /// <returns><c>0</c> on success, or <c>-1</c> on error.</returns>
    [LibraryImport("libc", EntryPoint = "close", SetLastError = true)]
    public static partial int Close(int fd);

    /// <summary>Native <c>struct pollfd</c> descriptor entry passed to <see cref="Poll"/>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PollFd
    {
        /// <summary>File descriptor to monitor.</summary>
        public int Fd;

        /// <summary>Requested event bitmask.</summary>
        public short Events;

        /// <summary>Returned readiness bitmask.</summary>
        public short Revents;
    }
}
