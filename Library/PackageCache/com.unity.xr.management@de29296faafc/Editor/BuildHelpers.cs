using System.Collections.Generic;

namespace UnityEditor.XR.Management
{
    static class BuildHelpers
    {
        internal static void CleanOldSettings<T>()
        {
            var preloadedAssets = PlayerSettings.GetPreloadedAssets();
            if (preloadedAssets == null)
                return;

            var assets = new List<UnityEngine.Object>(preloadedAssets);
            int originalCount = assets.Count;
            for (int i = assets.Count - 1; i >= 0; i--)
            {
                if (assets[i] != null && assets[i].GetType() == typeof(T))
                    assets.RemoveAt(i);
            }

            if (assets.Count < originalCount)
                PlayerSettings.SetPreloadedAssets(assets.ToArray());
        }
    }
}
