// using System.Collections;
// using System.Collections.Generic;
// using System.Reflection;
// using UnityEditor;
// using UnityEditor.Compilation;
// using UnityEngine;
// using UnityEditor.Build;

// namespace KEditorUtilForMeta
// {
    // public static class KaiRepoUtil
    // {
        // static readonly List<string> AllHambaAssemblies = new List<string> { };
        // static readonly Dictionary<string, string> ThirdPartyAssemblies = 
            // new Dictionary<string, string> { { "Unity.RenderPipelines.Universal.Runtime", "_URP_UNITY_" } };

        // [InitializeOnLoadMethod]
        // private static void OnInitialized()
        // {
            // AssemblyReloadEvents.afterAssemblyReload += () =>
            // {
                // var asmList = CompilationPipeline.GetAssemblies();
                // var currentHambaLibs = new List<string>();
                // foreach (var a in asmList)
                // {
                    // if (AllHambaAssemblies.Contains(a.name))
                    // {
                        // currentHambaLibs.Add(a.name);
                    // }
                // }

                // var tprAsmList = new Dictionary<string, string>();
                // foreach (var a in asmList)
                // {
                    // if (ThirdPartyAssemblies.ContainsKey(a.name))
                    // {
                        // var val = ThirdPartyAssemblies[a.name];
                        // if (tprAsmList.ContainsKey(a.name) == false)
                        // {
                            // tprAsmList.TryAdd(a.name, val);
                        // }
                        // else
                        // {
                            // tprAsmList[a.name] = val;
                        // }
                    // }
                // }
                // foreach (var a in tprAsmList)
                // {
                    // currentHambaLibs.Add(a.Value);
                // }
                // SetHambaLibSymbols(currentHambaLibs);
            // };
        // }

        // static void SetHambaLibSymbols(List<string> currentHambaRepoAssemblies)
        // {
            // string[] currentSymbolsArrays;
            // BuildTarget buildTarget = EditorUserBuildSettings.activeBuildTarget;
            // BuildTargetGroup targetGroup = BuildPipeline.GetBuildTargetGroup(buildTarget);
            // var namedBuildTarget = UnityEditor.Build.NamedBuildTarget.FromBuildTargetGroup(targetGroup);
            // PlayerSettings.GetScriptingDefineSymbols(namedBuildTarget, out currentSymbolsArrays);

            // List<string> currentDefines = new List<string>();
            // currentDefines.AddRange(currentSymbolsArrays);

            // List<string> kaiDefines = ConvertToDefines(currentHambaRepoAssemblies);

            // bool anyMissing = HasAnyMissingKaiDefine(kaiDefines, currentDefines);
            // bool invalid = HasAnyInvalidKaiDefine(kaiDefines, currentDefines);
            // if (anyMissing || invalid)
            // {
                // RemoveAllKaiDefines(ref currentDefines);
                // currentDefines.AddRange(kaiDefines);
                // PlayerSettings.SetScriptingDefineSymbols(namedBuildTarget, currentDefines.ToArray());
            // }

            // List<string> ConvertToDefines(List<string> assemblies)
            // {
                // var result = new List<string>();
                // foreach (var asmbl in assemblies)
                // {
                    // result.Add("_2K_" + asmbl + "_FOREVER_");
                // }
                // return result;
            // }

            // //Has any define symbols(corresponding to Ratul libs) that is not included in the player setting, yet the library is included in the project
            // bool HasAnyMissingKaiDefine(List<string> kaiDefines, List<string> currentDefinesInPlayerSetting)
            // {
                // bool missing = false;
                // foreach (var assembly in kaiDefines)
                // {
                    // if (currentDefinesInPlayerSetting.Contains(assembly) == false)
                    // {
                        // missing = true;
                        // break;
                    // }
                // }
                // return missing;
            // }

            // //Has any define symbols(corresponding to Ratul libs) that is included in the player setting but the corresponding Ratul library is missing from the project!
            // bool HasAnyInvalidKaiDefine(List<string> kaiDefines, List<string> currentDefinesInPlayerSetting)
            // {
                // var invalid = false;
                // var allPossibleKaiDefines = ConvertToDefines(AllHambaAssemblies);
                // foreach (var assembly in currentDefinesInPlayerSetting)
                // {
                    // if (allPossibleKaiDefines.Contains(assembly) == false) { continue; }

                    // if (kaiDefines.Contains(assembly) == false)
                    // {
                        // invalid = true;
                        // break;
                    // }
                // }
                // return invalid;
            // }

            // void RemoveAllKaiDefines(ref List<string> currentDefinesInPlayerSetting)
            // {
                // var result = new List<string>();
                // var allPossibleKaiDefines = ConvertToDefines(AllHambaAssemblies);
                // foreach (var assembly in currentDefinesInPlayerSetting)
                // {
                    // if (allPossibleKaiDefines.Contains(assembly) == false) 
                    // { 
                        // result.Add(assembly);
                    // }
                // }
                // currentDefinesInPlayerSetting = result;
            // }
        // }
    // }
// }