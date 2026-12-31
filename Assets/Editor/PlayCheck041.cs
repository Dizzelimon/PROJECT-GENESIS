using System;
using UnityEditor;
using UnityEngine;

namespace Genesis.Editor
{
    // Run explicitly via -batchmode -executeMethod Genesis.Editor.PlayCheck041.Run, without -quit.
    [InitializeOnLoad]
    public static class PlayCheck041
    {
        const string State="Genesis.Check041";
        static PlayCheck041()
        {
            if(Application.isBatchMode && SessionState.GetBool(State,false))
                EditorApplication.update+=Check;
        }
        public static void Run()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
            GenesisBuild.Prepare();
            SessionState.SetBool(State,true);
            SessionState.SetFloat(State+".limit",(float)EditorApplication.timeSinceStartup+100f);
            EditorApplication.update-=Check;
            EditorApplication.update+=Check;
            // Let the editor finish startup services before triggering a domain reload.
            EditorApplication.delayCall+=()=>EditorApplication.delayCall+=Begin;
        }
        static void Begin()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating)
            {EditorApplication.delayCall+=Begin;return;}
            EditorApplication.EnterPlaymode();
        }
        static void Check()
        {
            if(!SessionState.GetBool(State,false))return;
            try
            {
                if(EditorApplication.timeSinceStartup>SessionState.GetFloat(State+".limit",0))throw new TimeoutException();
                if(!EditorApplication.isPlaying || !Application.isPlaying || Time.frameCount<3)return;
                var game=UnityEngine.Object.FindFirstObjectByType<GenesisGame>();
                if(!game)return;
                SessionState.SetBool(State,false);
                Debug.Log("PASS Genesis PlayMode "+game.CheckPlay041());
                EditorApplication.Exit(0);
            }
            catch(Exception e)
            {
                SessionState.SetBool(State,false);Debug.LogException(e);EditorApplication.Exit(1);
            }
        }
    }
}
