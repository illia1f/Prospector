using System.Runtime.InteropServices;
using System.Text;

namespace Prospector.Mcp.Clay;

internal static class ClayMacKeychain
{
    private const string Security = "/System/Library/Frameworks/Security.framework/Security";
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string Account = "OAuth";
    private const int ItemNotFound = -25300;
    private const int DuplicateItem = -25299;
    private const int AuthFailed = -25293;
    private const int InteractionNotAllowed = -25308;
    private const int InteractionRequired = -25315;

    public static ClayNativeTokenStore CreateTokenStore(string service)
    {
        // This is a dedicated bridge process. Keep Keychain operations under the shared I/O lock non-interactive.
        CheckStatus(SecKeychainSetUserInteractionAllowed(0));
        return new(_ => Read(service), secret => Write(service, secret));
    }

    private static string? Read(string service)
    {
        var status = SecKeychainFindGenericPassword(0, Length(service), service, Length(Account), Account,
            out var length, out var data, 0);
        if (status == ItemNotFound)
        {
            return null;
        }

        CheckStatus(status);
        try
        {
            return Marshal.PtrToStringUTF8(data, checked((int)length));
        }
        finally
        {
            SecKeychainItemFreeContent(0, data);
        }
    }

    private static void Write(string service, byte[] secret)
    {
        var status = SecKeychainAddGenericPassword(0, Length(service), service, Length(Account), Account,
            (uint)secret.Length, secret, 0);
        if (status != DuplicateItem)
        {
            CheckStatus(status);
            return;
        }

        CheckStatus(SecKeychainFindGenericPassword(0, Length(service), service, Length(Account), Account, 0, 0, out var item));
        try
        {
            CheckStatus(SecKeychainItemModifyAttributesAndData(item, 0, (uint)secret.Length, secret));
        }
        finally
        {
            CFRelease(item);
        }
    }

    private static uint Length(string value) => (uint)Encoding.UTF8.GetByteCount(value);

    internal static void CheckStatus(int status)
    {
        if (status is AuthFailed or InteractionNotAllowed or InteractionRequired)
        {
            throw new ClayCredentialStoreAccessException(
                "Clay could not access its macOS Keychain credential. Unlock your login keychain in Keychain Access. " +
                "If the Clay credential already exists, allow the dotnet executable in its Access Control settings. Then retry.");
        }

        if (status != 0)
        {
            throw new InvalidOperationException($"Clay could not access the macOS Keychain (status {status}).");
        }
    }

    [DllImport(Security)]
    private static extern int SecKeychainSetUserInteractionAllowed(byte allowed);

    [DllImport(Security)]
    private static extern int SecKeychainFindGenericPassword(nint keychain, uint serviceLength,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string service, uint accountLength, [MarshalAs(UnmanagedType.LPUTF8Str)] string account,
        out uint passwordLength, out nint passwordData, nint item);

    [DllImport(Security)]
    private static extern int SecKeychainFindGenericPassword(nint keychain, uint serviceLength,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string service, uint accountLength, [MarshalAs(UnmanagedType.LPUTF8Str)] string account,
        nint passwordLength, nint passwordData, out nint item);

    [DllImport(Security)]
    private static extern int SecKeychainAddGenericPassword(nint keychain, uint serviceLength,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string service, uint accountLength, [MarshalAs(UnmanagedType.LPUTF8Str)] string account,
        uint passwordLength, byte[] passwordData, nint item);

    [DllImport(Security)]
    private static extern int SecKeychainItemModifyAttributesAndData(nint item, nint attributes, uint length, byte[] data);

    [DllImport(Security)]
    private static extern int SecKeychainItemFreeContent(nint attributes, nint data);

    [DllImport(CoreFoundation)]
    private static extern void CFRelease(nint value);
}
