using UnityEngine;

namespace ShadowTan.UI
{
    public sealed class MainMenuBackdrop : MonoBehaviour
    {
        [SerializeField] private MenuBackdropConfig config;
        [SerializeField] private Camera menuCamera;
        private float angle;

        public void Configure(MenuBackdropConfig data, Camera target)
        {
            config = data;
            menuCamera = target;
        }

        private void LateUpdate()
        {
            if (config == null || menuCamera == null || config.orbitSeconds <= 0f) return;
            angle = Mathf.Repeat(angle + Time.unscaledDeltaTime * 360f / config.orbitSeconds, 360f);
            menuCamera.transform.position = config.cameraTarget + Quaternion.Euler(0, angle, 0) *
                (config.cameraPosition - config.cameraTarget);
            menuCamera.transform.LookAt(config.cameraTarget);
        }
    }
}
