using System;
using System.Reflection;
using Il2CppInterop.Runtime.InteropTypes;

namespace UltrawideStash.Client
{
    /// <summary>
    /// Whether a stash panel is being shown the player's own stash.
    ///
    /// EFT 1.3.5 no longer tells <c>SimpleStashPanel.Show</c> if it is in raid, and a game
    /// world existing is not proof of one: it can outlive the raid. But every menu route to
    /// the character screen (lobby, matchmaking, hideout) hands the panel its inventory
    /// controller's own <c>Inventory.Stash</c>, and a raid hands it a crate, a body or a fake
    /// stash instead. So the item itself says which it is.
    /// </summary>
    internal static class OwnStash
    {
        /// <summary>
        /// True when the first argument is the <c>Inventory.Stash</c> of a controller among
        /// the others. Found by member rather than by position, so a reordered signature
        /// still reads. Anything unreadable is false: the caller then decides as before.
        /// </summary>
        internal static bool IsShown(object[] args)
        {
            if (args == null || args.Length < 2 || args[0] == null) return false;

            for (var i = 1; i < args.Length; i++)
            {
                try
                {
                    if (Same(args[0], Member(Member(args[i], "Inventory"), "Stash"))) return true;
                }
                catch
                {
                    // Not a controller, or one that cannot be read: try the next.
                }
            }

            return false;
        }

        /// <summary>
        /// One game object can have several interop wrappers, so those are compared by the
        /// native pointer.
        /// </summary>
        private static bool Same(object a, object b)
        {
            if (a == null || b == null) return false;

            return a is Il2CppObjectBase x && b is Il2CppObjectBase y
                ? x.Pointer != IntPtr.Zero && x.Pointer == y.Pointer
                : ReferenceEquals(a, b);
        }

        /// <summary>A public property or field by name, or null.</summary>
        internal static object Member(object from, string name)
        {
            if (from == null) return null;

            // Plain reflection: AccessTools logs a warning for every miss, and one of
            // the two is always a miss.
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;

            var type = from.GetType();
            var property = type.GetProperty(name, flags);

            if (property != null) return property.GetValue(from, null);

            var field = Il2CppFields.GetField(type, name, flags);

            return field != null ? field.GetValue(from) : null;
        }
    }
}
