using System.Runtime.InteropServices;
using System.Text;

namespace DirectPixels.Wayland.Interop;

/// <summary>
///     Marshals null-terminated UTF-8 strings and safely destroys Wayland client proxies.
/// </summary>
internal static unsafe class Utf8Marshaler
{
    /// <summary>
    ///     Sends a single-string Wayland request on <paramref name="proxy"/> using stack-pinned UTF-8 bytes.
    /// </summary>
    /// <param name="proxy">Target Wayland proxy.</param>
    /// <param name="opcode">Protocol request opcode.</param>
    /// <param name="value">String payload to send.</param>
    public static void MarshalStringRequest(nint proxy, uint opcode, string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* ptr = bytes)
        {
            Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[1];
            args[0].S = ptr;
            WaylandBindings.MarshalArgs(proxy, opcode, null, WaylandBindings.ProxyGetVersion(proxy), 0u, args);
        }
    }

    /// <summary>
    ///     Allocates a null-terminated UTF-8 copy of <paramref name="value"/> in native memory.
    /// </summary>
    /// <param name="value">Managed string to encode.</param>
    /// <returns>Native pointer that must be released with <see cref="Free"/>.</returns>
    public static byte* AllocNullTerminated(string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value);
        byte* ptr = (byte*)NativeMemory.AllocZeroed((nuint)(bytes.Length + 1));
        bytes.AsSpan().CopyTo(new Span<byte>(ptr, bytes.Length));
        return ptr;
    }

    /// <summary>
    ///     Frees a native buffer allocated by <see cref="AllocNullTerminated"/>.
    /// </summary>
    /// <param name="ptr">Pointer to free; null is ignored.</param>
    public static void Free(byte* ptr)
    {
        if (ptr != null)
        {
            NativeMemory.Free(ptr);
        }
    }

    /// <summary>
    ///     Destroys a Wayland proxy cleanly, sending its destructor request when supported, and clears <paramref name="proxy"/> to zero.
    /// </summary>
    /// <param name="proxy">Reference to the proxy handle.</param>
    /// <param name="releaseOpcode">Destructor request opcode.</param>
    /// <param name="hasDestructor"><see langword="true"/> to marshal the destructor request; <see langword="false"/> to destroy only locally.</param>
    public static void DestroyProxy(ref nint proxy, uint releaseOpcode, bool hasDestructor)
    {
        if (proxy == 0)
        {
            return;
        }

        if (hasDestructor)
        {
            WaylandBindings.MarshalVoid(proxy, releaseOpcode, WaylandBindings.MarshalFlagDestroy);
        }
        else
        {
            WaylandBindings.ProxyDestroy(proxy);
        }

        proxy = 0;
    }
}
