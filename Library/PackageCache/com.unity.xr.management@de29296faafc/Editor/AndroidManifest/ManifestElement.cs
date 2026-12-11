using System;
using System.Collections.Generic;

namespace Unity.XR.Management.AndroidManifest.Editor
{
    /// <summary>
    /// This class holds information for a single Android manifest element, including its path and attributes.
    /// </summary>
    public class ManifestElement
    {
        /// <summary>
        ///     <para>
        ///         List of element names representing the full XML path to the element. It must include last the element that this object represents.
        ///     </para>
        /// </summary>
        ///
        /// <remarks>
        ///     <para>
        ///         The order in which the elements are added is important,
        ///         as each list member represents an XML element name in the order,
        ///         so specifying a list as { "manifest", "application" } is not the same
        ///         as { "application", "manifest"}.
        ///     </para>
        /// </remarks>
        ///
        /// <example>
        ///     <para>
        ///     Example for accessing a meta-data element:
        ///     </para>
        ///     <code>
        ///         new ManifestElement {
        ///             ElementPath = new List() {
        ///                 "manifest", "application", "meta-data"
        ///             }
        ///         }
        ///     </code>
        /// </example>
        public List<string> ElementPath { get; set; }

        /// <summary>
        /// Dictionary of Name-Value pairs of the represented element's attributes.
        /// </summary>
        public Dictionary<string, string> Attributes { get; set; }
    }

    /// <summary>
    /// Helpers for deciding what identifies a <see cref="ManifestElement"/> within an Android manifest.
    /// </summary>
    static class ManifestElementKeys
    {
        internal const string k_NameAttribute = "name";

        // Elements that the Android app manifest element hierarchy documents as repeatable under the same parent
        // and as carrying a required android:name, so that name says which sibling is meant:
        // https://developer.android.com/guide/topics/manifest/manifest-intro. Every other element, including the
        // singleton <application> that the shipped manifest template already contains unnamed, treats name as an
        // ordinary attribute value so that setting it updates the element the path resolves to.
        static readonly HashSet<string> k_NameKeyedElements = new HashSet<string>(StringComparer.Ordinal)
        {
            "action",
            "activity",
            "activity-alias",
            "category",
            "instrumentation",
            "meta-data",
            "package",
            "permission",
            "permission-group",
            "permission-tree",
            "property",
            "provider",
            "receiver",
            "service",
            "supports-gl-texture",
            "uses-feature",
            "uses-library",
            "uses-native-library",
            "uses-permission",
            "uses-permission-sdk-23",
        };

        /// <summary>
        /// Returns the <c>name</c> attribute of <paramref name="element"/> when that name identifies which of
        /// several possible sibling elements is meant, or <c>null</c> when it doesn't.
        /// </summary>
        internal static string GetIdentifyingName(ManifestElement element)
        {
            if (element.Attributes == null || !element.Attributes.TryGetValue(k_NameAttribute, out var name))
            {
                return null;
            }

            var path = element.ElementPath;
            return path != null && path.Count > 0 && k_NameKeyedElements.Contains(path[^1]) ? name : null;
        }
    }

    /// <summary>
    /// Compares <see cref="ManifestElement"/> instances by their <see cref="ManifestElement.ElementPath"/> and, for
    /// repeatable elements keyed by name, their <c>name</c> attribute, reading both in place so no intermediate keys
    /// are allocated while grouping.
    /// </summary>
    sealed class ManifestElementKeyComparer : IEqualityComparer<ManifestElement>
    {
        internal static readonly ManifestElementKeyComparer instance = new();

        public bool Equals(ManifestElement x, ManifestElement y)
        {
            return PathEquals(x!.ElementPath, y!.ElementPath)
                && string.Equals(
                    ManifestElementKeys.GetIdentifyingName(x),
                    ManifestElementKeys.GetIdentifyingName(y),
                    StringComparison.Ordinal);
        }

        public int GetHashCode(ManifestElement element)
        {
            unchecked
            {
                var hash = 17;
                var path = element.ElementPath;
                if (path != null)
                {
                    for (var i = 0; i < path.Count; i++)
                    {
                        hash = hash * 31 + (path[i]?.GetHashCode() ?? 0);
                    }
                }

                var name = ManifestElementKeys.GetIdentifyingName(element);
                return hash * 31 + (name?.GetHashCode() ?? 0);
            }
        }

        static bool PathEquals(List<string> a, List<string> b)
        {
            if (ReferenceEquals(a, b))
            {
                return true;
            }
            if (a == null || b == null || a.Count != b.Count)
            {
                return false;
            }

            for (var i = 0; i < a.Count; i++)
            {
                if (!string.Equals(a[i], b[i], StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
