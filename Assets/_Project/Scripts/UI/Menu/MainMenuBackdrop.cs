using UnityEngine;

namespace ShadowTan.UI
{
    // Медленный облёт МКС за меню. Немасштабированное время: работает и при timeScale = 0.
    public sealed class MainMenuBackdrop : MonoBehaviour
    {
        [SerializeField] private MenuBackdropConfig config;
        [SerializeField] private Camera menuCamera;
        private float elapsed;

        public void Configure(MenuBackdropConfig data, Camera target)
        {
            config = data;
            menuCamera = target;
        }

        private void LateUpdate()
        {
            if (config == null || menuCamera == null) return;
            elapsed += Time.unscaledDeltaTime;
            float angle = config.orbitSeconds > 0f ? elapsed * 360f / config.orbitSeconds : 0f;
            float swing = config.heightSwingSeconds > 0f
                ? Mathf.Sin(elapsed * Mathf.PI * 2f / config.heightSwingSeconds) * config.heightSwing : 0f;
            var offset = Quaternion.Euler(0f, angle, 0f) * (config.cameraPosition - config.cameraTarget);
            menuCamera.transform.position = config.cameraTarget + offset + Vector3.up * swing;
            menuCamera.transform.LookAt(config.cameraTarget);
        }
    }
}
