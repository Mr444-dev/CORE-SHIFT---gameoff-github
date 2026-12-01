using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoreShift
{
    [DisallowMultipleComponent]
    public sealed class CoreShiftSettingsPanel : MonoBehaviour
    {
        private static readonly List<string> GraphicsPresets = new List<string>
        {
            "PERFORMANCE",
            "BALANCED",
            "CINEMATIC"
        };

        private VisualElement settingsRoot;
        private Button closeButton;
        private Slider masterVolumeSlider;
        private Slider postFxSlider;
        private Slider renderScaleSlider;
        private DropdownField graphicsPresetField;
        private Toggle reducedMotionToggle;
        private Toggle fullscreenToggle;
        private int transitionVersion;
        private bool isOpen;

        public event Action Closed;
        public event Action<float> MasterVolumeChanged;
        public event Action<float> PostFxChanged;
        public event Action<float> RenderScaleChanged;
        public event Action<string> GraphicsPresetChanged;
        public event Action<bool> ReducedMotionChanged;
        public event Action<bool> FullscreenChanged;

        public bool IsOpen => isOpen;

        public void Configure(PanelSettings panelSettings, VisualTreeAsset visualTree, StyleSheet styleSheet)
        {
            if (panelSettings == null || visualTree == null || styleSheet == null)
                throw new ArgumentException("CORE SHIFT settings UI assets are missing.");

            UIDocument document = GetComponent<UIDocument>();
            if (document == null)
                document = gameObject.AddComponent<UIDocument>();

            document.panelSettings = panelSettings;
            document.visualTreeAsset = visualTree;
            document.sortingOrder = 100;

            VisualElement documentRoot = document.rootVisualElement;
            documentRoot.styleSheets.Add(styleSheet);
            settingsRoot = documentRoot.Q<VisualElement>("settings-root");
            closeButton = documentRoot.Q<Button>("close-settings");
            masterVolumeSlider = documentRoot.Q<Slider>("master-volume");
            postFxSlider = documentRoot.Q<Slider>("post-fx");
            renderScaleSlider = documentRoot.Q<Slider>("render-scale");
            graphicsPresetField = documentRoot.Q<DropdownField>("graphics-preset");
            reducedMotionToggle = documentRoot.Q<Toggle>("reduced-motion");
            fullscreenToggle = documentRoot.Q<Toggle>("fullscreen");

            if (settingsRoot == null || closeButton == null || masterVolumeSlider == null ||
                postFxSlider == null || renderScaleSlider == null || graphicsPresetField == null ||
                reducedMotionToggle == null || fullscreenToggle == null)
            {
                throw new InvalidOperationException("CORE SHIFT settings UXML is missing a required control.");
            }

            graphicsPresetField.choices = GraphicsPresets;
            settingsRoot.style.display = DisplayStyle.None;
            closeButton.clicked += Close;
            masterVolumeSlider.RegisterValueChangedCallback(OnMasterVolumeChanged);
            postFxSlider.RegisterValueChangedCallback(OnPostFxChanged);
            renderScaleSlider.RegisterValueChangedCallback(OnRenderScaleChanged);
            graphicsPresetField.RegisterValueChangedCallback(OnGraphicsPresetChanged);
            reducedMotionToggle.RegisterValueChangedCallback(OnReducedMotionChanged);
            fullscreenToggle.RegisterValueChangedCallback(OnFullscreenChanged);
        }

        public void SetInitialValues(float masterVolume, float postFx, float renderScale, int graphicsPreset, bool reducedMotion, bool fullscreen)
        {
            masterVolumeSlider?.SetValueWithoutNotify(Mathf.Clamp01(masterVolume));
            postFxSlider?.SetValueWithoutNotify(Mathf.Clamp01(postFx));
            renderScaleSlider?.SetValueWithoutNotify(Mathf.Clamp(renderScale, 0.75f, 1.15f));
            graphicsPresetField?.SetValueWithoutNotify(GraphicsPresets[Mathf.Clamp(graphicsPreset, 0, GraphicsPresets.Count - 1)]);
            reducedMotionToggle?.SetValueWithoutNotify(reducedMotion);
            fullscreenToggle?.SetValueWithoutNotify(fullscreen);
        }

        public void SetReducedMotionWithoutNotify(bool value)
        {
            reducedMotionToggle?.SetValueWithoutNotify(value);
        }

        public void Open()
        {
            if (settingsRoot == null || isOpen)
                return;

            isOpen = true;
            int version = ++transitionVersion;
            settingsRoot.style.display = DisplayStyle.Flex;
            settingsRoot.schedule.Execute(() =>
            {
                if (version == transitionVersion)
                    settingsRoot.AddToClassList("is-open");
            }).StartingIn(10);
            closeButton?.Focus();
        }

        public void Close()
        {
            if (settingsRoot == null || !isOpen)
                return;

            isOpen = false;
            settingsRoot.RemoveFromClassList("is-open");
            int version = ++transitionVersion;
            settingsRoot.schedule.Execute(() =>
            {
                if (version == transitionVersion)
                    settingsRoot.style.display = DisplayStyle.None;
            }).StartingIn(240);
            Closed?.Invoke();
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.clicked -= Close;
            if (masterVolumeSlider != null)
                masterVolumeSlider.UnregisterValueChangedCallback(OnMasterVolumeChanged);
            if (postFxSlider != null)
                postFxSlider.UnregisterValueChangedCallback(OnPostFxChanged);
            if (renderScaleSlider != null)
                renderScaleSlider.UnregisterValueChangedCallback(OnRenderScaleChanged);
            if (graphicsPresetField != null)
                graphicsPresetField.UnregisterValueChangedCallback(OnGraphicsPresetChanged);
            if (reducedMotionToggle != null)
                reducedMotionToggle.UnregisterValueChangedCallback(OnReducedMotionChanged);
            if (fullscreenToggle != null)
                fullscreenToggle.UnregisterValueChangedCallback(OnFullscreenChanged);
        }

        private void OnMasterVolumeChanged(ChangeEvent<float> evt) => MasterVolumeChanged?.Invoke(evt.newValue);
        private void OnPostFxChanged(ChangeEvent<float> evt) => PostFxChanged?.Invoke(evt.newValue);
        private void OnRenderScaleChanged(ChangeEvent<float> evt) => RenderScaleChanged?.Invoke(evt.newValue);
        private void OnGraphicsPresetChanged(ChangeEvent<string> evt) => GraphicsPresetChanged?.Invoke(evt.newValue);
        private void OnReducedMotionChanged(ChangeEvent<bool> evt) => ReducedMotionChanged?.Invoke(evt.newValue);
        private void OnFullscreenChanged(ChangeEvent<bool> evt) => FullscreenChanged?.Invoke(evt.newValue);
    }
}
