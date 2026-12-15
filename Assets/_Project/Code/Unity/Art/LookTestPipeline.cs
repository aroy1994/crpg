using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// AA-3 (first look test): scene B draws with its own copy of the render pipeline settings, so its ambient
    /// occlusion can be tuned without touching the game's (Assets/Settings stays as it is). While this component is
    /// enabled in Play mode the copy is the active pipeline; when it is disabled (the scene unloads, Play mode ends)
    /// the pipeline that was active before comes back. It does nothing in Edit mode, on purpose: a change there
    /// could be saved into the project's quality settings.
    /// </summary>
    public sealed class LookTestPipeline : MonoBehaviour
    {
        [SerializeField, Tooltip("Art/LookTest/LookTest_B_Pipeline.asset (made by the scene builder).")]
        private RenderPipelineAsset pipeline;

        private RenderPipelineAsset _previous;
        private bool _swapped;

        public RenderPipelineAsset Pipeline
        {
            get => pipeline;
            set => pipeline = value;
        }

        /// <summary>True while this component has its pipeline switched in.</summary>
        public bool IsSwapped => _swapped;

        private void OnEnable()
        {
            if (pipeline == null)
            {
                Debug.LogWarning("AA-3: scene B has no pipeline asset of its own (rebuild it: CRPG > Art > Build Look Test Scenes): it draws with the game's.");
                return;
            }

            _previous = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = pipeline;
            _swapped = true;
        }

        private void OnDisable()
        {
            // Only undo our own change: if something else switched the pipeline since, leave that alone.
            if (_swapped && QualitySettings.renderPipeline == pipeline)
            {
                QualitySettings.renderPipeline = _previous;
            }

            _swapped = false;
        }
    }
}
