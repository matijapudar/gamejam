#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Samo za editor: ukljucuje "VSync (Game view only)" u Game prozoru,
/// pri ucitavanju Unity-ja i svaki put kad se pritisne Play.
/// (Unity tu opciju nema u javnom API-ju, pa se postavlja preko refleksije.)
/// </summary>
[InitializeOnLoad]
static class GameViewVSync
{
    static GameViewVSync()
    {
        EditorApplication.delayCall += Enable;
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredPlayMode || s == PlayModeStateChange.ExitingEditMode) Enable();
        };
    }

    static void Enable()
    {
        Type gameViewType = Type.GetType("UnityEditor.GameView,UnityEditor");
        if (gameViewType == null) return;
        PropertyInfo prop = gameViewType.GetProperty("vSyncEnabled", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (prop == null || !prop.CanWrite)
        {
            Debug.LogWarning("GameViewVSync: ova verzija Unity-ja nema opciju vSyncEnabled - ukljuci VSync rucno u Game prozoru.");
            return;
        }
        foreach (UnityEngine.Object view in Resources.FindObjectsOfTypeAll(gameViewType))
        {
            try
            {
                if (!(bool)prop.GetValue(view))
                {
                    prop.SetValue(view, true);
                    Debug.Log("GameViewVSync: VSync u Game prozoru je ukljucen.");
                }
            }
            catch (Exception) { /* druga verzija Unity-ja - nista */ }
        }
    }
}
#endif
