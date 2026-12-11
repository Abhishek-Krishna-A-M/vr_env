using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.XR.Management;
using UnityEngine.XR.Management;

namespace Unity.XR.Management.AndroidManifest.Editor
{
    /// <summary>
    /// Class that receives the build event when building an Android Gradle project,
    /// so the manifest element processing can be executed.
    /// </summary>
    class AndroidManifestBuildEventReceiver : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 1;

        public void OnPostGenerateGradleAndroidProject(string gradleProjectPath)
        {
            var processor = CreateManifestProcessor(gradleProjectPath);

            var manifestProviders = GetManifestProviders();
            processor.ProcessManifestRequirements(manifestProviders);
        }

        static AndroidManifestProcessor CreateManifestProcessor(string gradleProjectPath)
        {
            var xrManagementPackagePath = EditorUtilities.GetPackagePath("com.unity.xr.management");
            var processor = new AndroidManifestProcessor(gradleProjectPath, xrManagementPackagePath, GetXRManagerSettings());

#if UNITY_2023_1_OR_NEWER
            processor.UseActivityAppEntry = PlayerSettings.Android.applicationEntry.HasFlag(AndroidApplicationEntry.Activity);
            processor.UseGameActivityAppEntry = PlayerSettings.Android.applicationEntry.HasFlag(AndroidApplicationEntry.GameActivity);
#endif

            return processor;
        }

        /// <summary>
        /// Finds all implementation of <see cref="IAndroidManifestRequirementProvider"/> in the assemblies,
        /// and creates instances for each type into a single collection.
        /// </summary>
        /// <returns><see cref="System.Collections.Generic.List{T}"/> collection of <see cref="IAndroidManifestRequirementProvider"/> instances. All contained objects are unique.</returns>
        static List<IAndroidManifestRequirementProvider> GetManifestProviders()
        {
            var types = TypeCache.GetTypesDerivedFrom<IAndroidManifestRequirementProvider>();
            var seen = new HashSet<IAndroidManifestRequirementProvider>();
            var result = new List<IAndroidManifestRequirementProvider>();
            foreach (var type in types)
            {
                if (type.IsInterface || type.IsAbstract || type.IsNestedPrivate)
                    continue;
                var instance = Activator.CreateInstance(type) as IAndroidManifestRequirementProvider;
                if (instance != null && seen.Add(instance))
                    result.Add(instance);
            }
            return result;
        }

        static XRManagerSettings GetXRManagerSettings()
        {
            return XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android)
                ? XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android).Manager
                : null;
        }
    }
}
