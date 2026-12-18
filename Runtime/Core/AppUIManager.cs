using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.AppUI.UI;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
#endif

namespace Unity.AppUI.Core
{
    /// <summary>
    /// The main manager for the AppUI system.
    /// This class is responsible for managing the main looper, the notification manager and the settings.
    /// It also provides access to them.
    /// </summary>
    public class AppUIManager
    {
        // ReSharper disable once InconsistentNaming
        internal AppUISettings m_Settings;

        Looper m_MainLooper;

        readonly List<WeakReference<VisualElement>> m_UpdateCallbacks = new ();

        NotificationManager m_NotificationManager;

        internal AppUISettings defaultSettings { get; private set; }

        /// <summary>
        /// The current settings.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown when the settings are not ready.</exception>
        /// <exception cref="ArgumentNullException">Thrown when the provided settings object is null.</exception>
        internal AppUISettings settings
        {
            get
            {
                if (m_Settings)
                    return m_Settings;

                if (!defaultSettings)
                    defaultSettings = ScriptableObject.CreateInstance<AppUISettings>();

                return defaultSettings;
            }
            set
            {
                if (!value)
                    throw new ArgumentNullException(nameof(value));

                if (m_Settings == value)
                    return;

                m_Settings = value;
                ApplySettings();
            }
        }

        /// <summary>
        /// The main looper.
        /// </summary>
        internal Looper mainLooper => m_MainLooper;

        /// <summary>
        /// The notification manager.
        /// </summary>
        internal NotificationManager notificationManager => m_NotificationManager;

        /// <summary>
        /// Default constructor.
        /// </summary>
        internal AppUIManager()
        {

        }

        /// <summary>
        /// Initializes the AppUIManager.
        /// </summary>
        /// <param name="newSettings">The settings to use.</param>
        internal void Initialize(AppUISettings newSettings)
        {
            Debug.Assert(newSettings, "The provided settings object can't be null");

            m_Settings = newSettings;
            m_MainLooper = new Looper();
            m_NotificationManager = new NotificationManager(this);
            AppUIInput.Initialize();

            m_MainLooper.Loop();

            ApplySettings();
        }

        /// <summary>
        /// Shutdown the AppUIManager.
        /// </summary>
        internal void Shutdown()
        {
            Cleanup();
            m_MainLooper.Quit();
        }

        /// <summary>
        /// Applies the current settings.
        /// </summary>
        internal void ApplySettings()
        {
#if UNITY_EDITOR
            if (EditorUtility.IsPersistent(m_Settings))
                EditorBuildSettings.AddConfigObject(AppUISettings.configName, m_Settings, true);

            EditorApplication.delayCall += ApplyEditorOnlyDefine;
#endif
        }

#if UNITY_EDITOR
        internal const string editorOnlyDefine = "APP_UI_EDITOR_ONLY";

        void ApplyEditorOnlyDefine()
        {
            // Changing the define symbols recompiles scripts and reloads the domain. During Play Mode that
            // drops script state, and the Editor reverts the change when Play Mode exits, which recompiles
            // again. So wait for Edit Mode before touching them.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.playModeStateChanged -= OnPlayModeStateChangedForDefine;
                EditorApplication.playModeStateChanged += OnPlayModeStateChangedForDefine;
                return;
            }

            if (!m_Settings)
                return;

            var group = EditorUserBuildSettings.selectedBuildTargetGroup;
            var target = NamedBuildTarget.FromBuildTargetGroup(group);
            var defineStr = PlayerSettings.GetScriptingDefineSymbols(target);
            if (TryUpdateEditorOnlyDefine(defineStr, m_Settings.editorOnly, out var newDefineStr))
                PlayerSettings.SetScriptingDefineSymbols(target, newDefineStr);
        }

        void OnPlayModeStateChangedForDefine(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode)
                return;

            EditorApplication.playModeStateChanged -= OnPlayModeStateChangedForDefine;
            EditorApplication.delayCall += ApplyEditorOnlyDefine;
        }

        /// <summary>
        /// Adds or removes the editor only define from a define symbols string.
        /// </summary>
        /// <param name="defines">The current define symbols, separated by semicolons.</param>
        /// <param name="editorOnly">Whether the define must be present.</param>
        /// <param name="newDefines">The updated define symbols.</param>
        /// <returns>True if the define symbols must change, false otherwise.</returns>
        internal static bool TryUpdateEditorOnlyDefine(string defines, bool editorOnly, out string newDefines)
        {
            var list = new List<string>();
            foreach (var define in (defines ?? string.Empty).Split(';'))
            {
                var trimmed = define.Trim();
                if (trimmed.Length > 0 && !list.Contains(trimmed))
                    list.Add(trimmed);
            }

            var hasDefine = list.Contains(editorOnlyDefine);
            if (hasDefine == editorOnly)
            {
                newDefines = defines;
                return false;
            }

            if (editorOnly)
                list.Add(editorOnlyDefine);
            else
                list.Remove(editorOnlyDefine);

            newDefines = string.Join(";", list);
            return true;
        }
#endif

        /// <summary>
        /// Clean up the AppUIManager.
        /// </summary>
        internal void Cleanup()
        {
            m_UpdateCallbacks.Clear();
            m_MainLooper?.RemoveCallbacksAndMessages(null);
        }

        /// <summary>
        /// Called when the application focus changes.
        /// </summary>
        /// <param name="hasFocus"> Whether the application has focus or not. </param>
        internal void OnApplicationFocus(bool hasFocus)
        {
            AppUIInput.Reset();
        }

        /// <summary>
        /// Update method that should be called every frame.
        /// </summary>
        internal void Update()
        {
            Platform.Update();
            AppUIInput.PollEvents();
            m_MainLooper.LoopOnce();
            InvokeUpdateCallbacks();
        }

        internal void RegisterUpdateCallback(VisualElement updatableElement)
        {
            // check if the callback is already registered
            foreach (var t in m_UpdateCallbacks)
            {
                if (t.TryGetTarget(out var updatable) && updatable == updatableElement)
                    return;
            }

            m_UpdateCallbacks.Add(new WeakReference<VisualElement>(updatableElement));
        }

        internal void UnregisterUpdateCallback(VisualElement updatableElement)
        {
            for (var i = 0; i < m_UpdateCallbacks.Count; i++)
            {
                if (m_UpdateCallbacks[i].TryGetTarget(out var updatable) && updatable == updatableElement)
                {
                    m_UpdateCallbacks.RemoveAt(i);
                    return;
                }
            }
        }

        void InvokeUpdateCallbacks()
        {
            m_UpdateCallbacks.RemoveAll(wr =>
            {
                if (wr.TryGetTarget(out var updatable))
                {
                    using var evt = UpdateEvent.GetPooled();
                    evt.target = updatable;
                    updatable.SendEvent(evt);
                    return false;
                }
                return true;
            });
        }
    }
}
