using ShadowTan.Core.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowTan.UI
{
    // Фон главного меню: МКС в космосе (как в Space_After*), камера медленно облетает станцию.
    [CreateAssetMenu(menuName = "ShadowTan/UI/Menu Backdrop", fileName = "MenuBackdrop")]
    public sealed class MenuBackdropConfig : ScriptableObject
    {
        [Header("Камера")]
        [Tbd, Tooltip("Стартовая точка камеры, м; станция в начале координат")] public Vector3 cameraPosition = new Vector3(0f, 30f, -168f);
        [Tbd] public Vector3 cameraTarget = Vector3.zero;
        [Tbd] public float fieldOfView = 40f;
        [Tbd] public float nearClip = 0.5f;
        [Tbd] public float farClip = 3000f;
        [Tbd, Tooltip("Длительность полного облёта, секунды")] public float orbitSeconds = 360f;
        [Tbd, Tooltip("Сдвиг объектива: станция уходит вправо от колонки меню")] public Vector2 lensShift = new Vector2(-0.17f, 0f);
        [Tbd, Tooltip("Плавное покачивание высоты камеры, м")] public float heightSwing = 8f;
        [Tbd, Tooltip("Период покачивания высоты, секунды")] public float heightSwingSeconds = 90f;

        [Header("МКС")]
        [Tbd] public float stationYaw = 45f;

        [Header("Небо и свет: профили космических сцен")]
        [Tooltip("HDRI-небо, экспозиция, туман выкл.")] public VolumeProfile atmosphere;
        [Tooltip("Рассеянный свет на слое SkyLighting")] public VolumeProfile skyLighting;
        [Tbd] public float sunLux = 120000f;
        [Tbd] public Vector3 sunRotation = new Vector3(62f, 20f, 0f);
        [Tbd] public float sunAngularDiameter = 6f;
        [Tbd] public float shadowDimmer = 0.7f;
        [Tbd, Tooltip("Доля солнца у заливки снизу")] public float fillShare = 0.2f;
        [Tbd] public Vector3 fillRotation = new Vector3(-80f, 20f, 0f);
        [Tbd, Tooltip("Доля солнца у встречной заливки")] public float backFillShare = 0.12f;

        [Header("Постобработка меню поверх профиля космоса")]
        [Tbd] public float vignetteIntensity = 0.35f;
        [Tbd] public float bloomIntensity = 0.15f;
    }
}
