//----------------------------------------------
//      Realistic Hovercraft Controller
//
// Copyright © 2015  - 2025 BoneCracker Games
// http://www.bonecrackergames.com
//
//----------------------------------------------

using UnityEditor;

public class RHOC_InitLoad : EditorWindow {

    [InitializeOnLoad]
    public class InitOnLoad {

        static InitOnLoad() {

            EditorApplication.delayCall += () => {

#if !BCG_RHOC

                RHOC_SetScriptingSymbol.SetEnabled("BCG_RHOC", true);
                EditorUtility.DisplayDialog("Regards from BoneCracker Games", "Thank you for purchasing and using Realistic Hovercraft Controller. Please read the documentation before use. Also check out the online documentation for updated info. Have fun :)", "Let's get started");
#endif

            };

        }

    }

}
