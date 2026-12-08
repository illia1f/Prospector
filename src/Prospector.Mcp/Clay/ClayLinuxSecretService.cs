using System.Runtime.InteropServices;
using System.Text;

namespace Prospector.Mcp.Clay;

internal static class ClayLinuxSecretService
{
    private const string Secret = "libsecret-1.so.0";
    private const string Glib = "libglib-2.0.so.0";
    private const string Gio = "libgio-2.0.so.0";
    private const string GObject = "libgobject-2.0.so.0";

    public static bool HasUnlockedDefaultCollection()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            return WithCancellation(timeout.Token, cancellable =>
            {
                var collection = CollectionForAlias(0, "default", 0, cancellable, 0);
                if (collection == 0)
                {
                    return false;
                }

                try
                {
                    return CollectionGetLocked(collection) == 0;
                }
                finally
                {
                    ObjectUnref(collection);
                }
            });
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException
            or BadImageFormatException or OperationCanceledException)
        {
            return false;
        }
    }

    public static string? Read(string service, CancellationToken cancellationToken) =>
        Access(service, cancellationToken, (attributes, cancellable) =>
        {
            nint error = 0;
            var password = SecretPasswordLookup(0, attributes, cancellable, ref error);
            CheckError(error, cancellationToken);
            if (password == 0)
            {
                return null;
            }

            try
            {
                return Marshal.PtrToStringUTF8(password);
            }
            finally
            {
                SecretPasswordFree(password);
            }
        });

    public static void Write(string service, byte[] json)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        StorePassword(service, Encoding.UTF8.GetString(json), timeout.Token);
    }

    private static void StorePassword(string service, string password, CancellationToken cancellationToken) =>
        Access(service, cancellationToken, (attributes, cancellable) =>
        {
            nint error = 0;
            var stored = SecretPasswordStore(0, attributes, 0, ClayBridge.Name, password, cancellable, ref error);
            CheckError(error, cancellationToken);
            if (stored == 0)
            {
                throw new ClayCredentialStoreAccessException("The Linux Secret Service did not save Clay's credentials.");
            }

            return stored;
        });

    private static T Access<T>(string service, CancellationToken cancellationToken, Func<nint, nint, T> operation)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var glib = NativeLibrary.Load(Glib);
            try
            {
                var name = Marshal.StringToCoTaskMemUTF8("application");
                var value = Marshal.StringToCoTaskMemUTF8(service);
                var attributes = HashTableNew(NativeLibrary.GetExport(glib, "g_str_hash"), NativeLibrary.GetExport(glib, "g_str_equal"));
                try
                {
                    HashTableInsert(attributes, name, value);
                    return WithCancellation(cancellationToken, cancellable => operation(attributes, cancellable));
                }
                finally
                {
                    HashTableUnref(attributes);
                    Marshal.FreeCoTaskMem(value);
                    Marshal.FreeCoTaskMem(name);
                }
            }
            finally
            {
                NativeLibrary.Free(glib);
            }
        }
        catch (DllNotFoundException exception)
        {
            throw new ClayCredentialStoreAccessException("Clay requires libsecret and a running Secret Service on Linux.", exception);
        }
    }

    private static T WithCancellation<T>(CancellationToken cancellationToken, Func<nint, T> operation)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var cancellable = CancellableNew();
        try
        {
            using var registration = cancellationToken.UnsafeRegister(static value => CancellableCancel((nint)value!), cancellable);
            return operation(cancellable);
        }
        finally
        {
            ObjectUnref(cancellable);
        }
    }

    private static void CheckError(nint error, CancellationToken cancellationToken)
    {
        if (error == 0)
        {
            return;
        }

        ErrorFree(error);
        cancellationToken.ThrowIfCancellationRequested();
        throw new ClayCredentialStoreAccessException("Clay could not access the Linux Secret Service. Start it and unlock the login keyring.");
    }

    [DllImport(Secret, EntryPoint = "secret_collection_for_alias_sync")]
    private static extern nint CollectionForAlias(nint service, [MarshalAs(UnmanagedType.LPUTF8Str)] string alias,
        int flags, nint cancellable, nint error);

    [DllImport(Secret, EntryPoint = "secret_collection_get_locked")]
    private static extern int CollectionGetLocked(nint collection);

    [DllImport(Secret, EntryPoint = "secret_password_lookupv_sync")]
    private static extern nint SecretPasswordLookup(nint schema, nint attributes, nint cancellable, ref nint error);

    [DllImport(Secret, EntryPoint = "secret_password_storev_sync")]
    private static extern int SecretPasswordStore(nint schema, nint attributes, nint collection,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string label, [MarshalAs(UnmanagedType.LPUTF8Str)] string password,
        nint cancellable, ref nint error);

    [DllImport(Secret, EntryPoint = "secret_password_free")]
    private static extern void SecretPasswordFree(nint password);

    [DllImport(Glib, EntryPoint = "g_hash_table_new")]
    private static extern nint HashTableNew(nint hash, nint equals);

    [DllImport(Glib, EntryPoint = "g_hash_table_insert")]
    private static extern int HashTableInsert(nint table, nint key, nint value);

    [DllImport(Glib, EntryPoint = "g_hash_table_unref")]
    private static extern void HashTableUnref(nint table);

    [DllImport(Glib, EntryPoint = "g_error_free")]
    private static extern void ErrorFree(nint error);

    [DllImport(Gio, EntryPoint = "g_cancellable_new")]
    private static extern nint CancellableNew();

    [DllImport(Gio, EntryPoint = "g_cancellable_cancel")]
    private static extern void CancellableCancel(nint cancellable);

    [DllImport(GObject, EntryPoint = "g_object_unref")]
    private static extern void ObjectUnref(nint value);
}
