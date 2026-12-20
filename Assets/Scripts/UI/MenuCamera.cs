using UnityEngine;

namespace MolecularLab.UI
{
    // Keep one world unit aligned with one reference pixel in the menu's Expand canvas.
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class MenuCamera : MonoBehaviour
    {
        private Camera _camera;

        private void OnEnable()
        {
            _camera = GetComponent<Camera>();
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (_camera.aspect <= 0f)
                return;

            float size = Mathf.Max(540f, 960f / _camera.aspect);
            if (!Mathf.Approximately(_camera.orthographicSize, size))
                _camera.orthographicSize = size;
        }
    }
}
